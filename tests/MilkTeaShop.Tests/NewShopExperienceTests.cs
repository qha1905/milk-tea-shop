using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.Tests;

public class NewShopExperienceTests
{
    private sealed class SequenceRandomSource : IRandomSource
    {
        private readonly double[] _doubles;
        private readonly int[] _ints;
        private int _doubleIdx;
        private int _intIdx;

        public SequenceRandomSource(double[] doubles, int[] ints)
        {
            _doubles = doubles;
            _ints = ints;
        }

        public double NextDouble() => _doubles[Math.Min(_doubleIdx++, _doubles.Length - 1)];

        public int NextInt(int minInclusive, int maxExclusive)
        {
            var val = _ints[Math.Min(_intIdx++, _ints.Length - 1)];
            return Math.Clamp(val, minInclusive, Math.Max(minInclusive, maxExclusive - 1));
        }
    }

    private sealed class InMemoryStorageAdapter : IStorageAdapter
    {
        private readonly Dictionary<string, string> _store = new();

        public string? Load(string key) => _store.TryGetValue(key, out var value) ? value : null;
        public void Save(string key, string value) => _store[key] = value;
        public void Remove(string key) => _store.Remove(key);
    }

    private static void AdvanceSeconds(GameEngine engine, double seconds, double step = 0.05)
    {
        var remaining = seconds;
        while (remaining > 1e-9)
        {
            var dt = Math.Min(step, remaining);
            engine.Update(dt, InputState.Empty);
            remaining -= dt;
        }
    }

    private static void ClickHitbox(GameEngine engine, string hitboxId)
    {
        var batch = engine.Render();
        var box = Assert.Single(batch.Hitboxes, h => h.Id == hitboxId);
        var x = box.X + box.Width / 2;
        var y = box.Y + box.Height / 2;
        engine.Update(0.016, new InputState(x, y, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(x, y, IsPointerDown: false, JustPressed: false, JustReleased: true));
    }

    [Fact]
    public void Tutorial_AutoOpensOnFirstPlay_PersistsSeenFlag_AndCanBeReopenedFromMenuAndHud()
    {
        var storage = new InMemoryStorageAdapter();
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);

        // Lần đầu: Menu có nút Hướng dẫn chơi và Chơi mới
        var menuBatch = engine.Render();
        Assert.Contains(menuBatch.Hitboxes, h => h.Id == HitboxIds.MenuTutorialButton);
        Assert.False(engine.HasSeenTutorial);

        // Mở xem từ Menu -> đóng quay về Menu
        ClickHitbox(engine, HitboxIds.MenuTutorialButton);
        Assert.Equal(GameState.Tutorial, engine.State);
        var menuTutorialBatch = engine.Render();
        Assert.Contains(menuTutorialBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Hướng Dẫn"));
        ClickHitbox(engine, HitboxIds.CloseTutorialButton);
        Assert.Equal(GameState.Menu, engine.State);
        Assert.True(engine.HasSeenTutorial);

        // Kiểm tra trường hợp người chơi lần đầu bấm thẳng Chơi mới (storage mới chưa xem)
        var freshStorage = new InMemoryStorageAdapter();
        var freshEngine = new GameEngine(new SequenceRandomSource([0.5], [0]), freshStorage);
        ClickHitbox(freshEngine, HitboxIds.NewGameButton);
        Assert.Equal(GameState.Tutorial, freshEngine.State);
        var firstTimeBatch = freshEngine.Render();
        Assert.Contains(firstTimeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bắt đầu chơi!");

        // Thời gian đóng băng khi đang đọc hướng dẫn
        AdvanceSeconds(freshEngine, 3.0);
        Assert.Equal(90.0, freshEngine.Session.TimeRemaining, precision: 2);

        // Đóng hướng dẫn -> vào Playing và lưu cờ đã xem
        ClickHitbox(freshEngine, HitboxIds.CloseTutorialButton);
        Assert.Equal(GameState.Playing, freshEngine.State);
        Assert.True(freshEngine.HasSeenTutorial);
        Assert.Equal("1", freshStorage.Load(GameConstants.TutorialSeenStorageKey));

        // Đang chơi vẫn mở lại được Hướng dẫn từ HUD, đóng băng thời gian rồi quay lại Playing
        AdvanceSeconds(freshEngine, 2.0);
        var timeBeforeTutorial = freshEngine.Session.TimeRemaining;
        ClickHitbox(freshEngine, HitboxIds.HudTutorialButton);
        Assert.Equal(GameState.Tutorial, freshEngine.State);
        AdvanceSeconds(freshEngine, 4.0);
        Assert.Equal(timeBeforeTutorial, freshEngine.Session.TimeRemaining, precision: 4);

        ClickHitbox(freshEngine, HitboxIds.CloseTutorialButton);
        Assert.Equal(GameState.Playing, freshEngine.State);

        // Engine mới đọc cùng storage đã xem hướng dẫn -> bấm Chơi mới vào thẳng Playing
        var returningEngine = new GameEngine(new SequenceRandomSource([0.5], [0]), freshStorage);
        Assert.True(returningEngine.HasSeenTutorial);
        ClickHitbox(returningEngine, HitboxIds.NewGameButton);
        Assert.Equal(GameState.Playing, returningEngine.State);
    }

    [Fact]
    public void DrinkSize_CustomerOrdersSizeL_WrongSizePenalizes_ExactSizePaysSurchargeAndTip()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

        // Khách 1 & Khách 2: slot 0, 1 món (0.5 >= 0.2), index 0 (Trà sữa trân châu $20), size index 2 = Large (+$8 => $28)
        var engine = new GameEngine(
            new SequenceRandomSource([0.5, 0.5], [0, 0, 2, 0, 0, 0, 2, 0]),
            storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        AdvanceSeconds(engine, 1.5);
        var customer1 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(MenuCatalog.DrinkPearlMilkTeaId, customer1.Order.Items[0].MenuItemId);
        Assert.Equal(DrinkSize.Large, customer1.Order.Items[0].DrinkSize);
        Assert.Equal(28, customer1.Order.TotalPrice);

        // Pha Trà sữa nhưng để mặc định Size S (sai size!) rồi giao -> bị phạt -1 Tim và "Sai size! -1 ♥"
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
        Assert.Equal(DrinkSize.Small, engine.Session.DrinkStation.DrinkCounterSizes[0]);

        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer1.SlotIndex));
        Assert.Null(engine.Session.CustomerSlots[customer1.SlotIndex]);
        Assert.Equal(4, engine.Session.Reputation);
        var wrongSizeBatch = engine.Render();
        Assert.Contains(SoundEvent.CustomerAngry, wrongSizeBatch.SoundEvents);
        Assert.Contains(wrongSizeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Sai size! -1 ♥");

        // Chờ khách 2 xuất hiện cũng gọi Trà sữa Size L ($28)
        AdvanceSeconds(engine, 7.0);
        var customer2 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(DrinkSize.Large, customer2.Order.Items[0].DrinkSize);

        // Chọn đúng Size L tại Drink Station rồi pha và giao -> $28 + 25% tip ($7) = $35
        ClickHitbox(engine, HitboxIds.DrinkSize(DrinkSize.Large));
        Assert.Equal(DrinkSize.Large, engine.Session.DrinkStation.SelectedSize);
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
        Assert.Equal(DrinkSize.Large, engine.Session.DrinkStation.DrinkCounterSizes[0]);

        var counterBatch = engine.Render();
        Assert.Contains(counterBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Size L");
        Assert.Contains(counterBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "$28");

        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer2.SlotIndex));

        Assert.Null(engine.Session.CustomerSlots[customer2.SlotIndex]);
        Assert.Equal(35, engine.Session.Money);
        Assert.Equal(1, engine.Session.CustomersServed);
        Assert.Contains(SoundEvent.ServeSuccess, engine.Render().SoundEvents);
    }

    [Fact]
    public void CustomerJourney_OrdersAtCashierThenWalksToTable_ShowsOnOrderListBoard_AndStaffModelsRespond()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

        // Slot 2 (Bàn 3), 2 món: Trà sữa Size M (index 0, size 1) + Cá viên chiên (index 2)
        var engine = new GameEngine(new SequenceRandomSource([0.1], [2, 0, 1, 2, 0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // Trước khi có khách: hiển thị 4 bàn, quầy thu ngân, nhân viên thu ngân, nhân viên bếp và danh sách order trống
        var idleBatch = engine.Render();
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "QUẦY THU NGÂN");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Thu ngân");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Nhân viên bếp");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Sẵn sàng pha & nấu");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "DANH SÁCH ORDER");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bàn 1");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bàn 4");

        // Khách vào quầy (EnteringCounter -> OrderingAtCounter)
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(CustomerPhase.EnteringCounter, customer.Phase);
        Assert.Equal(3, customer.TableNumber);
        Assert.True(engine.Session.HasCustomerAtCashier);

        AdvanceSeconds(engine, 0.5);
        Assert.Equal(CustomerPhase.OrderingAtCounter, customer.Phase);
        Assert.Equal(customer.MaxPatience, customer.Patience, precision: 4);

        var orderingBatch = engine.Render();
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Đang nhận đơn");
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "#1 • Bàn 3");
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa [M] + Cá viên");

        // Khách rời quầy đi ra Bàn 3 (WalkingToTable -> SeatedWaiting)
        AdvanceSeconds(engine, 0.55);
        Assert.Equal(CustomerPhase.WalkingToTable, customer.Phase);
        Assert.False(engine.Session.HasCustomerAtCashier);

        AdvanceSeconds(engine, 0.70);
        Assert.Equal(CustomerPhase.SeatedWaiting, customer.Phase);
        Assert.True(customer.Patience < customer.MaxPatience);

        // Khi bếp đang nấu ăn vặt: nhân viên bếp chuyển trạng thái "Đang chế biến..."
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        Assert.True(engine.Session.IsKitchenBusy);
        var busyKitchenBatch = engine.Render();
        Assert.Contains(busyKitchenBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Đang chế biến...");

        // Giao Cá viên chiên -> Bảng Danh Sách Order cập nhật dấu ✓ cho món đã giao
        AdvanceSeconds(engine, 3.1);
        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        var partialOrderBoardBatch = engine.Render();
        Assert.Contains(partialOrderBoardBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa [M] + Cá viên ✓");
    }
}

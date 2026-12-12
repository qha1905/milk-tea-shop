using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.Tests;

public class SnackStationTests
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

    private static GameEngine CreateStartedEngine(IRandomSource? random = null)
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(random ?? new SequenceRandomSource([0.5], [0]), storage);
        var newGameBox = Assert.Single(engine.Render().Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        engine.Update(0.016, new InputState(newGameBox.X + 10, newGameBox.Y + 10, true, true, false));
        return engine;
    }

    private static void AdvanceSeconds(GameEngine engine, double seconds, double step = 0.1)
    {
        var remaining = seconds;
        while (remaining > 1e-9)
        {
            var dt = Math.Min(step, remaining);
            engine.Update(dt, InputState.Empty);
            remaining -= dt;
        }
    }

    [Fact]
    public void NewGame_UnlocksDefaultSnacks_AndCustomersCanOrderSnacksAndMixedTwoItemOrders()
    {
        // Slot 0, 2 items (0.1 < 0.20): item 0 (index 0 = Trà sữa trân châu, size 0 = S), item 1 (index 2 = Cá viên chiên)
        // Sau đó khách 2 ở slot 0 (còn 3 slot trống: NextInt -> 0 => slot 1), 1 item (0.5 >= 0.20), index 3 = Bánh tráng trộn
        var random = new SequenceRandomSource([0.1, 0.5], [0, 0, 0, 2, 0, 0, 3, 1]);
        var engine = CreateStartedEngine(random);

        Assert.Contains(MenuCatalog.SnackFriedFishBallsId, engine.Session.UnlockedMenuItemIds);
        Assert.Contains(MenuCatalog.SnackMixedRicePaperId, engine.Session.UnlockedMenuItemIds);

        var fishBalls = MenuCatalog.GetMenuItem(MenuCatalog.SnackFriedFishBallsId);
        Assert.Equal("Cá viên chiên", fishBalls.Name);
        Assert.Equal(18_000, fishBalls.Price);
        Assert.Equal(MenuItemCategory.Snack, fishBalls.Category);

        var mixedRicePaper = MenuCatalog.GetMenuItem(MenuCatalog.SnackMixedRicePaperId);
        Assert.Equal("Bánh tráng trộn", mixedRicePaper.Name);
        Assert.Equal(20_000, mixedRicePaper.Price);
        Assert.Equal(MenuItemCategory.Snack, mixedRicePaper.Category);

        // Khách 1 xuất hiện sau 1.5s với đơn hỗn hợp 2 món: Trà sữa trân châu + Cá viên chiên
        AdvanceSeconds(engine, 1.5);
        var customer1 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(2, customer1.Order.Items.Count);
        Assert.Equal(MenuCatalog.DrinkPearlMilkTeaId, customer1.Order.Items[0].MenuItemId);
        Assert.Equal(MenuCatalog.SnackFriedFishBallsId, customer1.Order.Items[1].MenuItemId);

        // Nhân viên xác nhận đơn tại quầy -> khách 1 ra bàn, khách 2 xuất hiện sau 9.0s gọi Bánh tráng trộn
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        AdvanceSeconds(engine, 9.0);
        var customers = engine.Session.CustomerSlots.Where(c => c != null).ToList();
        Assert.Equal(2, customers.Count);
        Assert.Contains(customers, c => c!.Order.Items.Count == 1 && c.Order.Items[0].MenuItemId == MenuCatalog.SnackMixedRicePaperId);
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
    public void SnackStation_RunsFryerAndMixerInParallel_PlacesFinishedSnacksOnWarmingTray_WithoutBurning()
    {
        var engine = CreateStartedEngine();

        // Bắt đầu chiên Cá viên chiên (3.0s) trên Bếp Chiên và trộn Bánh tráng trộn (2.5s) trên Quầy Trộn song song
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));

        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.Equal(MenuCatalog.SnackFriedFishBallsId, engine.Session.SnackStation.Fryer.CookingMenuItemId);
        Assert.Equal(3.0, engine.Session.SnackStation.Fryer.CookDuration, precision: 2);

        Assert.True(engine.Session.SnackStation.Mixer.IsCooking);
        Assert.Equal(MenuCatalog.SnackMixedRicePaperId, engine.Session.SnackStation.Mixer.CookingMenuItemId);
        Assert.Equal(2.5, engine.Session.SnackStation.Mixer.CookDuration, precision: 2);

        var cookingBatch = engine.Render();
        Assert.Contains(cookingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Đang chiên...");
        Assert.Contains(cookingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Đang trộn...");

        // Trước 2.5s: cả hai thiết bị vẫn đang chạy
        AdvanceSeconds(engine, 2.3);
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.True(engine.Session.SnackStation.Mixer.IsCooking);
        Assert.Equal(0, engine.Session.SnackStation.WarmingTrayCount);

        // Đạt >= 2.5s: Bánh tráng trộn hoàn tất trước, đặt lên Warming Tray slot 0, phát ItemReady; Bếp Chiên vẫn chạy
        AdvanceSeconds(engine, 0.2);
        Assert.False(engine.Session.SnackStation.Mixer.IsCooking);
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.Equal(1, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Equal(MenuCatalog.SnackMixedRicePaperId, engine.Session.SnackStation.WarmingTraySlots[0]);

        var mixerReadyBatch = engine.Render();
        Assert.Contains(SoundEvent.ItemReady, mixerReadyBatch.SoundEvents);
        Assert.Contains(mixerReadyBatch.Hitboxes, h => h.Id == HitboxIds.WarmingTraySlot(0));

        // Đạt >= 3.0s: Cá viên chiên hoàn tất, đặt lên Warming Tray slot 1, phát ItemReady
        AdvanceSeconds(engine, 0.5);
        Assert.False(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.Equal(2, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Equal(MenuCatalog.SnackFriedFishBallsId, engine.Session.SnackStation.WarmingTraySlots[1]);

        var fryerReadyBatch = engine.Render();
        Assert.Contains(SoundEvent.ItemReady, fryerReadyBatch.SoundEvents);
        Assert.Contains(fryerReadyBatch.Hitboxes, h => h.Id == HitboxIds.WarmingTraySlot(1));

        // Phong cách Cozy: để món trên khay thêm 10s vẫn không bị cháy khét
        AdvanceSeconds(engine, 10.0);
        Assert.Equal(2, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Equal(MenuCatalog.SnackMixedRicePaperId, engine.Session.SnackStation.WarmingTraySlots[0]);
        Assert.Equal(MenuCatalog.SnackFriedFishBallsId, engine.Session.SnackStation.WarmingTraySlots[1]);
    }

    [Fact]
    public void SnackStation_BlocksBusyDevice_AndBlocksWhenWarmingTrayPlusActiveCookingReaches3()
    {
        var engine = CreateStartedEngine();

        // Bắt đầu chiên Cá viên chiên -> sau 0.5s bấm lại vào Cá viên chiên không được reset tiến trình
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        AdvanceSeconds(engine, 0.5);
        var elapsedBefore = engine.Session.SnackStation.Fryer.CookElapsed;
        Assert.True(elapsedBefore >= 0.5);
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        Assert.True(engine.Session.SnackStation.Fryer.CookElapsed >= elapsedBefore);

        // Chờ xong món 1 (WarmingTray = 1)
        AdvanceSeconds(engine, 2.6);
        Assert.Equal(1, engine.Session.SnackStation.WarmingTrayCount);

        // Đang có 1 trên khay -> khởi động song song Bếp Chiên + Quầy Trộn (1 + 2 = 3) được phép
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.True(engine.Session.SnackStation.Mixer.IsCooking);
        Assert.True(engine.Session.SnackStation.IsTrayCapacityBlocked);

        // Chờ cả 2 hoàn thành -> WarmingTray = 3/3
        AdvanceSeconds(engine, 3.1);
        Assert.Equal(3, engine.Session.SnackStation.WarmingTrayCount);
        Assert.True(engine.Session.SnackStation.IsTrayCapacityBlocked);

        // Khi khay đầy 3/3: không thể khởi động thêm món nào
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));
        Assert.False(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.False(engine.Session.SnackStation.Mixer.IsCooking);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Đầy khay (3/3)");

        // Trường hợp 2 món trên khay + 1 món đang nấu = 3 -> thiết bị còn lại cũng bị chặn
        var engine2 = CreateStartedEngine();
        ClickHitbox(engine2, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        ClickHitbox(engine2, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));
        AdvanceSeconds(engine2, 3.1);
        Assert.Equal(2, engine2.Session.SnackStation.WarmingTrayCount);

        ClickHitbox(engine2, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        Assert.True(engine2.Session.SnackStation.Fryer.IsCooking);
        Assert.True(engine2.Session.SnackStation.IsTrayCapacityBlocked);

        ClickHitbox(engine2, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));
        Assert.False(engine2.Session.SnackStation.Mixer.IsCooking);
    }

    [Fact]
    public void SnackStation_ScalesCookDurationWithSnackSpeedUpgradeLevel()
    {
        var engine = CreateStartedEngine();
        engine.Session.SnackSpeedUpgradeLevel = 2; // 1 - 0.15 * 2 = 0.70

        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));

        Assert.Equal(2.10, engine.Session.SnackStation.Fryer.CookDuration, precision: 2);
        Assert.Equal(1.75, engine.Session.SnackStation.Mixer.CookDuration, precision: 2);

        AdvanceSeconds(engine, 1.75);
        Assert.False(engine.Session.SnackStation.Mixer.IsCooking);
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);

        AdvanceSeconds(engine, 0.35);
        Assert.False(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.Equal(2, engine.Session.SnackStation.WarmingTrayCount);
    }

    private static void CookSnack(GameEngine engine, string snackMenuItemId)
    {
        ClickHitbox(engine, HitboxIds.SnackButton(snackMenuItemId));
        AdvanceSeconds(engine, 3.1);
    }

    private static void BrewDrink(GameEngine engine, string drinkMenuItemId)
    {
        var recipe = MenuCatalog.DrinkRecipes.Single(r => r.MenuItemId == drinkMenuItemId);
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.BaseIngredientId));
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.MixIngredientId));
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.ToppingIngredientId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
    }

    private static void DragHitboxTo(GameEngine engine, string sourceHitboxId, string targetHitboxId, Action<RenderBatch>? whileDragging = null)
    {
        var batch = engine.Render();
        var src = Assert.Single(batch.Hitboxes, h => h.Id == sourceHitboxId);
        var dst = Assert.Single(batch.Hitboxes, h => h.Id == targetHitboxId);

        var sx = src.X + src.Width / 2;
        var sy = src.Y + src.Height / 2;
        var dx = dst.X + dst.Width / 2;
        var dy = dst.Y + dst.Height / 2;
        var midX = (sx + dx) / 2;
        var midY = (sy + dy) / 2;

        engine.Update(0.016, new InputState(sx, sy, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(midX, midY, IsPointerDown: true, JustPressed: false, JustReleased: false));

        whileDragging?.Invoke(engine.Render());

        engine.Update(0.016, new InputState(dx, dy, IsPointerDown: false, JustPressed: false, JustReleased: true));
    }

    [Fact]
    public void WarmingTray_TrashButton_DiscardsSelectedSnack_AndFreesCapacityForCooking()
    {
        var engine = CreateStartedEngine();

        CookSnack(engine, MenuCatalog.SnackFriedFishBallsId);
        CookSnack(engine, MenuCatalog.SnackMixedRicePaperId);
        CookSnack(engine, MenuCatalog.SnackFriedFishBallsId);
        Assert.Equal(3, engine.Session.SnackStation.WarmingTrayCount);
        Assert.True(engine.Session.SnackStation.IsTrayCapacityBlocked);

        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        Assert.Equal(0, engine.Session.SnackStation.SelectedTraySlot);

        ClickHitbox(engine, HitboxIds.TrashButton);
        Assert.Equal(2, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Null(engine.Session.SnackStation.WarmingTraySlots[0]);
        Assert.Null(engine.Session.SnackStation.SelectedTraySlot);
        Assert.False(engine.Session.SnackStation.IsTrayCapacityBlocked);
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);

        // Sau khi hủy 1 món, có thể nấu tiếp món mới
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));
        Assert.True(engine.Session.SnackStation.Mixer.IsCooking);
    }

    private static void SettleCustomerPayment(GameEngine engine, CustomerState customer)
    {
        Assert.Equal(CustomerPhase.WaitingToPay, customer.Phase);
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        if (engine.State == GameState.CashRegister)
        {
            var remaining = engine.Session.CashRegister.ChangeDue;
            int[] desc = [20_000, 10_000, 5_000, 2_000, 1_000];
            foreach (var denom in desc)
            {
                while (remaining >= denom)
                {
                    ClickHitbox(engine, HitboxIds.CashBill(denom));
                    remaining -= denom;
                }
            }

            ClickHitbox(engine, HitboxIds.ConfirmChangeButton);
        }

        Assert.Equal(GameState.Playing, engine.State);
    }

    [Fact]
    public void MixedTwoItemOrder_DeliverSnackThenDrink_ShowsGreenTickAndPaysTotalWithRoundedTip()
    {
        // Khách gọi 2 món: Trà sữa trân châu Size S (20k) + Cá viên chiên (18k)
        var engine = CreateStartedEngine(new SequenceRandomSource([0.1], [0, 0, 0, 2]));
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(2, customer.Order.Items.Count);

        // Chế biến và giao Cá viên chiên trước
        CookSnack(engine, MenuCatalog.SnackFriedFishBallsId);
        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        Assert.NotNull(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.False(customer.Order.Items[0].IsCompleted);
        Assert.True(customer.Order.Items[1].IsCompleted);
        Assert.Equal(0, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Equal(0, engine.Session.Money);

        var partialBatch = engine.Render();
        Assert.Contains(partialBatch.Commands, c => c.Kind == RenderCommandKind.Circle && c.Fill == "#4CAF50" && c.Radius == 9);

        // Pha và giao Trà sữa trân châu để hoàn thành đơn (20k + 18k = 38k, Tip 25% = 9.5k -> 10k => 48.000đ)
        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        Assert.True(customer.PatienceRatio >= 0.60);
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        SettleCustomerPayment(engine, customer);

        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(48_000, engine.Session.Money);
        Assert.Equal(48_000, engine.Session.DayRevenue);
        Assert.Equal(1, engine.Session.CustomersServed);

        var finalBatch = engine.Render();
        Assert.Contains(SoundEvent.ServeSuccess, finalBatch.SoundEvents);
        Assert.Contains(finalBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "+48.000đ");
    }

    [Fact]
    public void WarmingTray_DragAndDrop_RendersDraggedSnackFollowingPointer_AndDeliversToCustomerOrTrash()
    {
        // Khách gọi Bánh tráng trộn (20k, index 3)
        var engine = CreateStartedEngine(new SequenceRandomSource([0.5], [0, 3]));
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;

        CookSnack(engine, MenuCatalog.SnackMixedRicePaperId);
        CookSnack(engine, MenuCatalog.SnackFriedFishBallsId);
        Assert.Equal(2, engine.Session.SnackStation.WarmingTrayCount);

        // Kéo slot 1 (Cá viên chiên) thả vào Thùng rác
        DragHitboxTo(engine, HitboxIds.WarmingTraySlot(1), HitboxIds.TrashButton, dragBatch =>
        {
            Assert.Contains(dragBatch.Commands, c => c.Kind == RenderCommandKind.Circle && c.Alpha is > 0 and < 1);
        });
        Assert.Equal(1, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Null(engine.Session.SnackStation.WarmingTraySlots[1]);

        // Kéo slot 0 (Bánh tráng trộn) thả lên Customer -> khách gọi tính tiền -> thu tiền/thối tiền
        DragHitboxTo(engine, HitboxIds.WarmingTraySlot(0), HitboxIds.CustomerSlot(customer.SlotIndex));
        Assert.Equal(0, engine.Session.SnackStation.WarmingTrayCount);
        SettleCustomerPayment(engine, customer);

        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(25_000, engine.Session.Money);
        Assert.Contains(SoundEvent.ServeSuccess, engine.Render().SoundEvents);
    }

    [Fact]
    public void WarmingTray_WrongSnackDelivery_RemovesSnack_RemovesCustomer_AndReducesReputation()
    {
        // Khách gọi Trà sữa trân châu (index 0)
        var engine = CreateStartedEngine(new SequenceRandomSource([0.5], [0, 0]));
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;

        CookSnack(engine, MenuCatalog.SnackFriedFishBallsId);
        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        Assert.Equal(0, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.Equal(1, engine.Session.CustomersLost);
        Assert.Equal(0, engine.Session.Money);
        Assert.Contains(SoundEvent.CustomerAngry, engine.Render().SoundEvents);
    }

    [Fact]
    public void ServingSelection_SwitchesCleanlyBetweenDrinkCounterAndWarmingTray_AndDeselectsOnEmptySpace()
    {
        var engine = CreateStartedEngine();
        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        CookSnack(engine, MenuCatalog.SnackFriedFishBallsId);

        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        Assert.Equal(0, engine.Session.DrinkStation.SelectedCounterSlot);
        Assert.Null(engine.Session.SnackStation.SelectedTraySlot);

        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        Assert.Null(engine.Session.DrinkStation.SelectedCounterSlot);
        Assert.Equal(0, engine.Session.SnackStation.SelectedTraySlot);

        engine.Update(0.016, new InputState(10, 100, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(10, 100, IsPointerDown: false, JustPressed: false, JustReleased: true));
        Assert.Null(engine.Session.DrinkStation.SelectedCounterSlot);
        Assert.Null(engine.Session.SnackStation.SelectedTraySlot);
    }
}

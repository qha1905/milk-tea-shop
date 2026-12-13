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
    public void TutorialVideo_PlaysAnimatedScenariosWithControls_AndCanBeOpenedFromMenuAndHud()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);

        // Mở Video hướng dẫn từ Menu
        var menuBatch = engine.Render();
        Assert.Contains(menuBatch.Hitboxes, h => h.Id == HitboxIds.MenuTutorialButton);
        ClickHitbox(engine, HitboxIds.MenuTutorialButton);
        Assert.Equal(GameState.Tutorial, engine.State);

        var videoBatch0 = engine.Render();
        Assert.Contains(videoBatch0.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Video Minh Họa Từng Tình Huống");
        Assert.Contains(videoBatch0.Hitboxes, h => h.Id == HitboxIds.TutorialScenario(0));
        Assert.Contains(videoBatch0.Hitboxes, h => h.Id == HitboxIds.TutorialScenario(1));
        Assert.Contains(videoBatch0.Hitboxes, h => h.Id == HitboxIds.TutorialScenario(2));
        Assert.Contains(videoBatch0.Hitboxes, h => h.Id == HitboxIds.TutorialScenario(3));
        Assert.Contains(videoBatch0.Hitboxes, h => h.Id == HitboxIds.TutorialPlayPauseButton);
        Assert.Contains(videoBatch0.Hitboxes, h => h.Id == HitboxIds.TutorialReplayButton);

        // Video tự phát tiến trình theo thời gian
        AdvanceSeconds(engine, 1.8);
        Assert.True(engine.Session.TutorialVideo.ElapsedSeconds > 1.5);

        // Bấm Dừng -> đóng băng khung hình video
        ClickHitbox(engine, HitboxIds.TutorialPlayPauseButton);
        Assert.False(engine.Session.TutorialVideo.IsPlaying);
        var pausedTime = engine.Session.TutorialVideo.ElapsedSeconds;
        AdvanceSeconds(engine, 1.0);
        Assert.Equal(pausedTime, engine.Session.TutorialVideo.ElapsedSeconds, precision: 5);

        // Bấm Xem lại -> quay về 0 và tự phát lại
        ClickHitbox(engine, HitboxIds.TutorialReplayButton);
        Assert.True(engine.Session.TutorialVideo.IsPlaying);
        Assert.True(engine.Session.TutorialVideo.ElapsedSeconds < 0.1);

        // Chuyển lần lượt qua tình huống 2 (Pha trà & Size), 3 (Bếp Ăn Vặt), 4 (Giao món & Tip)
        ClickHitbox(engine, HitboxIds.TutorialScenario(1));
        Assert.Equal(1, engine.Session.TutorialVideo.ActiveScenarioIndex);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Pha/Lắc");

        ClickHitbox(engine, HitboxIds.TutorialScenario(2));
        Assert.Equal(2, engine.Session.TutorialVideo.ActiveScenarioIndex);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bếp Chiên");
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Quầy Trộn");

        ClickHitbox(engine, HitboxIds.TutorialScenario(3));
        Assert.Equal(3, engine.Session.TutorialVideo.ActiveScenarioIndex);
        AdvanceSeconds(engine, 5.0);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "26.000đ ✓ (+30.000đ gồm Tip!)");

        // Đóng -> quay lại Menu
        ClickHitbox(engine, HitboxIds.CloseTutorialButton);
        Assert.Equal(GameState.Menu, engine.State);

        // Vào chơi rồi mở lại Video hướng dẫn từ HUD -> đóng băng thời gian chơi rồi quay về Playing
        ClickHitbox(engine, HitboxIds.NewGameButton);
        AdvanceSeconds(engine, 2.0);
        var timeBefore = engine.Session.TimeRemaining;
        ClickHitbox(engine, HitboxIds.HudTutorialButton);
        Assert.Equal(GameState.Tutorial, engine.State);
        AdvanceSeconds(engine, 3.0);
        Assert.Equal(timeBefore, engine.Session.TimeRemaining, precision: 4);

        ClickHitbox(engine, HitboxIds.CloseTutorialButton);
        Assert.Equal(GameState.Playing, engine.State);
    }

    [Fact]
    public void FirstTimePlay_RunsInteractiveGuidedOnboarding_HighlightsEachActionStepByStep_AndPersistsCompletion()
    {
        var storage = new InMemoryStorageAdapter();
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        Assert.False(engine.HasSeenTutorial);

        // Lần đầu bấm Chơi mới -> vào Playing cùng chế độ hướng dẫn tương tác trực tiếp
        ClickHitbox(engine, HitboxIds.NewGameButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.True(engine.Session.GuidedTutorial.IsActive);
        Assert.Equal(GuidedTutorialStep.WaitForCustomer, engine.Session.GuidedTutorial.Step);

        // Thanh hướng dẫn nằm ở dải ngăn cách giữa (y = 348..386), không che bong bóng order ở trên hay Quầy Pha Chế ở dưới
        var initialBatch = engine.Render();
        var skipBox = Assert.Single(initialBatch.Hitboxes, h => h.Id == HitboxIds.SkipGuidedTutorialButton);
        Assert.InRange(skipBox.Y, 348, 360);

        // Thời gian ngày được giữ nguyên 180s (08:00) trong suốt hướng dẫn
        AdvanceSeconds(engine, 0.8);
        Assert.Equal(180.0, engine.Session.TimeRemaining, precision: 2);
        var guidedCustomer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(MenuCatalog.DrinkPearlMilkTeaId, guidedCustomer.Order.Items[0].MenuItemId);
        Assert.Equal(DrinkSize.Medium, guidedCustomer.Order.Items[0].DrinkSize);

        // Bước 1b: Khách gọi món tại Quầy Thu Ngân -> đánh dấu bấm "Xác nhận đơn!" để khách về Bàn 1
        Assert.Equal(GuidedTutorialStep.ConfirmCustomerOrder, engine.Session.GuidedTutorial.Step);
        var confirmCueBatch = engine.Render();
        Assert.Contains(confirmCueBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Xác nhận đơn!");
        Assert.Contains(confirmCueBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa");
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        Assert.True(guidedCustomer.OrderConfirmed);

        // Bước 2a: Đánh dấu chọn Trà Đen
        Assert.Equal(GuidedTutorialStep.SelectBaseIngredient, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chọn Trà Đen");
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));

        // Bước 2b: Đánh dấu chọn Sữa Tươi
        Assert.Equal(GuidedTutorialStep.SelectMixIngredient, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chọn Sữa Tươi");
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));

        // Bước 2c: Đánh dấu chọn Trân Châu
        Assert.Equal(GuidedTutorialStep.SelectToppingIngredient, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chọn Trân Châu");
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));

        // Bước 3: Đánh dấu chọn đúng Size M (+4k)
        Assert.Equal(GuidedTutorialStep.SelectDrinkSize, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chọn Size M");
        ClickHitbox(engine, HitboxIds.DrinkSize(DrinkSize.Medium));

        // Bước 4: Đánh dấu bấm Pha/Lắc
        Assert.Equal(GuidedTutorialStep.StartBrew, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bấm Pha/Lắc");
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.Equal(GuidedTutorialStep.WaitForBrew, engine.Session.GuidedTutorial.Step);

        AdvanceSeconds(engine, 2.3);

        // Bước 5: Đánh dấu ly vừa xong trên Quầy ly
        Assert.Equal(GuidedTutorialStep.SelectReadyDrink, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chọn ly này");
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));

        // Bước 6: Đánh dấu Bàn 1 để giao món -> khách chuyển sang gọi Tính tiền! (đưa 50k cho hóa đơn 24k -> thối 26k)
        Assert.Equal(GuidedTutorialStep.DeliverToCustomer, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Giao Bàn 1");
        ClickHitbox(engine, HitboxIds.CustomerSlot(0));

        Assert.Equal(CustomerPhase.WaitingToPay, guidedCustomer.Phase);
        Assert.Equal(50_000, guidedCustomer.PaidAmount);
        Assert.Equal(26_000, guidedCustomer.ChangeDue);

        // Bước 7a: Bấm vào Bàn 1 để nhận tiền và mở Tủ tiền thối
        Assert.Equal(GuidedTutorialStep.CollectPayment, engine.Session.GuidedTutorial.Step);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Thu tiền!");
        ClickHitbox(engine, HitboxIds.CustomerSlot(0));

        // Bước 7b: Tủ tiền mở ra -> chọn đủ 26.000đ (20k + 5k + 1k) và bấm Trả tiền thối
        Assert.Equal(GameState.CashRegister, engine.State);
        Assert.Equal(GuidedTutorialStep.GiveChange, engine.Session.GuidedTutorial.Step);
        ClickHitbox(engine, HitboxIds.CashBill(20_000));
        ClickHitbox(engine, HitboxIds.CashBill(5_000));
        ClickHitbox(engine, HitboxIds.CashBill(1_000));
        ClickHitbox(engine, HitboxIds.ConfirmChangeButton);

        // Hoàn thành hướng dẫn: nhận tiền Trà sữa Size M (24.000đ) + 25% tip (6.000đ) = 30.000đ, lưu cờ đã xem và mở khóa đồng hồ ngày
        Assert.Equal(GameState.Playing, engine.State);
        Assert.False(engine.Session.GuidedTutorial.IsActive);
        Assert.Equal(GuidedTutorialStep.Completed, engine.Session.GuidedTutorial.Step);
        Assert.True(engine.HasSeenTutorial);
        Assert.Equal("1", storage.Load(GameConstants.TutorialSeenStorageKey));
        Assert.Equal(30_000, engine.Session.Money);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Hoàn thành hướng dẫn!");

        AdvanceSeconds(engine, 1.0);
        Assert.True(engine.Session.TimeRemaining < 179.5);

        // Lần chơi sau trên cùng storage không tự bật lại GuidedTutorial
        var secondEngine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(secondEngine, HitboxIds.NewGameButton);
        Assert.False(secondEngine.Session.GuidedTutorial.IsActive);
    }

    [Fact]
    public void RecipeBook_DisplaysDetailedRecipesForEveryUnlockedDrinkAndSnackItem()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // Ngày 1: Sổ Công Thức hiển thị đủ cả 2 đồ uống mở sẵn lẫn 2 món ăn vặt mở sẵn kèm thành phần & thời gian
        ClickHitbox(engine, HitboxIds.RecipeBookButton);
        var day1Book = engine.Render();

        Assert.Contains(day1Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa trân châu");
        Assert.Contains(day1Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà đào cam sả");
        Assert.Contains(day1Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cá viên chiên");
        Assert.Contains(day1Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Cá viên + Xiên que + Tương ớt"));
        Assert.Contains(day1Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bánh tráng trộn");
        Assert.Contains(day1Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Bánh tráng + Trứng cút"));
        Assert.DoesNotContain(day1Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Khoai tây lắc phô mai");

        ClickHitbox(engine, HitboxIds.CloseRecipeBookButton);

        // Mở khóa thêm Khoai tây lắc phô mai trong Shop -> tự động hiển thị công thức trong Sổ Công Thức
        engine.Session.Money = 200_000;
        engine.Session.TimeRemaining = 0.05;
        AdvanceSeconds(engine, 0.05);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockCheeseFriesId));
        ClickHitbox(engine, HitboxIds.NextDayButton);

        ClickHitbox(engine, HitboxIds.RecipeBookButton);
        var day2Book = engine.Render();
        Assert.Contains(day2Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Khoai tây lắc phô mai");
        Assert.Contains(day2Book.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Bột phô mai lắc"));
    }

    [Fact]
    public void DrinkSize_CustomerOrdersSizeL_WrongSizePenalizes_ExactSizePaysSurchargeAndTip()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

        // Khách 1 & Khách 2: slot 0, 1 món (0.5 >= 0.2), index 0 (Trà sữa trân châu 20k), size index 2 = Large (+8k => 28k)
        var engine = new GameEngine(
            new SequenceRandomSource([0.5, 0.5, 0.1], [0, 0, 2, 0, 0, 0, 2, 0]),
            storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        AdvanceSeconds(engine, 1.5);
        var customer1 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(MenuCatalog.DrinkPearlMilkTeaId, customer1.Order.Items[0].MenuItemId);
        Assert.Equal(DrinkSize.Large, customer1.Order.Items[0].DrinkSize);
        Assert.Equal(28_000, customer1.Order.TotalPrice);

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

        // Chờ khách 2 xuất hiện cũng gọi Trà sữa Size L (28.000đ)
        AdvanceSeconds(engine, 7.0);
        var customer2 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(DrinkSize.Large, customer2.Order.Items[0].DrinkSize);

        // Chọn đúng Size L tại Drink Station rồi pha và giao -> khách gọi Tính tiền (đưa đủ 28k vì double=0.1 < 0.25) -> thu 28k + 7k tip = 35.000đ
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
        Assert.Contains(counterBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "28k");

        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer2.SlotIndex));
        Assert.Equal(CustomerPhase.WaitingToPay, customer2.Phase);
        Assert.Equal(0, customer2.ChangeDue);

        // Khách đưa vừa đủ -> bấm thu tiền trực tiếp không cần mở Tủ tiền
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer2.SlotIndex));
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Null(engine.Session.CustomerSlots[customer2.SlotIndex]);
        Assert.Equal(35_000, engine.Session.Money);
        Assert.Equal(1, engine.Session.CustomersServed);
        Assert.Contains(SoundEvent.ServeSuccess, engine.Render().SoundEvents);
    }

    [Fact]
    public void CustomerJourney_OrdersAtCashierThenWalksToTable_ShowsOrderAboveHeadImmediately_AndStaffModelsRespond()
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
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "ORDER (0/4)");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bàn 1");
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bàn 4");

        // Khách vừa bước vào cửa (EnteringCounter) đã hiển thị ngay bong bóng món + Size M trên đầu khách
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(CustomerPhase.EnteringCounter, customer.Phase);
        Assert.Equal(3, customer.TableNumber);
        Assert.True(engine.Session.HasCustomerAtCashier);

        var enteringBatch = engine.Render();
        Assert.Contains(enteringBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "M");

        AdvanceSeconds(engine, 0.5);
        Assert.Equal(CustomerPhase.OrderingAtCounter, customer.Phase);
        Assert.Equal(customer.MaxPatience, customer.Patience, precision: 4);

        var orderingBatch = engine.Render();
        Assert.Contains(orderingBatch.Hitboxes, h => h.Id == HitboxIds.ConfirmOrderButton);
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "✓ Xác nhận đơn");
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Xác nhận?");
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "#1 • Bàn 3");
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa [M] + Cá viên");
        // Tên từng món hiển thị trực tiếp trong bong bóng trên đầu khách lúc order tại quầy
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa" && c.X < 300);
        Assert.Contains(orderingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cá viên" && c.X < 300);

        // Chưa bấm Xác nhận đơn -> khách vẫn đứng chờ tại Quầy Thu Ngân (không tự đi ra bàn, không giảm kiên nhẫn)
        AdvanceSeconds(engine, 2.5);
        Assert.Equal(CustomerPhase.OrderingAtCounter, customer.Phase);
        Assert.False(customer.OrderConfirmed);
        Assert.Equal(customer.MaxPatience, customer.Patience, precision: 4);

        // Nhân viên bấm "✓ Xác nhận đơn" -> khách lập tức di chuyển về Bàn 3 (WalkingToTable -> SeatedWaiting)
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        Assert.True(customer.OrderConfirmed);
        Assert.Equal(CustomerPhase.WalkingToTable, customer.Phase);
        Assert.False(engine.Session.HasCustomerAtCashier);

        AdvanceSeconds(engine, 0.70);
        Assert.Equal(CustomerPhase.SeatedWaiting, customer.Phase);
        Assert.True(customer.Patience < customer.MaxPatience);

        // Khi ngồi tại Bàn 3 (center X = 598): tên món vẫn hiển thị rõ trên đầu khách tại bàn
        var seatedBatch = engine.Render();
        Assert.Contains(seatedBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa" && c.X > 500);
        Assert.Contains(seatedBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cá viên" && c.X > 500);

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

    [Fact]
    public void CashRegisterDrawer_ValidatesShortExcessClearAndExactChangeUsingVndBills_AndFreezesGameClock()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

        // Khách 1 gọi Trà sữa trân châu Size M (24.000đ); ép khách trả 50.000đ -> cần thối 26.000đ
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0, 0, 1, 0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;

        // Giao xong món -> khách chuyển sang WaitingToPay
        ClickHitbox(engine, HitboxIds.DrinkSize(DrinkSize.Medium));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        Assert.Equal(CustomerPhase.WaitingToPay, customer.Phase);
        customer.PaidAmount = 50_000;
        Assert.Equal(26_000, customer.ChangeDue);

        // Bấm vào khách -> mở Tủ tiền với đủ 5 mệnh giá 1k, 2k, 5k, 10k, 20k
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        Assert.Equal(GameState.CashRegister, engine.State);

        var drawerBatch = engine.Render();
        foreach (var denom in CashRegisterState.Denominations)
        {
            Assert.Contains(drawerBatch.Hitboxes, h => h.Id == HitboxIds.CashBill(denom));
        }

        // Thời gian ca làm đóng băng khi đang thối tiền trong Tủ tiền
        var timeBefore = engine.Session.TimeRemaining;
        AdvanceSeconds(engine, 5.0);
        Assert.Equal(timeBefore, engine.Session.TimeRemaining, precision: 5);

        // Chọn thiếu (20k) rồi bấm Trả tiền thối -> báo "Thối thiếu 6.000đ!" và giữ Tủ tiền mở
        ClickHitbox(engine, HitboxIds.CashBill(20_000));
        ClickHitbox(engine, HitboxIds.ConfirmChangeButton);
        Assert.Equal(GameState.CashRegister, engine.State);
        Assert.Contains("Thối thiếu 6.000đ", engine.Session.CashRegister.FeedbackMessage);
        Assert.Contains(SoundEvent.CustomerAngry, engine.Render().SoundEvents);

        // Chọn dư (20k + 10k = 30k) rồi bấm Trả tiền thối -> báo "Thối dư 4.000đ!"
        ClickHitbox(engine, HitboxIds.CashBill(10_000));
        ClickHitbox(engine, HitboxIds.ConfirmChangeButton);
        Assert.Equal(GameState.CashRegister, engine.State);
        Assert.Contains("Thối dư 4.000đ", engine.Session.CashRegister.FeedbackMessage);

        // Bấm Xóa lại -> đặt số tiền chọn về 0đ
        ClickHitbox(engine, HitboxIds.ClearChangeButton);
        Assert.Equal(0, engine.Session.CashRegister.SelectedChangeAmount);

        // Chọn đúng 26.000đ bằng 10k + 10k + 2k + 2k + 2k và bấm Trả tiền thối -> hoàn tất đơn + 25% tip (24k + 6k = 30.000đ)
        ClickHitbox(engine, HitboxIds.CashBill(10_000));
        ClickHitbox(engine, HitboxIds.CashBill(10_000));
        ClickHitbox(engine, HitboxIds.CashBill(2_000));
        ClickHitbox(engine, HitboxIds.CashBill(2_000));
        ClickHitbox(engine, HitboxIds.CashBill(2_000));
        Assert.Equal(26_000, engine.Session.CashRegister.SelectedChangeAmount);

        ClickHitbox(engine, HitboxIds.ConfirmChangeButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(30_000, engine.Session.Money);
        Assert.Equal(1, engine.Session.CustomersServed);
        Assert.Contains(SoundEvent.ServeSuccess, engine.Render().SoundEvents);
    }

    [Fact]
    public void LofiMusicPlayer_ListsTrendingTracks_AllowsSwitchingAndToggling_AndPersistsAcrossReload()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        var timeBefore = engine.Session.TimeRemaining;
        ClickHitbox(engine, HitboxIds.HudMusicButton);
        Assert.Equal(GameState.MusicPlayer, engine.State);

        var musicBatch = engine.Render();
        Assert.Contains(musicBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Nhạc Nền Quán • Nhạc Có Lời & Lofi Không Lời");
        Assert.Equal(8, LofiMusicCatalog.AllTracks.Count);
        Assert.Equal(4, LofiMusicCatalog.VocalTracks.Count);
        Assert.Equal(4, LofiMusicCatalog.InstrumentalTracks.Count);

        var trackBoxes = new List<Hitbox>();
        foreach (var track in LofiMusicCatalog.AllTracks)
        {
            if (track.HasVocals)
            {
                Assert.NotNull(track.YouTubeVideoId);
                Assert.Equal(11, track.YouTubeVideoId!.Length);
            }
            else
            {
                Assert.Null(track.YouTubeVideoId);
            }

            var box = Assert.Single(musicBatch.Hitboxes, h => h.Id == HitboxIds.MusicTrack(track.Id));
            trackBoxes.Add(box);
            Assert.Contains(musicBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == track.Title);
        }

        // Kiểm tra toàn bộ 8 ô nhạc 2 cột không chồng lấn nhau và nằm gọn trong khung 1280x720
        for (var i = 0; i < trackBoxes.Count; i++)
        {
            var a = trackBoxes[i];
            Assert.True(a.X >= 0 && a.X + a.Width <= GameConstants.LogicalWidth);
            Assert.True(a.Y >= 0 && a.Y + a.Height <= GameConstants.LogicalHeight);
            for (var j = i + 1; j < trackBoxes.Count; j++)
            {
                var b = trackBoxes[j];
                var separated = a.X + a.Width <= b.X || b.X + b.Width <= a.X || a.Y + a.Height <= b.Y || b.Y + b.Height <= a.Y;
                Assert.True(separated);
            }
        }

        // Đồng hồ ngày đóng băng khi mở Máy Phát Nhạc
        AdvanceSeconds(engine, 3.0);
        Assert.Equal(timeBefore, engine.Session.TimeRemaining, precision: 5);

        // Chọn bản có lời "Từng Ngày Yêu Em (Có lời)"
        ClickHitbox(engine, HitboxIds.MusicTrack(LofiMusicCatalog.TungNgayYeuEmId));
        Assert.Equal(LofiMusicCatalog.TungNgayYeuEmId, engine.Session.ActiveMusicTrackId);
        Assert.True(LofiMusicCatalog.GetTrack(engine.Session.ActiveMusicTrackId).HasVocals);
        Assert.True(engine.Session.IsMusicPlaying);

        // Chuyển sang bản Lofi không lời "Sài Gòn Mưa Phùn (Lofi)" -> lưu vào save
        ClickHitbox(engine, HitboxIds.MusicTrack(LofiMusicCatalog.SaigonRainId));
        Assert.Equal(LofiMusicCatalog.SaigonRainId, engine.Session.ActiveMusicTrackId);
        Assert.False(LofiMusicCatalog.GetTrack(engine.Session.ActiveMusicTrackId).HasVocals);
        Assert.True(engine.Session.IsMusicPlaying);

        // Bấm Tạm dừng nhạc nền -> chuyển sang false
        ClickHitbox(engine, HitboxIds.MusicTogglePlayButton);
        Assert.False(engine.Session.IsMusicPlaying);

        // Đóng máy nhạc -> quay về Playing
        ClickHitbox(engine, HitboxIds.CloseMusicPlayerButton);
        Assert.Equal(GameState.Playing, engine.State);

        // Tải lại từ storage -> khôi phục đúng bản nhạc Lofi không lời & trạng thái phát
        var reloaded = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(reloaded, HitboxIds.ContinueButton);
        Assert.Equal(LofiMusicCatalog.SaigonRainId, reloaded.Session.ActiveMusicTrackId);
        Assert.False(reloaded.Session.IsMusicPlaying);
    }

    [Fact]
    public void DayNightWindowAndClosingFlow_AnimatesSunriseToNight_AndRequiresCloseShopThenOpenNextDay()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // 08:00 sáng: bầu trời bình minh & mặt trời mọc
        Assert.Equal("08:00", DayTimeClock.FormatClock(engine.Session.TimeRemaining));
        var morningBatch = engine.Render();
        var morningSky = Assert.Single(morningBatch.Commands, c => c.Kind == RenderCommandKind.GradientRect && c.X == 294 && c.Y == 72);
        Assert.Contains(morningBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "08:00");

        // 14:30 chiều: màu trời sáng xanh khác với bình minh
        engine.Session.TimeRemaining = 90.0;
        var noonBatch = engine.Render();
        var noonSky = Assert.Single(noonBatch.Commands, c => c.Kind == RenderCommandKind.GradientRect && c.X == 294 && c.Y == 72);
        Assert.NotEqual(morningSky.Fill, noonSky.Fill);
        Assert.Contains(noonBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "14:30");

        // 21:00 tối: trời đêm tối có sao/trăng, hiện nút Đóng quán, bấm Đóng quán -> Shop -> Mở quán Ngày 2 (08:00)
        engine.Session.TimeRemaining = 0.05;
        AdvanceSeconds(engine, 0.1);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.True(engine.Session.IsClosingTime);

        var nightBatch = engine.Render();
        var nightSky = Assert.Single(nightBatch.Commands, c => c.Kind == RenderCommandKind.GradientRect && c.X == 294 && c.Y == 72);
        Assert.Equal("#101733", nightSky.Fill);
        Assert.Contains(nightBatch.Hitboxes, h => h.Id == HitboxIds.CloseShopButton);

        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Mở quán Ngày 2 (08:00)");

        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(2, engine.Session.Day);
        Assert.Equal("08:00", DayTimeClock.FormatClock(engine.Session.TimeRemaining));
    }

    [Fact]
    public void ShopExpansion_LockedAtLevel1_UnlocksOnLevelUp_ExpandsTablesCounterTrayAndPersists()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // Ngày 1 (Cấp 1): 4 bàn, 2 Quầy ly, 3 Khay giữ nóng; thử mua Mở Rộng Quán trong Shop bị khóa
        Assert.Equal(1, engine.Session.ShopLevel);
        Assert.Equal(4, engine.Session.ActiveCustomerSlotCount);
        Assert.Equal(2, engine.Session.DrinkCounterCapacity);
        Assert.Equal(3, engine.Session.WarmingTrayCapacity);

        engine.Session.Money = 500_000;
        engine.Session.TimeRemaining = 0.05;
        AdvanceSeconds(engine, 0.1);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.ShopExpansionId));
        Assert.Equal(0, engine.Session.ShopExpansionLevel);
        Assert.Equal(500_000, engine.Session.Money);

        // Sang Ngày 2 -> Lên Cấp 2 -> Mở Rộng Quán Cấp 1 (120.000đ) -> 5 bàn, 3 Quầy ly, 4 Khay nóng
        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(2, engine.Session.ShopLevel);
        engine.Session.TimeRemaining = 0.05;
        AdvanceSeconds(engine, 0.1);
        ClickHitbox(engine, HitboxIds.CloseShopButton);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.ShopExpansionId));
        Assert.Equal(1, engine.Session.ShopExpansionLevel);
        Assert.Equal(380_000, engine.Session.Money);
        Assert.Equal(5, engine.Session.ActiveCustomerSlotCount);
        Assert.Equal(3, engine.Session.DrinkCounterCapacity);
        Assert.Equal(4, engine.Session.WarmingTrayCapacity);

        // Thử mua tiếp Cấp 2 khi mới Cấp 2 -> bị chặn (yêu cầu Cấp 3)
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.ShopExpansionId));
        Assert.Equal(1, engine.Session.ShopExpansionLevel);

        // Mở quán Ngày 3 -> Cấp 3 -> kiểm tra Bàn 5 hiển thị, sau đó mua Mở Rộng Quán Cấp 2 (220.000đ) -> 6 bàn, 4 Quầy ly
        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(3, engine.Session.ShopLevel);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bàn 5");

        engine.Session.TimeRemaining = 0.05;
        AdvanceSeconds(engine, 0.1);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.ShopExpansionId));
        Assert.Equal(2, engine.Session.ShopExpansionLevel);
        Assert.Equal(160_000, engine.Session.Money);
        Assert.Equal(6, engine.Session.ActiveCustomerSlotCount);
        Assert.Equal(4, engine.Session.DrinkCounterCapacity);

        ClickHitbox(engine, HitboxIds.NextDayButton);
        var expandedBatch = engine.Render();
        Assert.Contains(expandedBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bàn 6");
        Assert.Contains(expandedBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "★ QUÁN MỞ RỘNG ★");

        // Tải lại từ storage -> giữ nguyên ShopExpansionLevel = 2 (6 bàn)
        var reloaded = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(reloaded, HitboxIds.ContinueButton);
        Assert.Equal(2, reloaded.Session.ShopExpansionLevel);
        Assert.Equal(6, reloaded.Session.ActiveCustomerSlotCount);
    }

    [Fact]
    public void NewMenuItems_BlackCoffeeMilkCoffeeFriedSausageAndShakenMango_CanBePreparedServedAndShownInRecipeBook()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // 1. Pha Cà phê đen đá (Cà Phê + Đường Đen + Đá Viên) -> quầy ly slot 0
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngCoffeeId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBrownSugarId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngIceCubeId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
        Assert.Equal(MenuCatalog.DrinkBlackCoffeeId, engine.Session.DrinkStation.DrinkCounterSlots[0]);

        // 2. Pha Cà phê sữa đá (Cà Phê + Sữa Đặc + Đá Viên) Size M -> quầy ly slot 1
        ClickHitbox(engine, HitboxIds.DrinkSize(DrinkSize.Medium));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngCoffeeId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngCondensedMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngIceCubeId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
        Assert.Equal(MenuCatalog.DrinkMilkCoffeeId, engine.Session.DrinkStation.DrinkCounterSlots[1]);
        Assert.Equal(DrinkSize.Medium, engine.Session.DrinkStation.DrinkCounterSizes[1]);

        // 3. Chế biến song song Xúc xích chiên (Bếp Chiên 2.8s) và Xoài lắc muối ớt (Quầy Trộn 2.2s)
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedSausageId));
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackShakenMangoId));
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.True(engine.Session.SnackStation.Mixer.IsCooking);

        AdvanceSeconds(engine, 2.3);
        Assert.Contains(MenuCatalog.SnackShakenMangoId, engine.Session.SnackStation.WarmingTraySlots);
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);

        AdvanceSeconds(engine, 0.7);
        Assert.Contains(MenuCatalog.SnackFriedSausageId, engine.Session.SnackStation.WarmingTraySlots);

        // 4. Mở Sổ Công Thức -> hiển thị đủ 4 món mới + thành phần
        ClickHitbox(engine, HitboxIds.RecipeBookButton);
        var recipeBatch = engine.Render();
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cà phê đen đá");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cà phê sữa đá");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Xúc xích chiên");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Xoài lắc muối ớt");
        ClickHitbox(engine, HitboxIds.CloseRecipeBookButton);

        // 5. Khi mở khóa toàn bộ 10 món: tab Cốt trà hiện 4 nút lớn (2x2), và 3 nút Bếp Chiên không chồng lấn trong 1280x720
        engine.Session.UnlockedMenuItemIds.Add(MenuCatalog.DrinkMatchaCheeseId);
        engine.Session.UnlockedMenuItemIds.Add(MenuCatalog.SnackCheeseFriesId);
        var fullBatch = engine.Render();

        var ingredientBoxes = fullBatch.Hitboxes.Where(h => h.Id.StartsWith(HitboxIds.IngredientPrefix, StringComparison.Ordinal)).ToList();
        var sizeBoxes = fullBatch.Hitboxes.Where(h => h.Id.StartsWith(HitboxIds.DrinkSizePrefix, StringComparison.Ordinal)).ToList();
        var fryerBoxes = fullBatch.Hitboxes
            .Where(h => h.Id is "snack_cook_ca_vien_chien" or "snack_cook_xuc_xich_chien" or "snack_cook_khoai_tay_lac_pho_mai")
            .ToList();

        Assert.Equal(4, ingredientBoxes.Count);
        Assert.Equal(3, fryerBoxes.Count);
        Assert.All(ingredientBoxes, box => Assert.All(sizeBoxes, sBox => Assert.True(box.Y + box.Height < sBox.Y)));
        for (var i = 0; i < fryerBoxes.Count; i++)
        {
            Assert.True(fryerBoxes[i].X >= 666 && fryerBoxes[i].X + fryerBoxes[i].Width <= 964);
            for (var j = i + 1; j < fryerBoxes.Count; j++)
            {
                var a = fryerBoxes[i];
                var b = fryerBoxes[j];
                Assert.True(a.X + a.Width <= b.X || b.X + b.Width <= a.X);
            }
        }
    }

    [Fact]
    public void CashierManualOrderConfirmation_CanConfirmByClickingOrderingCustomer_AndShowsNewMenuNamesOnHead()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

        // Đơn 2 món (< 0.20): Bàn 2 (slot 1), món 1 = Cà phê sữa đá (idx 5) Size S (idx 0), món 2 = Xoài lắc muối ớt (idx 7)
        var engine = new GameEngine(new SequenceRandomSource([0.1, 0.5], [1, 5, 0, 7, 0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        AdvanceSeconds(engine, 2.0);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(CustomerPhase.OrderingAtCounter, customer.Phase);
        Assert.False(customer.OrderConfirmed);
        Assert.Equal(MenuCatalog.DrinkMilkCoffeeId, customer.Order.Items[0].MenuItemId);
        Assert.Equal(MenuCatalog.SnackShakenMangoId, customer.Order.Items[1].MenuItemId);

        // Bong bóng trên đầu khách tại quầy hiện rõ tên ngắn "CF Sữa" & "Xoài lắc"
        var atCounterBatch = engine.Render();
        Assert.Contains(atCounterBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "CF Sữa" && c.X < 300);
        Assert.Contains(atCounterBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Xoài lắc" && c.X < 300);

        // Bấm trực tiếp vào khách đang đứng order tại quầy (khi tay rỗng) cũng xác nhận đơn và cho khách về Bàn 2
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        Assert.True(customer.OrderConfirmed);
        Assert.Equal(CustomerPhase.WalkingToTable, customer.Phase);

        AdvanceSeconds(engine, 0.7);
        Assert.Equal(CustomerPhase.SeatedWaiting, customer.Phase);

        // Khi ngồi ở Bàn 2: bong bóng trên đầu vẫn hiện rõ "CF Sữa" & "Xoài lắc"
        var atTableBatch = engine.Render();
        Assert.Contains(atTableBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "CF Sữa" && c.X > 400);
        Assert.Contains(atTableBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Xoài lắc" && c.X > 400);
    }

    [Fact]
    public void OnlineDeliveryShippers_AcceptOrderShipperArrives_AndDeliversForInstantAppWalletPayout()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

        // Khách tại quầy dùng 1 double (0.5) + 4 ints (0,0,0,0).
        // Sau 11.5s, Đơn Online Slot 0 nổ: brand=1 (GrabFood), double=0.1 (2 món): Cà phê sữa đá (5) Size S (0) + Xúc xích chiên (6)
        var engine = new GameEngine(new SequenceRandomSource([0.5, 0.1, 0.5], [0, 0, 0, 0, 1, 5, 0, 6]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        var idleBatch = engine.Render();
        Assert.Contains(idleBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "SHIP (0/2)");

        // Đợi tới mốc 11.5s -> Đơn GrabFood mới nổ ở trạng thái PendingAccept
        AdvanceSeconds(engine, 11.6);
        var onlineOrder = Assert.Single(engine.Session.OnlineOrderSlots, o => o != null)!;
        Assert.Equal(DeliveryBrand.GrabFood, onlineOrder.Brand);
        Assert.Equal(OnlineOrderPhase.PendingAccept, onlineOrder.Phase);
        Assert.Equal(2, onlineOrder.Order.Items.Count);
        Assert.Equal(MenuCatalog.DrinkMilkCoffeeId, onlineOrder.Order.Items[0].MenuItemId);
        Assert.Equal(MenuCatalog.SnackFriedSausageId, onlineOrder.Order.Items[1].MenuItemId);

        var pendingBatch = engine.Render();
        Assert.Contains(pendingBatch.Hitboxes, h => h.Id == HitboxIds.AcceptOnlineOrder(0));
        Assert.Contains(pendingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "GrabFood");
        Assert.Contains(pendingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "✓ Nhận đơn Online");

        // Nhân viên bấm ✓ Nhận đơn Online -> Shipper GrabFood chạy tới quầy lấy hàng
        ClickHitbox(engine, HitboxIds.AcceptOnlineOrder(0));
        Assert.Equal(OnlineOrderPhase.ShipperArriving, onlineOrder.Phase);

        AdvanceSeconds(engine, 0.8);
        Assert.Equal(OnlineOrderPhase.ShipperWaiting, onlineOrder.Phase);
        var waitingBatch = engine.Render();
        Assert.Contains(waitingBatch.Hitboxes, h => h.Id == HitboxIds.OnlineOrderSlot(0));
        Assert.Contains(waitingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "GF");

        // Pha Cà phê sữa đá Size S (22k) + Chiên Xúc xích chiên (16k) rồi giao trực tiếp cho Shipper GrabFood
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngCoffeeId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngCondensedMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngIceCubeId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedSausageId));
        AdvanceSeconds(engine, 2.9);

        // Giao món 1 (Cà phê sữa đá) cho Shipper -> đánh dấu ✓ trên món 1
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.OnlineOrderSlot(0));
        Assert.True(onlineOrder.Order.Items[0].IsCompleted);
        Assert.False(onlineOrder.Order.Items[1].IsCompleted);
        Assert.Equal(0, engine.Session.Money);

        // Giao món 2 (Xúc xích chiên) cho Shipper -> thanh toán tức thì qua ví App (KHÔNG mở tủ tiền mặt!)
        // Tổng 22k + 16k = 38k + 15% thưởng giao nhanh (5.7k -> 6k) = 44.000đ
        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        ClickHitbox(engine, HitboxIds.OnlineOrderSlot(0));

        Assert.Equal(GameState.Playing, engine.State);
        Assert.False(engine.Session.CashRegister.IsOpen);
        Assert.Null(engine.Session.OnlineOrderSlots[0]);
        Assert.Equal(44_000, engine.Session.Money);
        Assert.Equal(44_000, engine.Session.DayRevenue);
        Assert.Equal(1, engine.Session.OnlineOrdersCompleted);
        Assert.Equal(1, engine.Session.CustomersServed);

        var doneBatch = engine.Render();
        Assert.Contains(SoundEvent.ServeSuccess, doneBatch.SoundEvents);
        Assert.Contains(doneBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "+44.000đ (GrabFood)");
    }

    [Fact]
    public void OnlineDeliveryShippers_SupportsAllBrands_UnacceptedExpiresSafely_AndWrongItemPenalizesReputation()
    {
        // Đủ 4 thương hiệu giao hàng: ShopeeFood, GrabFood, Xanh SM, BeFood với màu nhận diện riêng
        Assert.Equal(4, DeliveryBrandCatalog.AllBrands.Count);
        Assert.Contains(DeliveryBrandCatalog.AllBrands, b => b.Brand == DeliveryBrand.ShopeeFood && b.Name == "ShopeeFood");
        Assert.Contains(DeliveryBrandCatalog.AllBrands, b => b.Brand == DeliveryBrand.GrabFood && b.Name == "GrabFood");
        Assert.Contains(DeliveryBrandCatalog.AllBrands, b => b.Brand == DeliveryBrand.XanhSM && b.Name == "Xanh SM");
        Assert.Contains(DeliveryBrandCatalog.AllBrands, b => b.Brand == DeliveryBrand.BeFood && b.Name == "BeFood");

        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");

        // Khách 1: 4 ints (0,0,0,0), 1 double (0.5).
        // Đơn Online 1: ShopeeFood (0), 1 món (0.5), Trà sữa (0) Size S (0) -> không bấm nhận, tự hết hạn sau 20s không trừ tim.
        // Đơn Online 2: Xanh SM (2), 1 món (0.5), Trà sữa (0) Size S (0) -> nhận đơn rồi giao sai món -> mất 1 tim.
        var engine = new GameEngine(new SequenceRandomSource([0.5, 0.5, 0.5], [0, 0, 0, 0, 0, 0, 0, 2, 0, 0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // Đơn ShopeeFood nổ lúc 11.5s -> bỏ qua 30.1s -> hết hạn nhận an toàn, giữ nguyên 5 Tim
        AdvanceSeconds(engine, 11.6);
        var shopeeOrder = Assert.Single(engine.Session.OnlineOrderSlots, o => o != null)!;
        Assert.Equal(DeliveryBrand.ShopeeFood, shopeeOrder.Brand);

        AdvanceSeconds(engine, 30.1);
        Assert.Null(engine.Session.OnlineOrderSlots[0]);
        Assert.Equal(5, engine.Session.Reputation);

        // Đơn thứ 2 là Xanh SM (vì OnlineOrderSpawnTimer Ngày 1 là 18.0s từ lúc 11.5s -> nổ lúc 29.5s ở Slot 1)
        var xanhSmOrder = Assert.Single(engine.Session.OnlineOrderSlots, o => o != null)!;
        Assert.Equal(DeliveryBrand.XanhSM, xanhSmOrder.Brand);
        ClickHitbox(engine, HitboxIds.AcceptOnlineOrder(xanhSmOrder.SlotIndex));
        AdvanceSeconds(engine, 0.8);
        Assert.Equal(OnlineOrderPhase.ShipperWaiting, xanhSmOrder.Phase);

        // Giao nhầm Cá viên chiên cho Shipper Xanh SM đang chờ Trà sữa -> trừ 1 Tim Reputation
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        AdvanceSeconds(engine, 3.1);
        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        ClickHitbox(engine, HitboxIds.OnlineOrderSlot(xanhSmOrder.SlotIndex));

        Assert.Null(engine.Session.OnlineOrderSlots[xanhSmOrder.SlotIndex]);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.Equal(1, engine.Session.CustomersLost);
        Assert.Contains(SoundEvent.CustomerAngry, engine.Render().SoundEvents);
    }

    [Fact]
    public void CustomerFeedback_RecordsNaturalRoastsAndPraise_AndFeedbackOverlayScrollsCleanly()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // 1. Tạo tình huống khách đợi hết giờ -> khách chửi quán tự nhiên (1★) & hiện banner nóng
        AdvanceSeconds(engine, 1.6);
        var c1 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        AdvanceSeconds(engine, 0.7);
        c1.Patience = 0.05;
        AdvanceSeconds(engine, 0.1);

        Assert.Single(engine.Session.CustomerFeedbacks);
        var roastEntry = engine.Session.CustomerFeedbacks[0];
        Assert.Equal(1, roastEntry.Rating);
        Assert.True(roastEntry.IsAngryRoast);
        Assert.Equal(1, engine.Session.UnreadFeedbackCount);
        Assert.NotNull(engine.Session.LiveFeedbackBannerText);

        // 2. Thêm nhiều góp ý để kiểm tra cuộn trang trong Bảng Góp Ý
        for (var i = 0; i < 5; i++)
        {
            CustomerFeedbackCatalog.CreateEntry(
                engine.Session,
                i % 2 == 0 ? CustomerFeedbackKind.GreatServed : CustomerFeedbackKind.WrongItem,
                "Trà sữa [M]",
                new SequenceRandomSource([0.5], [0]));
        }

        Assert.Equal(6, engine.Session.CustomerFeedbacks.Count);
        Assert.Equal(6, engine.Session.UnreadFeedbackCount);

        // Mở Bảng Góp Ý từ HUD -> reset UnreadFeedbackCount = 0 và hiển thị các thẻ đánh giá
        ClickHitbox(engine, HitboxIds.HudFeedbackButton);
        Assert.Equal(GameState.Feedback, engine.State);
        Assert.Equal(0, engine.Session.UnreadFeedbackCount);

        var feedbackBatch = engine.Render();
        Assert.Contains(feedbackBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Góp Ý & Đánh Giá Khách Hàng");
        Assert.Contains(feedbackBatch.Hitboxes, h => h.Id == HitboxIds.FeedbackScrollUpButton);
        Assert.Contains(feedbackBatch.Hitboxes, h => h.Id == HitboxIds.FeedbackScrollDownButton);

        ClickHitbox(engine, HitboxIds.FeedbackScrollDownButton);
        Assert.Equal(1, engine.Session.FeedbackScrollOffset);
        ClickHitbox(engine, HitboxIds.FeedbackScrollUpButton);
        Assert.Equal(0, engine.Session.FeedbackScrollOffset);

        ClickHitbox(engine, HitboxIds.CloseFeedbackButton);
        Assert.Equal(GameState.Playing, engine.State);
    }

    [Fact]
    public void OrderListBoard_SupportsScrollingThroughMoreThanThreeOrders()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new SequenceRandomSource([0.5], [0, 0, 0, 1, 0, 0, 2, 0, 0, 3, 0, 0]), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // Nạp 4 khách đang ngồi chờ món tại 4 bàn
        for (var i = 0; i < 4; i++)
        {
            engine.Session.CustomerSlots[i] = new CustomerState
            {
                SlotIndex = i,
                OrderSequence = i + 1,
                Order = new CustomerOrder([new OrderItemState(MenuCatalog.DrinkPearlMilkTeaId, DrinkSize.Small)]),
                MaxPatience = 55.0,
                Patience = 55.0,
                Phase = CustomerPhase.SeatedWaiting,
                OrderConfirmed = true,
                AvatarVariant = i % 4
            };
        }

        var topBatch = engine.Render();
        Assert.Contains(topBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "ORDER (4/4)");
        Assert.Contains(topBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "#1 • Bàn 1");
        Assert.DoesNotContain(topBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "#4 • Bàn 4");

        // Bấm nút cuộn xuống ▼ -> hiện #2, #3, #4
        ClickHitbox(engine, HitboxIds.OrderScrollDownButton);
        Assert.Equal(1, engine.Session.OrderListScrollOffset);
        var scrolledBatch = engine.Render();
        Assert.Contains(scrolledBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "#4 • Bàn 4");
        Assert.DoesNotContain(scrolledBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "#1 • Bàn 1");

        // Bấm nút cuộn lên ▲ -> quay lại #1
        ClickHitbox(engine, HitboxIds.OrderScrollUpButton);
        Assert.Equal(0, engine.Session.OrderListScrollOffset);
    }
}

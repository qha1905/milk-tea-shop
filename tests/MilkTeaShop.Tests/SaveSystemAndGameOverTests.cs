using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.Tests;

public class SaveSystemAndGameOverTests
{
    private sealed class FakeRandomSource : IRandomSource
    {
        public double NextDouble() => 0.5;
        public int NextInt(int minInclusive, int maxExclusive) => minInclusive;
    }

    private sealed class InMemoryStorageAdapter : IStorageAdapter
    {
        private readonly Dictionary<string, string> _store = new();

        public string? Load(string key) => _store.TryGetValue(key, out var value) ? value : null;
        public void Save(string key, string value) => _store[key] = value;
        public void Remove(string key) => _store.Remove(key);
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

    private static void ClickHitbox(GameEngine engine, string hitboxId)
    {
        var batch = engine.Render();
        var box = Assert.Single(batch.Hitboxes, h => h.Id == hitboxId);
        var x = box.X + box.Width / 2;
        var y = box.Y + box.Height / 2;
        engine.Update(0.016, new InputState(x, y, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(x, y, IsPointerDown: false, JustPressed: false, JustReleased: true));
    }

    private static void StartNewGameIntoPlaying(GameEngine engine)
    {
        ClickHitbox(engine, HitboxIds.NewGameButton);
        if (engine.Session.GuidedTutorial.IsActive)
        {
            ClickHitbox(engine, HitboxIds.SkipGuidedTutorialButton);
        }
    }

    private static void AdvanceUntilSeated(GameEngine engine, CustomerState customer)
    {
        if (!customer.OrderConfirmed)
        {
            ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        }

        AdvanceSeconds(engine, 1.0, step: 0.05);
        Assert.Equal(CustomerPhase.SeatedWaiting, customer.Phase);
    }

    [Fact]
    public void ReputationReachingZero_FromPatienceOrWrongDelivery_TransitionsImmediatelyToGameOver()
    {
        // Trường hợp 1: Hết Patience khiến Reputation chạm 0
        var patienceEngine = new GameEngine(new FakeRandomSource(), new InMemoryStorageAdapter());
        StartNewGameIntoPlaying(patienceEngine);
        AdvanceSeconds(patienceEngine, 1.5);
        var customer = Assert.Single(patienceEngine.Session.CustomerSlots, c => c != null)!;
        AdvanceUntilSeated(patienceEngine, customer);
        patienceEngine.Session.Reputation = 1;
        customer.Patience = 0.2;

        AdvanceSeconds(patienceEngine, 0.2);

        Assert.Equal(GameState.GameOver, patienceEngine.State);
        Assert.Equal(0, patienceEngine.Session.Reputation);

        var timeAtGameOver = patienceEngine.Session.TimeRemaining;
        AdvanceSeconds(patienceEngine, 5.0);
        Assert.Equal(GameState.GameOver, patienceEngine.State);
        Assert.Equal(timeAtGameOver, patienceEngine.Session.TimeRemaining, precision: 5);

        var gameOverBatch = patienceEngine.Render();
        Assert.Contains(SoundEvent.CustomerAngry, gameOverBatch.SoundEvents);
        Assert.Contains(gameOverBatch.Hitboxes, h => h.Id == HitboxIds.RetryDayButton);
        Assert.Contains(gameOverBatch.Hitboxes, h => h.Id == HitboxIds.RestartRunButton);
        Assert.Contains(gameOverBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Thử lại ngày hiện tại");
        Assert.Contains(gameOverBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chơi lại từ đầu");

        // Trường hợp 2: Giao sai món khiến Reputation chạm 0 ngay lập tức
        var wrongServeEngine = new GameEngine(new FakeRandomSource(), new InMemoryStorageAdapter());
        StartNewGameIntoPlaying(wrongServeEngine);
        AdvanceSeconds(wrongServeEngine, 1.5);
        var targetCustomer = Assert.Single(wrongServeEngine.Session.CustomerSlots, c => c != null)!;
        wrongServeEngine.Session.Reputation = 1;

        ClickHitbox(wrongServeEngine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        AdvanceSeconds(wrongServeEngine, 3.1);
        ClickHitbox(wrongServeEngine, HitboxIds.WarmingTraySlot(0));
        ClickHitbox(wrongServeEngine, HitboxIds.CustomerSlot(targetCustomer.SlotIndex));

        Assert.Equal(GameState.GameOver, wrongServeEngine.State);
        Assert.Equal(0, wrongServeEngine.Session.Reputation);
    }

    [Fact]
    public void Menu_HidesContinueButton_WhenSaveIsMissingOrCorrupted()
    {
        var storage = new InMemoryStorageAdapter();
        var emptyEngine = new GameEngine(new FakeRandomSource(), storage);

        var emptyMenu = emptyEngine.Render();
        Assert.DoesNotContain(emptyMenu.Hitboxes, h => h.Id == HitboxIds.ContinueButton);
        Assert.Contains(emptyMenu.Hitboxes, h => h.Id == HitboxIds.NewGameButton);

        string[] invalidPayloads =
        [
            "",
            "   ",
            "{not-valid-json",
            "{}",
            """{"day":0,"money":50,"reputation":5,"unlockedMenuItemIds":["tra_sua_tran_chau","tra_dao_cam_sa","ca_vien_chien","banh_trang_tron"]}""",
            """{"day":2,"money":-1,"reputation":5,"unlockedMenuItemIds":["tra_sua_tran_chau","tra_dao_cam_sa","ca_vien_chien","banh_trang_tron"]}""",
            """{"day":2,"money":50,"reputation":0,"unlockedMenuItemIds":["tra_sua_tran_chau","tra_dao_cam_sa","ca_vien_chien","banh_trang_tron"]}""",
            """{"day":2,"money":50,"reputation":4,"drinkSpeedUpgradeLevel":9,"unlockedMenuItemIds":["tra_sua_tran_chau","tra_dao_cam_sa","ca_vien_chien","banh_trang_tron"]}""",
            """{"day":2,"money":50,"reputation":4,"unlockedMenuItemIds":["unknown_item"]}"""
        ];

        foreach (var payload in invalidPayloads)
        {
            storage.Save(GameConstants.SaveStorageKey, payload);
            var engine = new GameEngine(new FakeRandomSource(), storage);
            var menuBatch = engine.Render();
            Assert.False(engine.HasValidSave);
            Assert.DoesNotContain(menuBatch.Hitboxes, h => h.Id == HitboxIds.ContinueButton);
            Assert.Contains(menuBatch.Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        }
    }

    [Fact]
    public void Menu_ShowsContinueButton_WhenValidSaveExists_AndContinueRestoresFullSession()
    {
        var storage = new InMemoryStorageAdapter();
        var validJson = """
            {
              "day": 3,
              "money": 185,
              "reputation": 4,
              "drinkSpeedUpgradeLevel": 2,
              "snackSpeedUpgradeLevel": 1,
              "patienceUpgradeLevel": 3,
              "unlockedMenuItemIds": [
                "tra_sua_tran_chau",
                "tra_dao_cam_sa",
                "ca_vien_chien",
                "banh_trang_tron",
                "matcha_kem_cheese"
              ],
              "isMuted": true
            }
            """;
        storage.Save(GameConstants.SaveStorageKey, validJson);

        var engine = new GameEngine(new FakeRandomSource(), storage);

        Assert.True(engine.HasValidSave);
        var menuBatch = engine.Render();
        Assert.Contains(menuBatch.Hitboxes, h => h.Id == HitboxIds.ContinueButton);
        Assert.Contains(menuBatch.Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        Assert.Contains(menuBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Tiếp tục");
        Assert.Contains(menuBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chơi mới");

        ClickHitbox(engine, HitboxIds.ContinueButton);

        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(3, engine.Session.Day);
        Assert.Equal(185, engine.Session.Money);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.Equal(2, engine.Session.DrinkSpeedUpgradeLevel);
        Assert.Equal(1, engine.Session.SnackSpeedUpgradeLevel);
        Assert.Equal(3, engine.Session.PatienceUpgradeLevel);
        Assert.Contains(MenuCatalog.DrinkMatchaCheeseId, engine.Session.UnlockedMenuItemIds);
        Assert.DoesNotContain(MenuCatalog.SnackCheeseFriesId, engine.Session.UnlockedMenuItemIds);
        Assert.True(engine.Session.IsMuted);
        Assert.InRange(engine.Session.TimeRemaining, 179.95, 180.0);
    }

    [Fact]
    public void ShopNextDay_AutoSavesProgress_AndReloadsAcrossNewEngineInstance_AndNewGameOverwritesSave()
    {
        var storage = new InMemoryStorageAdapter();
        var engine = new GameEngine(new FakeRandomSource(), storage);

        StartNewGameIntoPlaying(engine);
        Assert.NotNull(storage.Load(GameConstants.SaveStorageKey));

        // Chuẩn bị cuối ngày 1: tiền đủ mua nâng cấp (400.000đ), Reputation = 3
        engine.Session.Money = 400_000;
        engine.Session.Reputation = 3;
        engine.Session.TimeRemaining = 0.05;
        engine.Update(0.05, InputState.Empty);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);

        // Mua 3 nâng cấp + mở khóa Matcha Kem Cheese + bật Mute
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId)); // -60k => 340k
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.SnackSpeedId)); // -60k => 280k
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));   // -70k => 210k
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockMatchaId)); // -100k => 110k
        ClickHitbox(engine, HitboxIds.MuteButton);
        ClickHitbox(engine, HitboxIds.NextDayButton);

        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(2, engine.Session.Day);
        Assert.Equal(110_000, engine.Session.Money);
        Assert.Equal(4, engine.Session.Reputation);

        // Mô phỏng tải lại trang với GameEngine mới đọc từ cùng IStorageAdapter
        var reloadedEngine = new GameEngine(new FakeRandomSource(), storage);
        Assert.True(reloadedEngine.HasValidSave);
        ClickHitbox(reloadedEngine, HitboxIds.ContinueButton);

        Assert.Equal(GameState.Playing, reloadedEngine.State);
        Assert.Equal(2, reloadedEngine.Session.Day);
        Assert.Equal(110_000, reloadedEngine.Session.Money);
        Assert.Equal(4, reloadedEngine.Session.Reputation);
        Assert.Equal(1, reloadedEngine.Session.DrinkSpeedUpgradeLevel);
        Assert.Equal(1, reloadedEngine.Session.SnackSpeedUpgradeLevel);
        Assert.Equal(1, reloadedEngine.Session.PatienceUpgradeLevel);
        Assert.Contains(MenuCatalog.DrinkMatchaCheeseId, reloadedEngine.Session.UnlockedMenuItemIds);
        Assert.True(reloadedEngine.Session.IsMuted);

        // Quay về Menu qua Pause và chọn Chơi mới -> ghi đè bản lưu sạch Ngày 1 (đã xem Tutorial nên vào thẳng Playing)
        ClickHitbox(reloadedEngine, HitboxIds.PauseButton);
        ClickHitbox(reloadedEngine, HitboxIds.BackToMenuButton);
        Assert.Equal(GameState.Menu, reloadedEngine.State);
        Assert.True(reloadedEngine.HasValidSave);

        ClickHitbox(reloadedEngine, HitboxIds.NewGameButton);
        Assert.Equal(GameState.Playing, reloadedEngine.State);
        Assert.Equal(1, reloadedEngine.Session.Day);
        Assert.Equal(0, reloadedEngine.Session.Money);
        Assert.Equal(5, reloadedEngine.Session.Reputation);
        Assert.Equal(0, reloadedEngine.Session.DrinkSpeedUpgradeLevel);
        Assert.Equal(8, reloadedEngine.Session.UnlockedMenuItemIds.Count);

        var restartedEngine = new GameEngine(new FakeRandomSource(), storage);
        ClickHitbox(restartedEngine, HitboxIds.ContinueButton);
        Assert.Equal(1, restartedEngine.Session.Day);
        Assert.Equal(0, restartedEngine.Session.Money);
        Assert.Equal(5, restartedEngine.Session.Reputation);
    }

    [Fact]
    public void GameOver_RetryDay_RestoresStartOfDaySave_AndRestartFromBeginning_ClearsSaveAndStartsDay1()
    {
        var storage = new InMemoryStorageAdapter();
        var engine = new GameEngine(new FakeRandomSource(), storage);

        StartNewGameIntoPlaying(engine);

        // Chuyển sang Shop cuối Ngày 1, mua nâng cấp + mở khóa món, sang Ngày 2 với 140.000đ và 4 Tim
        engine.Session.Money = 300_000;
        engine.Session.Reputation = 3;
        engine.Session.TimeRemaining = 0.05;
        engine.Update(0.05, InputState.Empty);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId)); // -60k => 240k
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockMatchaId)); // -100k => 140k
        ClickHitbox(engine, HitboxIds.NextDayButton);

        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(2, engine.Session.Day);
        Assert.Equal(140_000, engine.Session.Money);
        Assert.Equal(4, engine.Session.Reputation);

        // Giữa Ngày 2 có thay đổi tiền/khách/quầy rồi chạm 0 Tim -> GameOver
        AdvanceSeconds(engine, 1.5);
        var c1 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        AdvanceUntilSeated(engine, c1);
        engine.Session.Money = 215_000;
        engine.Session.DayRevenue = 75_000;
        engine.Session.CustomersServed = 3;
        engine.Session.DrinkStation.DrinkCounterSlots[0] = MenuCatalog.DrinkPearlMilkTeaId;
        engine.Session.Reputation = 1;
        c1.Patience = 0.1;
        AdvanceSeconds(engine, 0.1);
        Assert.Equal(GameState.GameOver, engine.State);

        // 1. Chọn Thử lại ngày hiện tại -> khôi phục đúng bản lưu đầu Ngày 2
        ClickHitbox(engine, HitboxIds.RetryDayButton);

        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(2, engine.Session.Day);
        Assert.Equal(140_000, engine.Session.Money);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.Equal(1, engine.Session.DrinkSpeedUpgradeLevel);
        Assert.Contains(MenuCatalog.DrinkMatchaCheeseId, engine.Session.UnlockedMenuItemIds);
        Assert.Equal(0, engine.Session.DayRevenue);
        Assert.Equal(0, engine.Session.CustomersServed);
        Assert.Equal(0, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.All(engine.Session.CustomerSlots, slot => Assert.Null(slot));
        Assert.InRange(engine.Session.TimeRemaining, 179.95, 180.0);
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);

        // Thua lại một lần nữa để kiểm tra nút Chơi lại từ đầu
        AdvanceSeconds(engine, 1.5);
        var c2 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        AdvanceUntilSeated(engine, c2);
        engine.Session.Reputation = 1;
        c2.Patience = 0.1;
        AdvanceSeconds(engine, 0.1);
        Assert.Equal(GameState.GameOver, engine.State);

        // 2. Chọn Chơi lại từ đầu -> xóa bản lưu qua IStorageAdapter và bắt đầu Ngày 1 với 0đ, 5 Tim
        ClickHitbox(engine, HitboxIds.RestartRunButton);

        Assert.Null(storage.Load(GameConstants.SaveStorageKey));
        Assert.False(engine.HasValidSave);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(1, engine.Session.Day);
        Assert.Equal(0, engine.Session.Money);
        Assert.Equal(5, engine.Session.Reputation);
        Assert.Equal(0, engine.Session.DrinkSpeedUpgradeLevel);
        Assert.Equal(0, engine.Session.SnackSpeedUpgradeLevel);
        Assert.Equal(0, engine.Session.PatienceUpgradeLevel);
        Assert.Equal(8, engine.Session.UnlockedMenuItemIds.Count);
        Assert.InRange(engine.Session.TimeRemaining, 179.95, 180.0);
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);

        // Khởi tạo engine mới cùng storage -> không còn nút Tiếp tục
        var freshMenuEngine = new GameEngine(new FakeRandomSource(), storage);
        Assert.False(freshMenuEngine.HasValidSave);
        Assert.DoesNotContain(freshMenuEngine.Render().Hitboxes, h => h.Id == HitboxIds.ContinueButton);
    }

    [Fact]
    public void RenderBatch_AllStatesIncludingMenuWithSaveAndGameOver_ContainValidLogicalHitboxes()
    {
        var storage = new InMemoryStorageAdapter();
        var engine = new GameEngine(new FakeRandomSource(), storage);

        void AssertBatchValid(RenderBatch batch)
        {
            Assert.NotEmpty(batch.Commands);
            Assert.NotEmpty(batch.Hitboxes);
            foreach (var h in batch.Hitboxes)
            {
                Assert.True(h.Width > 0 && h.Height > 0);
                Assert.True(h.X >= 0 && h.X + h.Width <= GameConstants.LogicalWidth);
                Assert.True(h.Y >= 0 && h.Y + h.Height <= GameConstants.LogicalHeight);
            }
        }

        // Menu không save -> mở Video hướng dẫn rồi đóng -> NewGame lần đầu (có GuidedTutorial) -> Bỏ qua -> Playing
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.MenuTutorialButton);
        Assert.Equal(GameState.Tutorial, engine.State);
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.CloseTutorialButton);

        ClickHitbox(engine, HitboxIds.NewGameButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.True(engine.Session.GuidedTutorial.IsActive);
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.SkipGuidedTutorialButton);
        AssertBatchValid(engine.Render());

        // Mở Máy Nhạc Lo-fi và kiểm tra toàn bộ hitbox hợp lệ
        ClickHitbox(engine, HitboxIds.HudMusicButton);
        Assert.Equal(GameState.MusicPlayer, engine.State);
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.CloseMusicPlayerButton);

        ClickHitbox(engine, HitboxIds.PauseButton);
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.BackToMenuButton);

        // Menu có save (Tiếp tục + Chơi mới + Hướng dẫn)
        Assert.True(engine.HasValidSave);
        AssertBatchValid(engine.Render());

        ClickHitbox(engine, HitboxIds.ContinueButton);
        ClickHitbox(engine, HitboxIds.RecipeBookButton);
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.CloseRecipeBookButton);

        // Mở Tủ tiền thối (CashRegister) và kiểm tra toàn bộ hitbox hợp lệ trong 1280x720
        AdvanceSeconds(engine, 1.5);
        var payingCustomer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        payingCustomer.Phase = CustomerPhase.WaitingToPay;
        payingCustomer.PaidAmount = 50_000;
        ClickHitbox(engine, HitboxIds.CustomerSlot(payingCustomer.SlotIndex));
        Assert.Equal(GameState.CashRegister, engine.State);
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.CashBill(20_000));
        ClickHitbox(engine, HitboxIds.CashBill(10_000));
        ClickHitbox(engine, HitboxIds.ConfirmChangeButton);
        Assert.Equal(GameState.Playing, engine.State);

        engine.Session.TimeRemaining = 0.05;
        engine.Update(0.05, InputState.Empty);
        AssertBatchValid(engine.Render());
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);
        AssertBatchValid(engine.Render());

        ClickHitbox(engine, HitboxIds.NextDayButton);
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        AdvanceUntilSeated(engine, customer);
        engine.Session.Reputation = 1;
        customer.Patience = 0.1;
        AdvanceSeconds(engine, 0.1);

        Assert.Equal(GameState.GameOver, engine.State);
        AssertBatchValid(engine.Render());
    }

    [Fact]
    public void MidDayAutoSave_PreservesExactProgressAcrossReloadAndShop_WithoutBreakingStartOfDayRetry()
    {
        var storage = new InMemoryStorageAdapter();
        var engine = new GameEngine(new FakeRandomSource(), storage);

        StartNewGameIntoPlaying(engine);

        // Mô phỏng chơi giữa Ngày 1 giống phiên iPhone thực tế: ~20:19, 365.000đ, Cấp 6, 4/5 Tim, 2 đơn online
        engine.Session.TimeRemaining = 10.0;
        engine.Session.Money = 365_000;
        engine.Session.DayRevenue = 365_000;
        engine.Session.CustomersServed = 16;
        engine.Session.TotalCustomersServed = 16;
        engine.Session.OnlineOrdersCompleted = 2;
        engine.Session.TotalOnlineOrdersCompleted = 2;
        engine.Session.Reputation = 4;

        // Cho chạy 1 frame -> bộ tự động lưu giữa ngày phát hiện thay đổi & ghi ngay lập tức
        engine.Update(0.05, InputState.Empty);
        Assert.NotNull(storage.Load(GameConstants.MidDaySaveStorageKey));

        // Giả lập người chơi thoát Safari / tải lại trang hoàn toàn -> tạo GameEngine mới
        var reloaded = new GameEngine(new FakeRandomSource(), storage);
        Assert.True(reloaded.HasValidSave);
        Assert.NotNull(reloaded.SaveSummaryText);
        Assert.Contains("365.000đ", reloaded.SaveSummaryText!);
        Assert.Contains("4/5 ♥", reloaded.SaveSummaryText!);

        var menuBatch = reloaded.Render();
        Assert.Contains(menuBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == reloaded.SaveSummaryText);

        ClickHitbox(reloaded, HitboxIds.ContinueButton);

        Assert.Equal(GameState.Playing, reloaded.State);
        Assert.Equal(1, reloaded.Session.Day);
        Assert.Equal(365_000, reloaded.Session.Money);
        Assert.Equal(365_000, reloaded.Session.DayRevenue);
        Assert.Equal(4, reloaded.Session.Reputation);
        Assert.Equal(6, reloaded.Session.ShopLevel);
        Assert.Equal(16, reloaded.Session.CustomersServed);
        Assert.Equal(2, reloaded.Session.OnlineOrdersCompleted);
        Assert.InRange(reloaded.Session.TimeRemaining, 9.5, 10.1);

        // Đóng quán sang Shop, mua 1 nâng cấp rồi thoát ra vào lại -> khôi phục thẳng vào Shop với tiền & nâng cấp đã mua
        reloaded.Session.TimeRemaining = 0.02;
        reloaded.Update(0.05, InputState.Empty);
        ClickHitbox(reloaded, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, reloaded.State);

        ClickHitbox(reloaded, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId)); // -60.000đ => 305.000đ
        Assert.Equal(305_000, reloaded.Session.Money);
        Assert.Equal(1, reloaded.Session.DrinkSpeedUpgradeLevel);

        var reloadedInShop = new GameEngine(new FakeRandomSource(), storage);
        Assert.True(reloadedInShop.HasValidSave);
        Assert.Contains("Tổng kết Ngày 1", reloadedInShop.SaveSummaryText!);
        ClickHitbox(reloadedInShop, HitboxIds.ContinueButton);

        Assert.Equal(GameState.Shop, reloadedInShop.State);
        Assert.Equal(305_000, reloadedInShop.Session.Money);
        Assert.Equal(1, reloadedInShop.Session.DrinkSpeedUpgradeLevel);

        // Sang Ngày 2 -> xóa bản lưu giữa ngày cũ & ghi checkpoint đầu Ngày 2
        ClickHitbox(reloadedInShop, HitboxIds.NextDayButton);
        Assert.Equal(GameState.Playing, reloadedInShop.State);
        Assert.Equal(2, reloadedInShop.Session.Day);
        Assert.Null(storage.Load(GameConstants.MidDaySaveStorageKey));

        // Kiểm tra hàm SaveNow() chủ động (visibilitychange/pagehide) cũng lưu đúng giữa Ngày 2
        AdvanceSeconds(reloadedInShop, 1.0);
        reloadedInShop.Session.Money = 345_000;
        reloadedInShop.SaveMidDayProgress();

        var afterPageHide = new GameEngine(new FakeRandomSource(), storage);
        ClickHitbox(afterPageHide, HitboxIds.ContinueButton);
        Assert.Equal(2, afterPageHide.Session.Day);
        Assert.Equal(345_000, afterPageHide.Session.Money);
        Assert.InRange(afterPageHide.Session.TimeRemaining, 178.5, 179.5);
    }

    [Fact]
    public void MobileEnlargedTouchButtons_MeetMinimumTouchTargetSizes_AndDoNotOverlap()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new FakeRandomSource(), storage);
        ClickHitbox(engine, HitboxIds.NewGameButton);

        // Mở khóa toàn bộ món + có khách đứng quầy + có đơn Online đang chờ nhận
        engine.Session.UnlockedMenuItemIds.Add(MenuCatalog.DrinkMatchaCheeseId);
        engine.Session.UnlockedMenuItemIds.Add(MenuCatalog.SnackCheeseFriesId);
        AdvanceSeconds(engine, 1.6);
        engine.Session.OnlineOrderSlots[0] = new OnlineOrderState
        {
            SlotIndex = 0,
            OrderSequence = 1,
            Brand = DeliveryBrand.GrabFood,
            Phase = OnlineOrderPhase.PendingAccept,
            AcceptTimeRemaining = 18.0,
            MaxAcceptTime = 20.0,
            Patience = 35.0,
            MaxPatience = 35.0,
            Order = new CustomerOrder([new OrderItemState(MenuCatalog.DrinkPearlMilkTeaId, DrinkSize.Medium)])
        };

        var batch = engine.Render();

        Hitbox Find(string id) => Assert.Single(batch.Hitboxes, h => h.Id == id);

        var confirmBtn = Find(HitboxIds.ConfirmOrderButton);
        Assert.True(confirmBtn.Width >= 140 && confirmBtn.Height >= 50);

        var acceptOnlineBtn = Find(HitboxIds.AcceptOnlineOrder(0));
        Assert.True(acceptOnlineBtn.Width >= 146 && acceptOnlineBtn.Height >= 34);

        var clearBtn = Find(HitboxIds.ClearDrinkButton);
        var brewBtn = Find(HitboxIds.BrewDrinkButton);
        Assert.True(clearBtn.Width >= 114 && clearBtn.Height >= 48);
        Assert.True(brewBtn.Width >= 136 && brewBtn.Height >= 48);
        Assert.True(clearBtn.X + clearBtn.Width < brewBtn.X);

        var hudBtns = batch.Hitboxes.Where(h =>
            h.Id is HitboxIds.HudMusicButton or HitboxIds.HudFeedbackButton or HitboxIds.HudTutorialButton
                or HitboxIds.RecipeBookButton or HitboxIds.MuteButton or HitboxIds.PauseButton).ToList();
        Assert.Equal(6, hudBtns.Count);
        Assert.All(hudBtns, b => Assert.True(b.Height >= 48));

        var ingredientBtns = batch.Hitboxes.Where(h => h.Id.StartsWith(HitboxIds.IngredientPrefix, StringComparison.Ordinal)).ToList();
        Assert.Equal(4, ingredientBtns.Count);
        Assert.All(ingredientBtns, b => Assert.True(b.Width >= 200 && b.Height >= 48));

        var sizeBtns = batch.Hitboxes.Where(h => h.Id.StartsWith(HitboxIds.DrinkSizePrefix, StringComparison.Ordinal)).ToList();
        Assert.Equal(3, sizeBtns.Count);
        Assert.All(sizeBtns, b => Assert.True(b.Width >= 120 && b.Height >= 40));

        var snackBtns = batch.Hitboxes.Where(h => h.Id.StartsWith(HitboxIds.SnackButtonPrefix, StringComparison.Ordinal)).ToList();
        Assert.Equal(5, snackBtns.Count);
        Assert.All(snackBtns, b => Assert.True(b.Height >= 64));

        // Đảm bảo mọi nút trong toàn bộ màn hình nằm gọn trong 1280x720
        Assert.All(batch.Hitboxes, h =>
        {
            Assert.True(h.X >= 0 && h.X + h.Width <= GameConstants.LogicalWidth);
            Assert.True(h.Y >= 0 && h.Y + h.Height <= GameConstants.LogicalHeight);
        });
    }
}

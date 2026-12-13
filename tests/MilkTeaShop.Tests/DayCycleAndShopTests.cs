using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.Tests;

public class DayCycleAndShopTests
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
        engine.Render();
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

    private static void ClickHitbox(GameEngine engine, string hitboxId)
    {
        var batch = engine.Render();
        var box = Assert.Single(batch.Hitboxes, h => h.Id == hitboxId);
        var x = box.X + box.Width / 2;
        var y = box.Y + box.Height / 2;
        engine.Update(0.016, new InputState(x, y, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(x, y, IsPointerDown: false, JustPressed: false, JustReleased: true));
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

    private static void CloseShopAtEndOfDay(GameEngine engine)
    {
        engine.Session.TimeRemaining = 0.1;
        AdvanceSeconds(engine, 0.1);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.True(engine.Session.IsClosingTime);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);
    }

    [Fact]
    public void EndOfDayTimer_TransitionsToShop_WithoutPenalizingWaitingCustomers_AndRendersSummary()
    {
        var engine = CreateStartedEngine(new SequenceRandomSource([0.5], [0]));

        // Giả lập ca làm đã phục vụ 2 khách, thu 48.000đ, và mất 1 khách trước khi hết giờ
        engine.Session.Money = 48_000;
        engine.Session.DayRevenue = 48_000;
        engine.Session.CustomersServed = 2;
        engine.Session.CustomersLost = 1;
        engine.Session.Reputation = 4;

        // Để khách đứng chờ dở trong quầy khi sắp hết giờ (21:00)
        AdvanceSeconds(engine, 1.5);
        Assert.Contains(engine.Session.CustomerSlots, c => c != null);
        engine.Session.TimeRemaining = 0.5;

        AdvanceSeconds(engine, 0.5);

        // Chạm 21:00 -> hiện nút Đóng quán, chưa nhảy Shop tự động, không phạt khách chờ
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(0.0, engine.Session.TimeRemaining, precision: 2);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.Equal(1, engine.Session.CustomersLost);

        // Bấm Đóng quán -> sang màn Shop tổng kết
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);

        var shopBatch = engine.Render();
        Assert.Contains(SoundEvent.DayComplete, shopBatch.SoundEvents);
        Assert.Contains(shopBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("48.000đ"));
        Assert.Contains(shopBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "2");
        Assert.Contains(shopBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "1");
        Assert.Contains(shopBatch.Hitboxes, h => h.Id == HitboxIds.NextDayButton);
    }

    private static GameEngine CreateEngineInShop(int money, int day = 1, int reputation = 5)
    {
        var engine = CreateStartedEngine();
        engine.Session.Day = day;
        engine.Session.Money = money;
        engine.Session.Reputation = reputation;
        CloseShopAtEndOfDay(engine);
        engine.Render();
        return engine;
    }

    [Fact]
    public void Shop_DisplaysAllFiveUpgrades_WithPricesLevelsAndInsufficientMoneyState()
    {
        var engine = CreateEngineInShop(money: 65_000);
        var batch = engine.Render();

        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Máy Lắc Trà Cao Cấp");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Bếp Chiên & Trộn Siêu Tốc");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Quạt Mát & Nhạc Lo-fi");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Mở khóa: Matcha Kem Cheese");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Mở khóa: Khoai Tây Lắc Phô Mai");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Mở Rộng Quán");

        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.UpgradeButton(UpgradeCatalog.SnackSpeedId));
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.UpgradeButton(UpgradeCatalog.UnlockMatchaId));
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.UpgradeButton(UpgradeCatalog.UnlockCheeseFriesId));
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.UpgradeButton(UpgradeCatalog.ShopExpansionId));

        // Với 65.000đ: mua được 60.000đ, nhưng không đủ mua 70.000đ hoặc 100.000đ; Mở Rộng Quán đang khóa ở Cấp 1 (Cần Cấp 2)
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cấp 0/3");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cấp 0/1");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Mua • 60.000đ");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Chưa đủ") && c.Text.Contains("70.000đ"));
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Chưa đủ") && c.Text.Contains("100.000đ"));
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Cần Cấp 2"));

        // Thử bấm mua Quạt Mát (70.000đ) khi chỉ có 65.000đ -> bị chặn
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        Assert.Equal(65_000, engine.Session.Money);
        Assert.Equal(0, engine.Session.PatienceUpgradeLevel);
    }

    [Fact]
    public void Shop_PurchasingUpgrades_DeductsExactPrices_CapsAtMaxLevel_AndEmitsDayComplete()
    {
        // Đủ tiền nâng tối đa Máy Lắc Trà (60k+110k+180k = 350k) + Bếp (60k) + Quạt (70k) + 2 mở khóa (200k) = 680k
        var engine = CreateEngineInShop(money: 700_000);

        // Mua Máy Lắc Trà 3 lần: 60k -> 110k -> 180k
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        Assert.Equal(640_000, engine.Session.Money);
        Assert.Equal(1, engine.Session.DrinkSpeedUpgradeLevel);
        Assert.Contains(SoundEvent.DayComplete, engine.Render().SoundEvents);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        Assert.Equal(530_000, engine.Session.Money);
        Assert.Equal(2, engine.Session.DrinkSpeedUpgradeLevel);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        Assert.Equal(350_000, engine.Session.Money);
        Assert.Equal(3, engine.Session.DrinkSpeedUpgradeLevel);

        var maxDrinkBatch = engine.Render();
        Assert.Contains(maxDrinkBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cấp 3/3");
        Assert.Contains(maxDrinkBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Đã tối đa");

        // Bấm lần 4 khi đã tối đa -> không trừ thêm tiền
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        Assert.Equal(350_000, engine.Session.Money);
        Assert.Equal(3, engine.Session.DrinkSpeedUpgradeLevel);

        // Mua Bếp Chiên & Trộn Siêu Tốc Lv1 (60k) và Quạt Mát & Nhạc Lo-fi Lv1 (70k)
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.SnackSpeedId));
        Assert.Equal(290_000, engine.Session.Money);
        Assert.Equal(1, engine.Session.SnackSpeedUpgradeLevel);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        Assert.Equal(220_000, engine.Session.Money);
        Assert.Equal(1, engine.Session.PatienceUpgradeLevel);

        // Mở khóa Matcha Kem Cheese (100k) và Khoai Tây Lắc Phô Mai (100k)
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockMatchaId));
        Assert.Equal(120_000, engine.Session.Money);
        Assert.Contains(MenuCatalog.DrinkMatchaCheeseId, engine.Session.UnlockedMenuItemIds);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockCheeseFriesId));
        Assert.Equal(20_000, engine.Session.Money);
        Assert.Contains(MenuCatalog.SnackCheeseFriesId, engine.Session.UnlockedMenuItemIds);

        var unlockedBatch = engine.Render();
        Assert.Equal(2, unlockedBatch.Commands.Count(c => c.Kind == RenderCommandKind.Text && c.Text == "Đã mở khóa"));

        // Thử bấm mua lại món đã mở khóa (kể cả khi đủ tiền) -> bị chặn
        engine.Session.Money = 500_000;
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockMatchaId));
        Assert.Equal(500_000, engine.Session.Money);
    }

    [Fact]
    public void UnlockingMatchaAndCheeseFries_ExposesIngredientsAndFryerButton_AndAllowsServingOrders()
    {
        // Trước khi mở khóa: Matcha, Kem Cheese và Khoai tây lắc phô mai không xuất hiện trong Playing
        var lockedEngine = CreateStartedEngine();
        var lockedBatch = lockedEngine.Render();
        Assert.DoesNotContain(lockedBatch.Hitboxes, h => h.Id == HitboxIds.Ingredient(MenuCatalog.IngMatchaId));
        Assert.DoesNotContain(lockedBatch.Hitboxes, h => h.Id == HitboxIds.Ingredient(MenuCatalog.IngCreamCheeseId));
        Assert.DoesNotContain(lockedBatch.Hitboxes, h => h.Id == HitboxIds.SnackButton(MenuCatalog.SnackCheeseFriesId));

        // Cho phép random chọn được món thứ 5 (Matcha Kem Cheese ở index 2, size 0 = S) và món thứ 6 (Khoai tây lắc phô mai ở index 5)
        var engine = CreateStartedEngine(new SequenceRandomSource([0.1, 0.5], [0, 2, 0, 5, 0]));
        engine.Session.Money = 200_000;
        CloseShopAtEndOfDay(engine);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockMatchaId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockCheeseFriesId));
        ClickHitbox(engine, HitboxIds.NextDayButton);

        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(2, engine.Session.Day);

        // Kiểm tra hitbox Matcha (tab Cốt trà) và Kem Cheese (tab Pha nền) không chồng lấn Clear/Brew và Khoai tây lắc phô mai xuất hiện trên Bếp Chiên
        var day2Batch = engine.Render();
        var matchaBox = Assert.Single(day2Batch.Hitboxes, h => h.Id == HitboxIds.Ingredient(MenuCatalog.IngMatchaId));
        var clearBox = Assert.Single(day2Batch.Hitboxes, h => h.Id == HitboxIds.ClearDrinkButton);
        var brewBox = Assert.Single(day2Batch.Hitboxes, h => h.Id == HitboxIds.BrewDrinkButton);
        Assert.True(matchaBox.Y + matchaBox.Height < clearBox.Y);
        Assert.Contains(day2Batch.Hitboxes, h => h.Id == HitboxIds.SnackButton(MenuCatalog.SnackCheeseFriesId));

        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngMatchaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        var toppingTabBatch = engine.Render();
        var creamCheeseBox = Assert.Single(toppingTabBatch.Hitboxes, h => h.Id == HitboxIds.Ingredient(MenuCatalog.IngCreamCheeseId));
        Assert.True(creamCheeseBox.Y + creamCheeseBox.Height < brewBox.Y);
        ClickHitbox(engine, HitboxIds.ClearDrinkButton);

        // Khách đầu xuất hiện sau 1.5s gọi Matcha Kem Cheese (32k) + Khoai tây lắc phô mai (30k)
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(2, customer.Order.Items.Count);
        Assert.Equal(MenuCatalog.DrinkMatchaCheeseId, customer.Order.Items[0].MenuItemId);
        Assert.Equal(MenuCatalog.SnackCheeseFriesId, customer.Order.Items[1].MenuItemId);

        // Chế biến Khoai tây lắc phô mai (3.2s) trên Bếp Chiên
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackCheeseFriesId));
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.Equal(3.2, engine.Session.SnackStation.Fryer.CookDuration, precision: 2);
        AdvanceSeconds(engine, 3.2);
        Assert.Equal(MenuCatalog.SnackCheeseFriesId, engine.Session.SnackStation.WarmingTraySlots[0]);

        var trayBatch = engine.Render();
        Assert.Contains(trayBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Khoai lắc");

        // Pha Matcha Kem Cheese: Matcha + Sữa Tươi + Kem Cheese
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngMatchaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngCreamCheeseId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.True(engine.Session.DrinkStation.IsBrewing);
        Assert.Equal(MenuCatalog.DrinkMatchaCheeseId, engine.Session.DrinkStation.BrewingMenuItemId);
        AdvanceSeconds(engine, 2.3);
        Assert.Equal(MenuCatalog.DrinkMatchaCheeseId, engine.Session.DrinkStation.DrinkCounterSlots[0]);

        // Giao cả 2 món cho khách (32k + 30k = 62k, Tip 25% = 15.5k -> 16k => 78.000đ) rồi thu tiền/thối tiền
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        SettleCustomerPayment(engine, customer);

        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(78_000, engine.Session.Money);
        Assert.Equal(78_000, engine.Session.DayRevenue);
        Assert.Equal(1, engine.Session.CustomersServed);
    }

    [Fact]
    public void NextDayButton_IncrementsDay_HealsReputationUpTo5_ResetsShiftState_AndStartsPlaying()
    {
        var engine = CreateStartedEngine();

        // Thiết lập trạng thái cuối ca ngày 1 còn dở khách, món trên quầy/khay, và Reputation = 3
        AdvanceSeconds(engine, 1.5);
        engine.Session.Reputation = 3;
        engine.Session.Money = 120_000;
        engine.Session.DayRevenue = 120_000;
        engine.Session.CustomersServed = 4;
        engine.Session.CustomersLost = 2;
        engine.Session.DrinkStation.DrinkCounterSlots[0] = MenuCatalog.DrinkPearlMilkTeaId;
        engine.Session.SnackStation.WarmingTraySlots[0] = MenuCatalog.SnackFriedFishBallsId;
        CloseShopAtEndOfDay(engine);

        // Chuyển sang Ngày 2 -> hồi 3 -> 4 Tim, reset quầy/khay/khách/thống kê ca cũ, mở quán lúc 08:00 (180s)
        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(2, engine.Session.Day);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.InRange(engine.Session.TimeRemaining, 179.95, 180.0);
        Assert.Equal(120_000, engine.Session.Money);
        Assert.Equal(0, engine.Session.DayRevenue);
        Assert.Equal(0, engine.Session.CustomersServed);
        Assert.Equal(0, engine.Session.CustomersLost);
        Assert.All(engine.Session.CustomerSlots, c => Assert.Null(c));
        Assert.Equal(0, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.Equal(0, engine.Session.SnackStation.WarmingTrayCount);
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);

        // Hết ngày 2 sang ngày 3: 4 -> 5; hết ngày 3 sang ngày 4: kẹp tối đa 5
        CloseShopAtEndOfDay(engine);
        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(3, engine.Session.Day);
        Assert.Equal(5, engine.Session.Reputation);

        CloseShopAtEndOfDay(engine);
        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(4, engine.Session.Day);
        Assert.Equal(5, engine.Session.Reputation);
    }

    [Fact]
    public void PurchasedUpgradesAndHighDay_ApplyExactFormulasInNextDayServingPhase()
    {
        var engine = CreateEngineInShop(money: 1_000_000, day: 9, reputation: 5);

        // Mua Máy Lắc Trà x3 (350k), Bếp Chiên & Trộn x2 (170k), Quạt Mát x3 (400k), Mở Khoai tây (100k) => tổng 1.020k -> cho 1.050k
        engine.Session.Money = 1_050_000;
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.SnackSpeedId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.SnackSpeedId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockCheeseFriesId));

        Assert.Equal(30_000, engine.Session.Money);
        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Equal(10, engine.Session.Day);

        // Kiểm tra tốc độ pha Lv3 (1.21s) & tốc độ chiên Khoai tây Lv2 (2.24s)
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.Equal(1.21, engine.Session.DrinkStation.BrewDuration, precision: 2);

        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackCheeseFriesId));
        Assert.Equal(2.24, engine.Session.SnackStation.Fryer.CookDuration, precision: 2);

        AdvanceSeconds(engine, 1.3);
        Assert.False(engine.Session.DrinkStation.IsBrewing);
        Assert.Equal(1, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.True(engine.Session.SnackStation.Fryer.IsCooking);

        AdvanceSeconds(engine, 1.0);
        Assert.False(engine.Session.SnackStation.Fryer.IsCooking);
        Assert.Equal(1, engine.Session.SnackStation.WarmingTrayCount);

        // Kiểm tra spawn interval 4.5s, patience 32.0s và tỷ lệ 2 món 0.65 ở Ngày 10 bằng SequenceRandomSource(0.64)
        var highDayEngine = CreateStartedEngine(new SequenceRandomSource([0.64], [0]));
        highDayEngine.Session.Day = 9;
        highDayEngine.Session.Money = 400_000;
        CloseShopAtEndOfDay(highDayEngine);
        ClickHitbox(highDayEngine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        ClickHitbox(highDayEngine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        ClickHitbox(highDayEngine, HitboxIds.UpgradeButton(UpgradeCatalog.PatienceId));
        ClickHitbox(highDayEngine, HitboxIds.NextDayButton);

        AdvanceSeconds(highDayEngine, 1.5);
        var c1 = Assert.Single(highDayEngine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(2, c1.Order.Items.Count);
        Assert.Equal(32.0, c1.MaxPatience, precision: 2);
        ClickHitbox(highDayEngine, HitboxIds.ConfirmOrderButton);

        AdvanceSeconds(highDayEngine, 4.35);
        Assert.Equal(1, highDayEngine.Session.CustomerSlots.Count(c => c != null));
        AdvanceSeconds(highDayEngine, 0.2);
        Assert.Equal(2, highDayEngine.Session.CustomerSlots.Count(c => c != null));
    }
}

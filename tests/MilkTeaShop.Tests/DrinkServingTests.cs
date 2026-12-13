using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.Tests;

public class DrinkServingTests
{
    private sealed class FakeRandomSource : IRandomSource
    {
        private readonly double _doubleValue;
        private readonly int _intValue;

        public FakeRandomSource(double doubleValue = 0.5, int intValue = 0)
        {
            _doubleValue = doubleValue;
            _intValue = intValue;
        }

        public double NextDouble() => _doubleValue;
        public int NextInt(int minInclusive, int maxExclusive) =>
            Math.Clamp(_intValue, minInclusive, Math.Max(minInclusive, maxExclusive - 1));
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
        var engine = new GameEngine(random ?? new FakeRandomSource(), storage);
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
    public void Customers_SpawnFirstAt1500ms_ThenEvery9SecondsOnDay1_UpToMax4Slots()
    {
        var engine = CreateStartedEngine(new FakeRandomSource(doubleValue: 0.5, intValue: 0));

        // Trước 1.5s chưa có khách nào
        AdvanceSeconds(engine, 1.4);
        Assert.Equal(0, engine.Session.CustomerSlots.Count(c => c != null));

        // Đạt 1.5s: khách đầu tiên xuất hiện tại quầy thu ngân
        AdvanceSeconds(engine, 0.1);
        Assert.Equal(1, engine.Session.CustomerSlots.Count(c => c != null));

        var firstCustomer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Single(firstCustomer.Order.Items);
        Assert.Equal(55.0, firstCustomer.MaxPatience, precision: 2);
        Assert.True(firstCustomer.EnterProgress < 1.0);

        // Sau 0.5s tiếp theo: hoàn tất hoạt ảnh bước vào quầy và hiển thị trên Canvas
        AdvanceSeconds(engine, 0.5);
        Assert.Equal(1.0, firstCustomer.EnterProgress, precision: 2);
        var batch = engine.Render();
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.CustomerSlot(firstCustomer.SlotIndex));
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.ConfirmOrderButton);

        // Bấm Xác nhận đơn để khách 1 về bàn, mở trống Quầy Thu Ngân đón khách 2 ở mốc 9.0s
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);

        // Khách thứ 2 xuất hiện ở mốc 9.0s sau khách 1 (còn ~8.47s nữa)
        AdvanceSeconds(engine, 8.35);
        Assert.Equal(1, engine.Session.CustomerSlots.Count(c => c != null));
        AdvanceSeconds(engine, 0.2);
        Assert.Equal(2, engine.Session.CustomerSlots.Count(c => c != null));
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);

        // Khách 3 & 4 lần lượt xuất hiện mỗi 9s, tối đa 4 bàn (không vượt quá 4)
        AdvanceSeconds(engine, 9.0);
        Assert.Equal(3, engine.Session.CustomerSlots.Count(c => c != null));
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);

        AdvanceSeconds(engine, 9.0);
        Assert.Equal(4, engine.Session.CustomerSlots.Count(c => c != null));
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);

        AdvanceSeconds(engine, 10.0);
        Assert.Equal(4, engine.Session.CustomerSlots.Count(c => c != null));
    }

    [Fact]
    public void Customers_OrderTwoItemsWhenRandomBelowThreshold_AndPatienceChangesColorAndExpiresWithPenalty()
    {
        // Random = 0.1 < 0.20 (Day 1 tỷ lệ đơn 2 món)
        var engine = CreateStartedEngine(new FakeRandomSource(doubleValue: 0.1, intValue: 0));
        AdvanceSeconds(engine, 1.5);

        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(2, customer.Order.Items.Count);
        Assert.Equal(PatienceLevel.Green, customer.PatienceLevel);

        // Khách dừng ở Quầy Thu Ngân cho đến khi nhân viên bấm Xác nhận đơn -> đi ra bàn ngồi (0.60s)
        AdvanceSeconds(engine, 0.5, step: 0.05);
        Assert.Equal(CustomerPhase.OrderingAtCounter, customer.Phase);
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        AdvanceSeconds(engine, 0.568, step: 0.008);
        Assert.Equal(CustomerPhase.SeatedWaiting, customer.Phase);

        var greenBatch = engine.Render();
        Assert.Contains(greenBatch.Commands, c => c.Kind == RenderCommandKind.RoundRect && c.Fill == "#4CAF50");

        // Sau 22.0s -> còn 33.0/55.0 = 60% -> vẫn Xanh (>= 60%)
        AdvanceSeconds(engine, 22.0);
        Assert.Equal(PatienceLevel.Green, customer.PatienceLevel);

        // Thêm 0.1s -> còn 32.9/55.0 = 59.82% -> Vàng (30%..59.9%)
        AdvanceSeconds(engine, 0.1);
        Assert.Equal(PatienceLevel.Yellow, customer.PatienceLevel);
        var yellowBatch = engine.Render();
        Assert.Contains(yellowBatch.Commands, c => c.Kind == RenderCommandKind.RoundRect && c.Fill == "#F4B942");

        // Thêm 16.5s -> còn 16.4/55.0 = 29.82% -> Đỏ (< 30%)
        AdvanceSeconds(engine, 16.5);
        Assert.Equal(PatienceLevel.Red, customer.PatienceLevel);
        var redBatch = engine.Render();
        Assert.Contains(redBatch.Commands, c => c.Kind == RenderCommandKind.RoundRect && c.Fill == "#E05A47");

        // Chờ hết 16.4s còn lại -> khách rời đi, trừ 1 Tim Reputation, phát CustomerAngry
        AdvanceSeconds(engine, 16.4);
        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.Equal(1, engine.Session.CustomersLost);
        var expiredBatch = engine.Render();
        Assert.Contains(SoundEvent.CustomerAngry, expiredBatch.SoundEvents);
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
    public void DrinkStation_EnforcesSequentialStepSelection_AllowsGoingBackToReplace_Clear_AndWarnsOnInvalidRecipe()
    {
        var engine = CreateStartedEngine();

        // Ban đầu đang ở Bước 1 (Cốt trà), bấm sang tab Pha nền hoặc Topping bị chặn và báo nhắc
        Assert.Equal(DrinkIngredientStep.Base, engine.Session.DrinkStation.ActiveStep);
        ClickHitbox(engine, HitboxIds.DrinkStep(1));
        Assert.Equal(DrinkIngredientStep.Base, engine.Session.DrinkStation.ActiveStep);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chọn Cốt trà trước!");

        // Chọn Cốt trà -> tự động chuyển sang trang Pha nền (Bước 2)
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        Assert.Equal(DrinkIngredientStep.Mix, engine.Session.DrinkStation.ActiveStep);

        // Chưa chọn Pha nền thì chưa thể chuyển sang Topping (Bước 3)
        ClickHitbox(engine, HitboxIds.DrinkStep(2));
        Assert.Equal(DrinkIngredientStep.Mix, engine.Session.DrinkStation.ActiveStep);

        // Chọn Pha nền -> tự động chuyển sang trang Topping (Bước 3)
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngLemongrassOrangeId));
        Assert.Equal(DrinkIngredientStep.Topping, engine.Session.DrinkStation.ActiveStep);
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));

        // Quay lại tab 1 để đổi Cốt trà: Trà Đen -> Trà Đào
        ClickHitbox(engine, HitboxIds.DrinkStep(0));
        Assert.Equal(DrinkIngredientStep.Base, engine.Session.DrinkStation.ActiveStep);
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPeachTeaId));

        Assert.Equal(MenuCatalog.IngPeachTeaId, engine.Session.DrinkStation.SelectedBaseId);
        Assert.Equal(MenuCatalog.IngLemongrassOrangeId, engine.Session.DrinkStation.SelectedMixId);
        Assert.Equal(MenuCatalog.IngPearlId, engine.Session.DrinkStation.SelectedToppingId);

        // Tổ hợp Trà Đào + Cam Sả + Trân Châu không khớp Recipe -> Pha/Lắc báo "Sai công thức!", giữ nguyên lựa chọn
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.False(engine.Session.DrinkStation.IsBrewing);
        Assert.Equal(MenuCatalog.IngPeachTeaId, engine.Session.DrinkStation.SelectedBaseId);
        Assert.Equal(MenuCatalog.IngLemongrassOrangeId, engine.Session.DrinkStation.SelectedMixId);
        Assert.Equal(MenuCatalog.IngPearlId, engine.Session.DrinkStation.SelectedToppingId);

        var warningBatch = engine.Render();
        Assert.Contains(SoundEvent.CustomerAngry, warningBatch.SoundEvents);
        Assert.Contains(warningBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Sai công thức!");

        // Bấm Xóa ly -> dọn sạch các nguyên liệu đã chọn, quay về Bước 1 (Cốt trà) và ẩn cảnh báo
        ClickHitbox(engine, HitboxIds.ClearDrinkButton);
        Assert.Equal(DrinkIngredientStep.Base, engine.Session.DrinkStation.ActiveStep);
        Assert.Null(engine.Session.DrinkStation.SelectedBaseId);
        Assert.Null(engine.Session.DrinkStation.SelectedMixId);
        Assert.Null(engine.Session.DrinkStation.SelectedToppingId);
        var clearedBatch = engine.Render();
        Assert.DoesNotContain(clearedBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Sai công thức!");
    }

    [Fact]
    public void DrinkStation_BrewsValidRecipesIn2200ms_PlacesOnDrinkCounterUpTo2_AndBlocksWhenBusyOrFull()
    {
        var engine = CreateStartedEngine();

        // Pha ly 1: Trà sữa trân châu
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);

        Assert.True(engine.Session.DrinkStation.IsBrewing);

        // Khi máy đang chạy, chọn thêm nguyên liệu và bấm Pha/Lắc -> bị chặn
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPeachTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngLemongrassOrangeId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPeachSliceId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.Equal(MenuCatalog.DrinkPearlMilkTeaId, engine.Session.DrinkStation.BrewingMenuItemId);

        // Trước 2.2s chưa hoàn thành (các lượt click trước đó đã tốn ~0.16s)
        AdvanceSeconds(engine, 1.9);
        Assert.True(engine.Session.DrinkStation.IsBrewing);
        Assert.Equal(0, engine.Session.DrinkStation.DrinkCounterCount);

        // Đạt >= 2.2s -> đặt ly lên Drink Counter slot 0 và phát ItemReady
        AdvanceSeconds(engine, 0.2);
        Assert.False(engine.Session.DrinkStation.IsBrewing);
        Assert.Equal(1, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.Equal(MenuCatalog.DrinkPearlMilkTeaId, engine.Session.DrinkStation.DrinkCounterSlots[0]);

        var readyBatch1 = engine.Render();
        Assert.Contains(SoundEvent.ItemReady, readyBatch1.SoundEvents);
        Assert.Contains(readyBatch1.Hitboxes, h => h.Id == HitboxIds.DrinkCounterSlot(0));

        // Pha ly 2: Trà đào cam sả (nguyên liệu đã chọn sẵn từ lúc trước)
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.True(engine.Session.DrinkStation.IsBrewing);
        AdvanceSeconds(engine, 2.2);

        Assert.Equal(2, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.Equal(MenuCatalog.DrinkPeachTeaId, engine.Session.DrinkStation.DrinkCounterSlots[1]);
        var readyBatch2 = engine.Render();
        Assert.Contains(readyBatch2.Hitboxes, h => h.Id == HitboxIds.DrinkCounterSlot(1));

        // Khi Drink Counter đầy 2/2 -> bấm Pha/Lắc bị chặn (không báo Sai công thức và không chạy)
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.False(engine.Session.DrinkStation.IsBrewing);
        Assert.Null(engine.Session.DrinkStation.WarningMessage);
    }

    private static void BrewDrink(GameEngine engine, string menuItemId)
    {
        var recipe = MenuCatalog.DrinkRecipes.Single(r => r.MenuItemId == menuItemId);
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.BaseIngredientId));
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.MixIngredientId));
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.ToppingIngredientId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
    }

    [Fact]
    public void TrashButton_DiscardsSelectedDrinkFromDrinkCounter()
    {
        var engine = CreateStartedEngine();
        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        Assert.Equal(1, engine.Session.DrinkStation.DrinkCounterCount);

        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.TrashButton);

        Assert.Equal(0, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.Null(engine.Session.DrinkStation.DrinkCounterSlots[0]);
        var batch = engine.Render();
        Assert.Contains(SoundEvent.Click, batch.SoundEvents);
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

            Assert.Equal(0, remaining);
            ClickHitbox(engine, HitboxIds.ConfirmChangeButton);
        }

        Assert.Equal(GameState.Playing, engine.State);
    }

    [Fact]
    public void ClickSelectAndClickCustomer_CompletesOneItemOrderWithTipAndFloatingText_AndWithoutTipWhenLowPatience()
    {
        // intValue = 0 -> khách đầu gọi Trà sữa trân châu (20.000đ)
        var engine = CreateStartedEngine(new FakeRandomSource(doubleValue: 0.5, intValue: 0));
        AdvanceSeconds(engine, 1.5);
        var customer1 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;

        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        Assert.True(customer1.PatienceRatio >= 0.60);

        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer1.SlotIndex));
        Assert.Equal(0, engine.Session.DrinkStation.DrinkCounterCount);
        SettleCustomerPayment(engine, customer1);

        // 20.000đ + 25% tip (5.000đ) = 25.000đ
        Assert.Equal(25_000, engine.Session.Money);
        Assert.Equal(25_000, engine.Session.DayRevenue);
        Assert.Equal(1, engine.Session.CustomersServed);
        Assert.Null(engine.Session.CustomerSlots[customer1.SlotIndex]);

        var serveBatch = engine.Render();
        Assert.Contains(SoundEvent.ServeSuccess, serveBatch.SoundEvents);
        Assert.Contains(serveBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "+25.000đ");

        // Khách 2 gọi Trà đào cam sả Size M (22.000đ + 4.000đ = 26.000đ) với intValue = 1
        var engine2 = CreateStartedEngine(new FakeRandomSource(doubleValue: 0.5, intValue: 1));
        AdvanceSeconds(engine2, 1.5);
        var customer2 = Assert.Single(engine2.Session.CustomerSlots, c => c != null)!;
        ClickHitbox(engine2, HitboxIds.ConfirmOrderButton);

        // Chờ khách đi ra bàn (0.60s) + 23.4s để PatienceRatio < 0.60 (còn <= 32/55 = 58.2%)
        AdvanceSeconds(engine2, 24.0);
        Assert.True(customer2.PatienceRatio < 0.60);

        ClickHitbox(engine2, HitboxIds.DrinkSize(DrinkSize.Medium));
        BrewDrink(engine2, MenuCatalog.DrinkPeachTeaId);
        ClickHitbox(engine2, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine2, HitboxIds.CustomerSlot(customer2.SlotIndex));
        SettleCustomerPayment(engine2, customer2);

        // Không có Tip -> chỉ +26.000đ (Size M)
        Assert.Equal(26_000, engine2.Session.Money);
        var batch2 = engine2.Render();
        Assert.Contains(batch2.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "+26.000đ");
    }

    [Fact]
    public void TwoItemOrder_FirstCorrectDrinkShowsTickAndKeepsCustomer_SecondCompletesOrderWithRoundedTip()
    {
        // Sequential fake random để khách 1 gọi 2 món khác nhau Size S: Trà sữa trân châu (20k) + Trà đào cam sả (22k)
        var engine = CreateStartedEngine(new SequenceRandomSource([0.1], [0, 0, 0, 1, 0]));
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(2, customer.Order.Items.Count);

        // Giao món thứ nhất: Trà sữa trân châu
        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        // Khách vẫn ở lại, món 1 đã completed, chưa cộng tiền
        Assert.NotNull(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.True(customer.Order.Items[0].IsCompleted);
        Assert.False(customer.Order.Items[1].IsCompleted);
        Assert.Equal(0, engine.Session.Money);

        // Giao món thứ hai: Trà đào cam sả -> khách chuyển sang gọi Tính tiền!
        BrewDrink(engine, MenuCatalog.DrinkPeachTeaId);
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        SettleCustomerPayment(engine, customer);

        // Tổng đơn 20k + 22k = 42k, Tip 25% = 10.5k -> làm tròn gần nhất 11k => 53.000đ
        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(53_000, engine.Session.Money);
        Assert.Equal(1, engine.Session.CustomersServed);
        var finalBatch = engine.Render();
        Assert.Contains(SoundEvent.ServeSuccess, finalBatch.SoundEvents);
        Assert.Contains(finalBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "+53.000đ");
    }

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
    public void DragAndDrop_RendersDraggedCupFollowingPointer_AndDeliversToCustomerOrTrash()
    {
        // Khách gọi Trà sữa trân châu (20.000đ)
        var engine = CreateStartedEngine(new FakeRandomSource(doubleValue: 0.5, intValue: 0));
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;

        // Pha 2 ly: Trà đào cam sả (slot 0) và Trà sữa trân châu (slot 1)
        BrewDrink(engine, MenuCatalog.DrinkPeachTeaId);
        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        Assert.Equal(2, engine.Session.DrinkStation.DrinkCounterCount);

        // Kéo slot 0 (Trà đào cam sả) thả vào Thùng rác
        DragHitboxTo(engine, HitboxIds.DrinkCounterSlot(0), HitboxIds.TrashButton, dragBatch =>
        {
            Assert.Contains(dragBatch.Commands, c => c.Kind == RenderCommandKind.Circle && c.Alpha is > 0 and < 1);
        });
        Assert.Equal(1, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.Null(engine.Session.DrinkStation.DrinkCounterSlots[0]);

        // Kéo slot 1 (Trà sữa trân châu) thả lên Customer -> khách gọi tính tiền -> thu tiền/thối tiền
        DragHitboxTo(engine, HitboxIds.DrinkCounterSlot(1), HitboxIds.CustomerSlot(customer.SlotIndex));
        Assert.Equal(0, engine.Session.DrinkStation.DrinkCounterCount);
        SettleCustomerPayment(engine, customer);

        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(25_000, engine.Session.Money);
        Assert.Contains(SoundEvent.ServeSuccess, engine.Render().SoundEvents);
    }

    [Fact]
    public void WrongDrinkDelivery_LosesDrink_RemovesCustomerImmediately_AndReducesReputation()
    {
        // Khách gọi Trà sữa trân châu
        var engine = CreateStartedEngine(new FakeRandomSource(doubleValue: 0.5, intValue: 0));
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;

        // Pha nhầm Trà đào cam sả và giao cho khách
        BrewDrink(engine, MenuCatalog.DrinkPeachTeaId);
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        Assert.Equal(0, engine.Session.DrinkStation.DrinkCounterCount);
        Assert.Null(engine.Session.CustomerSlots[customer.SlotIndex]);
        Assert.Equal(4, engine.Session.Reputation);
        Assert.Equal(1, engine.Session.CustomersLost);
        Assert.Equal(0, engine.Session.Money);

        var batch = engine.Render();
        Assert.Contains(SoundEvent.CustomerAngry, batch.SoundEvents);
    }

    [Fact]
    public void TwoItemOrder_FirstItemDelivered_RendersGreenCheckmarkOnOrderBubble()
    {
        var engine = CreateStartedEngine(new SequenceRandomSource([0.1], [0, 0, 0, 1, 0]));
        AdvanceSeconds(engine, 1.5);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;

        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));

        var batch = engine.Render();
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Circle && c.Fill == "#4CAF50" && c.Radius == 9);
    }

    [Fact]
    public void DrinkSelection_CanSwitchBetweenCounterSlots_AndDeselectWhenClickingEmptySpace()
    {
        var engine = CreateStartedEngine();
        BrewDrink(engine, MenuCatalog.DrinkPearlMilkTeaId);
        BrewDrink(engine, MenuCatalog.DrinkPeachTeaId);

        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        Assert.Equal(0, engine.Session.DrinkStation.SelectedCounterSlot);

        // Bấm sang ly ở slot 1 -> đổi lựa chọn sang 1
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(1));
        Assert.Equal(1, engine.Session.DrinkStation.SelectedCounterSlot);

        // Bấm ra vùng trống -> bỏ chọn
        engine.Update(0.016, new InputState(10, 100, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(10, 100, IsPointerDown: false, JustPressed: false, JustReleased: true));
        Assert.Null(engine.Session.DrinkStation.SelectedCounterSlot);
    }

    [Fact]
    public void DayAndUpgrades_ScaleSpawnIntervalTwoItemChancePatienceAndBrewSpeed()
    {
        // Day 3:
        // SpawnInterval = max(4.5, 9.0 - 2 * 0.6) = 7.8s
        // TwoItemChance = min(0.65, 0.20 + 2 * 0.08) = 0.36 -> random 0.30 < 0.36 => 2 items
        // MaxPatience with PatienceUpgradeLevel=1: 36.0 * (1 + 0.20 * 1) = 43.2s
        // BrewDuration with DrinkSpeedUpgradeLevel=1: 2.2 * (1 - 0.15 * 1) = 1.87s
        var engine = CreateStartedEngine(new FakeRandomSource(doubleValue: 0.30, intValue: 0));
        engine.Session.Day = 3;
        engine.Session.PatienceUpgradeLevel = 1;
        engine.Session.DrinkSpeedUpgradeLevel = 1;

        AdvanceSeconds(engine, 1.5);
        var customer1 = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        Assert.Equal(2, customer1.Order.Items.Count);
        Assert.Equal(43.2, customer1.MaxPatience, precision: 2);
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);

        // Khách thứ 2 xuất hiện sau 7.8s
        AdvanceSeconds(engine, 7.65);
        Assert.Equal(1, engine.Session.CustomerSlots.Count(c => c != null));
        AdvanceSeconds(engine, 0.2);
        Assert.Equal(2, engine.Session.CustomerSlots.Count(c => c != null));

        // Tốc độ pha với DrinkSpeedUpgradeLevel = 1 là 1.87s
        var recipe = MenuCatalog.DrinkRecipes.Single(r => r.MenuItemId == MenuCatalog.DrinkPearlMilkTeaId);
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.BaseIngredientId));
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.MixIngredientId));
        ClickHitbox(engine, HitboxIds.Ingredient(recipe.ToppingIngredientId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.Equal(1.87, engine.Session.DrinkStation.BrewDuration, precision: 2);

        AdvanceSeconds(engine, 1.9);
        Assert.False(engine.Session.DrinkStation.IsBrewing);
        Assert.Equal(1, engine.Session.DrinkStation.DrinkCounterCount);
    }

    [Fact]
    public void EarlyDays_ProvideLongerCustomerAndShipperPatience_ThenRampToStandardDifficulty()
    {
        // Khách tại quán: Ngày 1 (55s) > Ngày 2 (45s) > Ngày 3 (36s) > Ngày 4 (26.4s)
        Assert.Equal(55.0, MilkTeaShop.App.Systems.CustomerSystem.GetBasePatienceSeconds(1, 0), precision: 2);
        Assert.Equal(45.0, MilkTeaShop.App.Systems.CustomerSystem.GetBasePatienceSeconds(2, 0), precision: 2);
        Assert.Equal(36.0, MilkTeaShop.App.Systems.CustomerSystem.GetBasePatienceSeconds(3, 0), precision: 2);
        Assert.Equal(26.4, MilkTeaShop.App.Systems.CustomerSystem.GetBasePatienceSeconds(4, 0), precision: 2);

        // Shipper Online: Ngày 1 (60s chờ + 30s nhận đơn) > Ngày 2 (50s + 25s) > Ngày 3 (42s + 20s) > Ngày 4 (34.4s + 20s)
        Assert.Equal(60.0, MilkTeaShop.App.Systems.OnlineOrderSystem.GetShipperPatienceSeconds(1, 0), precision: 2);
        Assert.Equal(50.0, MilkTeaShop.App.Systems.OnlineOrderSystem.GetShipperPatienceSeconds(2, 0), precision: 2);
        Assert.Equal(42.0, MilkTeaShop.App.Systems.OnlineOrderSystem.GetShipperPatienceSeconds(3, 0), precision: 2);
        Assert.Equal(34.4, MilkTeaShop.App.Systems.OnlineOrderSystem.GetShipperPatienceSeconds(4, 0), precision: 2);

        Assert.Equal(30.0, MilkTeaShop.App.Systems.OnlineOrderSystem.GetAcceptTimeoutSeconds(1), precision: 2);
        Assert.Equal(25.0, MilkTeaShop.App.Systems.OnlineOrderSystem.GetAcceptTimeoutSeconds(2), precision: 2);
        Assert.Equal(20.0, MilkTeaShop.App.Systems.OnlineOrderSystem.GetAcceptTimeoutSeconds(3), precision: 2);
    }
}

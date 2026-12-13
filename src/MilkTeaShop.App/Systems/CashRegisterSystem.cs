using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý thu tiền từ khách hàng và tủ tiền thối (1k, 2k, 5k, 10k, 20k) theo quy trình quán ăn Việt Nam.
/// </summary>
public sealed class CashRegisterSystem
{
    private static readonly int[] RoundPaymentCandidates =
        [20_000, 30_000, 40_000, 50_000, 60_000, 70_000, 80_000, 100_000];

    public static int DeterminePaidAmount(int billTotal, IRandomSource random)
    {
        if (billTotal <= 0)
        {
            return 0;
        }

        // Khoảng 25% khách trả đúng tiền vừa đủ không cần thối
        if (random.NextDouble() < 0.25)
        {
            return billTotal;
        }

        var candidates = new List<int>();
        foreach (var amount in RoundPaymentCandidates)
        {
            var change = amount - billTotal;
            if (change > 0 && change <= 48_000)
            {
                candidates.Add(amount);
            }
        }

        if (candidates.Count == 0)
        {
            return billTotal + 10_000;
        }

        return candidates[random.NextInt(0, candidates.Count)];
    }

    public static int CalculateTipVnd(int baseTotal, double patienceRatio) =>
        patienceRatio >= GameConstants.TipThresholdRatio - 1e-9
            ? (int)(Math.Round(baseTotal * GameConstants.TipRate / 1000.0, MidpointRounding.AwayFromZero) * 1000)
            : 0;

    public static void OpenForCustomer(GameSessionState session, CustomerState customer, List<SoundEvent> pendingSounds)
    {
        session.ClearActiveSelections();
        session.CashRegister.Open(customer.SlotIndex, customer.TableNumber, customer.Order.TotalPrice, customer.PaidAmount);
        pendingSounds.Add(SoundEvent.Click);
    }

    public static void CompleteCustomerPayment(
        GameSessionState session,
        CustomerState customer,
        double floatingX,
        double floatingY,
        List<SoundEvent> pendingSounds)
    {
        var baseTotal = customer.Order.TotalPrice;
        var tip = CalculateTipVnd(baseTotal, customer.PatienceRatio);
        var earned = baseTotal + tip;

        var levelBefore = session.ShopLevel;
        session.Money += earned;
        session.DayRevenue += earned;
        session.CustomersServed++;
        session.TotalCustomersServed++;
        session.CustomerSlots[customer.SlotIndex] = null;

        session.FloatingTexts.Add(new FloatingTextState
        {
            Text = $"+{CurrencyFormatter.FormatVnd(earned)}",
            X = floatingX,
            Y = floatingY,
            Color = tip > 0 ? "#4D8B52" : "#7A523E"
        });
        pendingSounds.Add(SoundEvent.ServeSuccess);

        if (session.ShopLevel > levelBefore)
        {
            session.FloatingTexts.Add(new FloatingTextState
            {
                Text = $"Lên Cấp {session.ShopLevel}! Mở rộng quán tại Shop",
                X = GameConstants.LogicalWidth / 2.0,
                Y = 98.0,
                Color = "#D98E1F",
                Duration = 2.0
            });
            pendingSounds.Add(SoundEvent.DayComplete);
        }
    }

    public bool HandleInput(
        GameSessionState session,
        InputState input,
        IReadOnlyList<Hitbox> hitboxes,
        List<SoundEvent> pendingSounds)
    {
        if (!input.JustPressed || !session.CashRegister.IsOpen)
        {
            return false;
        }

        foreach (var hitbox in hitboxes)
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.CashBillPrefix, out var denomination))
            {
                session.CashRegister.AddBill(denomination);
                pendingSounds.Add(SoundEvent.Click);
                return false;
            }

            if (hitbox.Id == HitboxIds.ClearChangeButton)
            {
                session.CashRegister.ClearSelection();
                pendingSounds.Add(SoundEvent.Click);
                return false;
            }

            if (hitbox.Id == HitboxIds.ConfirmChangeButton)
            {
                return TryConfirmChange(session, pendingSounds);
            }
        }

        return false;
    }

    private static bool TryConfirmChange(GameSessionState session, List<SoundEvent> pendingSounds)
    {
        var register = session.CashRegister;
        var diff = register.SelectedChangeAmount - register.ChangeDue;

        if (diff < 0)
        {
            register.FeedbackMessage = $"Thối thiếu {CurrencyFormatter.FormatVnd(-diff)}! Chọn thêm tiền thối";
            pendingSounds.Add(SoundEvent.CustomerAngry);
            return false;
        }

        if (diff > 0)
        {
            register.FeedbackMessage = $"Thối dư {CurrencyFormatter.FormatVnd(diff)}! Bấm Xóa lại để chọn lại";
            pendingSounds.Add(SoundEvent.CustomerAngry);
            return false;
        }

        var slot = register.CustomerSlotIndex;
        if (slot >= 0 && slot < session.CustomerSlots.Length && session.CustomerSlots[slot] is { } customer)
        {
            var summary = CustomerFeedbackCatalog.FormatOrderShortSummary(customer.Order);
            var feedbackKind = customer.PatienceRatio >= GameConstants.TipThresholdRatio
                ? CustomerFeedbackKind.GreatServed
                : CustomerFeedbackKind.SlowServed;
            CustomerFeedbackCatalog.CreateEntry(session, feedbackKind, summary, new SystemRandomSource());

            var tableX = 372.0 + slot * 174.0;
            CompleteCustomerPayment(session, customer, tableX, 130.0, pendingSounds);
        }

        register.Reset();
        return true;
    }
}

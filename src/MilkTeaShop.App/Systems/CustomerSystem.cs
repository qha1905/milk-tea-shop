using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý vòng đời Customer tại quầy: sinh khách theo nhịp ngày, hoạt ảnh trượt vào, Order và Patience.
/// </summary>
public sealed class CustomerSystem
{
    public static double GetSpawnIntervalSeconds(int day) =>
        Math.Max(4.5, 9.0 - (day - 1) * 0.6);

    public static double GetTwoItemOrderChance(int day) =>
        Math.Min(0.65, 0.20 + (day - 1) * 0.08);

    public static double GetBasePatienceSeconds(int day, int patienceUpgradeLevel)
    {
        // Kéo dài thời gian chờ ở 3 ngày đầu (Ngày 1: 55s, Ngày 2: 45s, Ngày 3: 36s) để người mới thoải mái làm quen
        var basePatience = day switch
        {
            <= 1 => 55.0,
            2 => 45.0,
            3 => 36.0,
            _ => Math.Max(20.0, 30.0 - (day - 1) * 1.2)
        };
        return basePatience * (1.0 + 0.20 * patienceUpgradeLevel);
    }

    public void Update(
        GameSessionState session,
        double deltaTime,
        IRandomSource random,
        List<SoundEvent> pendingSounds,
        GuidedTutorialSystem? guidedTutorialSystem = null)
    {
        UpdateActiveCustomers(session, deltaTime, random, pendingSounds);
        UpdateSpawning(session, deltaTime, random, guidedTutorialSystem);
    }

    public static bool ConfirmOrderAtCashier(GameSessionState session, List<SoundEvent> pendingSounds, int? specificSlotIndex = null)
    {
        CustomerState? customer = null;
        if (specificSlotIndex is { } idx && idx >= 0 && idx < session.CustomerSlots.Length)
        {
            var candidate = session.CustomerSlots[idx];
            if (candidate is { Phase: CustomerPhase.EnteringCounter or CustomerPhase.OrderingAtCounter, OrderConfirmed: false })
            {
                customer = candidate;
            }
        }
        else
        {
            customer = session.CustomerSlots.FirstOrDefault(c =>
                c is { Phase: CustomerPhase.OrderingAtCounter, OrderConfirmed: false })
                ?? session.CustomerSlots.FirstOrDefault(c =>
                    c is { Phase: CustomerPhase.EnteringCounter, OrderConfirmed: false });
        }

        if (customer is null)
        {
            return false;
        }

        customer.OrderConfirmed = true;
        customer.EnterProgress = 1.0;
        customer.Phase = CustomerPhase.WalkingToTable;
        customer.PhaseProgress = 0.0;

        session.FloatingTexts.Add(new FloatingTextState
        {
            Text = $"Đã nhận đơn → Bàn {customer.TableNumber}",
            X = 160.0,
            Y = 175.0,
            Color = "#4D8B52",
            Duration = 1.2
        });
        pendingSounds.Add(SoundEvent.Click);
        return true;
    }

    private static void UpdateActiveCustomers(
        GameSessionState session,
        double deltaTime,
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        var activeSlots = session.ActiveCustomerSlotCount;
        for (var i = 0; i < activeSlots; i++)
        {
            var customer = session.CustomerSlots[i];
            if (customer is null)
            {
                continue;
            }

            var remainingDelta = AdvanceCustomerPhase(customer, deltaTime);
            if (session.IsClosingTime || customer.Phase != CustomerPhase.SeatedWaiting || remainingDelta <= 0)
            {
                continue;
            }

            customer.Patience = Math.Max(0, customer.Patience - remainingDelta);
            if (customer.Patience <= 0)
            {
                var summary = CustomerFeedbackCatalog.FormatOrderShortSummary(customer.Order);
                CustomerFeedbackCatalog.CreateEntry(session, CustomerFeedbackKind.WaitTimeout, summary, new SystemRandomSource());
                session.CustomerSlots[i] = null;
                session.CustomersLost++;
                session.Reputation = Math.Max(0, session.Reputation - 1);
                pendingSounds.Add(SoundEvent.CustomerAngry);
            }
        }
    }

    private static double AdvanceCustomerPhase(CustomerState customer, double deltaTime)
    {
        var remaining = deltaTime;

        if (customer.Phase == CustomerPhase.EnteringCounter)
        {
            var duration = GameConstants.CustomerEnterDurationSeconds;
            var needed = (1.0 - customer.PhaseProgress) * duration;
            if (remaining + 1e-9 < needed)
            {
                customer.PhaseProgress = Math.Min(1.0, customer.PhaseProgress + remaining / duration);
                customer.EnterProgress = customer.PhaseProgress;
                return 0;
            }

            remaining = Math.Max(0, remaining - needed);
            customer.EnterProgress = 1.0;
            customer.Phase = CustomerPhase.OrderingAtCounter;
            customer.PhaseProgress = 0.0;
        }

        if (customer.Phase == CustomerPhase.OrderingAtCounter)
        {
            // Khách dừng lại tại Quầy Thu Ngân chờ nhân viên bấm "Xác nhận đơn" rồi mới đi về bàn
            if (!customer.OrderConfirmed)
            {
                customer.PhaseProgress = (customer.PhaseProgress + remaining * 0.8) % 1.0;
                return 0;
            }

            customer.Phase = CustomerPhase.WalkingToTable;
            customer.PhaseProgress = 0.0;
        }

        if (customer.Phase == CustomerPhase.WalkingToTable)
        {
            var duration = GameConstants.CustomerWalkToTableDurationSeconds;
            var needed = (1.0 - customer.PhaseProgress) * duration;
            if (remaining + 1e-9 < needed)
            {
                customer.PhaseProgress = Math.Min(1.0, customer.PhaseProgress + remaining / duration);
                return 0;
            }

            remaining = Math.Max(0, remaining - needed);
            customer.Phase = CustomerPhase.SeatedWaiting;
            customer.PhaseProgress = 1.0;
        }

        return remaining;
    }

    private static void UpdateSpawning(
        GameSessionState session,
        double deltaTime,
        IRandomSource random,
        GuidedTutorialSystem? guidedTutorialSystem)
    {
        if (session.IsClosingTime)
        {
            return;
        }

        session.CustomerSpawnTimer = Math.Max(0, session.CustomerSpawnTimer - deltaTime);
        if (guidedTutorialSystem is not null && guidedTutorialSystem.TrySpawnGuidedCustomer(session))
        {
            return;
        }

        if (session.CustomerSpawnTimer > 1e-9)
        {
            return;
        }

        // Quầy thu ngân chỉ tiếp một khách mỗi lần: chờ xác nhận đơn xong mới đón khách tiếp theo
        if (session.HasCustomerAtCashier)
        {
            return;
        }

        var activeSlots = session.ActiveCustomerSlotCount;
        var emptySlotIndices = new List<int>(activeSlots);
        for (var i = 0; i < activeSlots; i++)
        {
            if (session.CustomerSlots[i] is null)
            {
                emptySlotIndices.Add(i);
            }
        }

        if (emptySlotIndices.Count == 0)
        {
            return;
        }

        var chosenSlot = emptySlotIndices[random.NextInt(0, emptySlotIndices.Count)];
        session.CustomerSlots[chosenSlot] = CreateCustomer(session, chosenSlot, random);
        session.CustomerSpawnTimer = GetSpawnIntervalSeconds(session.Day);
    }

    private static CustomerState CreateCustomer(GameSessionState session, int slotIndex, IRandomSource random)
    {
        var unlockedItems = MenuCatalog.GetUnlockedMenuItems(session.UnlockedMenuItemIds);
        var itemCount = random.NextDouble() < GetTwoItemOrderChance(session.Day) ? 2 : 1;

        var items = new List<OrderItemState>(itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            var chosen = unlockedItems[random.NextInt(0, unlockedItems.Count)];
            DrinkSize? size = chosen.Category == MenuItemCategory.Drink
                ? MenuCatalog.AllDrinkSizes[random.NextInt(0, MenuCatalog.AllDrinkSizes.Count)]
                : null;
            items.Add(new OrderItemState(chosen.Id, size));
        }

        var maxPatience = GetBasePatienceSeconds(session.Day, session.PatienceUpgradeLevel);
        return new CustomerState
        {
            SlotIndex = slotIndex,
            OrderSequence = session.NextOrderSequence++,
            Order = new CustomerOrder(items),
            MaxPatience = maxPatience,
            Patience = maxPatience,
            EnterProgress = 0.0,
            Phase = CustomerPhase.EnteringCounter,
            PhaseProgress = 0.0,
            AvatarVariant = random.NextInt(0, 4)
        };
    }
}

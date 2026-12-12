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

    public static double GetBasePatienceSeconds(int day, int patienceUpgradeLevel) =>
        Math.Max(20.0, 30.0 - (day - 1) * 1.2) * (1.0 + 0.20 * patienceUpgradeLevel);

    public void Update(
        GameSessionState session,
        double deltaTime,
        IRandomSource random,
        List<SoundEvent> pendingSounds,
        GuidedTutorialSystem? guidedTutorialSystem = null)
    {
        UpdateActiveCustomers(session, deltaTime, pendingSounds);
        UpdateSpawning(session, deltaTime, random, guidedTutorialSystem);
    }

    private static void UpdateActiveCustomers(
        GameSessionState session,
        double deltaTime,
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
            var duration = GameConstants.CustomerCounterOrderDurationSeconds;
            var needed = (1.0 - customer.PhaseProgress) * duration;
            if (remaining + 1e-9 < needed)
            {
                customer.PhaseProgress = Math.Min(1.0, customer.PhaseProgress + remaining / duration);
                return 0;
            }

            remaining = Math.Max(0, remaining - needed);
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

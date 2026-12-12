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
        List<SoundEvent> pendingSounds)
    {
        UpdateActiveCustomers(session, deltaTime, pendingSounds);
        UpdateSpawning(session, deltaTime, random);
    }

    private static void UpdateActiveCustomers(
        GameSessionState session,
        double deltaTime,
        List<SoundEvent> pendingSounds)
    {
        for (var i = 0; i < session.CustomerSlots.Length; i++)
        {
            var customer = session.CustomerSlots[i];
            if (customer is null)
            {
                continue;
            }

            if (customer.EnterProgress < 1.0)
            {
                customer.EnterProgress = Math.Min(
                    1.0,
                    customer.EnterProgress + deltaTime / GameConstants.CustomerEnterDurationSeconds);
            }

            customer.Patience = Math.Max(0, customer.Patience - deltaTime);
            if (customer.Patience <= 0)
            {
                session.CustomerSlots[i] = null;
                session.CustomersLost++;
                session.Reputation = Math.Max(0, session.Reputation - 1);
                pendingSounds.Add(SoundEvent.CustomerAngry);
            }
        }
    }

    private static void UpdateSpawning(GameSessionState session, double deltaTime, IRandomSource random)
    {
        session.CustomerSpawnTimer = Math.Max(0, session.CustomerSpawnTimer - deltaTime);
        if (session.CustomerSpawnTimer > 1e-9)
        {
            return;
        }

        var emptySlotIndices = new List<int>(GameConstants.MaxCustomerSlots);
        for (var i = 0; i < session.CustomerSlots.Length; i++)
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
            items.Add(new OrderItemState(chosen.Id));
        }

        var maxPatience = GetBasePatienceSeconds(session.Day, session.PatienceUpgradeLevel);
        return new CustomerState
        {
            SlotIndex = slotIndex,
            Order = new CustomerOrder(items),
            MaxPatience = maxPatience,
            Patience = maxPatience,
            EnterProgress = 0.0,
            AvatarVariant = random.NextInt(0, 4)
        };
    }
}

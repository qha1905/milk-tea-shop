using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Quản lý đơn hàng bán online qua app (ShopeeFood, GrabFood, Xanh SM, BeFood) và shipper đến quán nhận món.
/// </summary>
public sealed class OnlineOrderSystem
{
    public static double GetSpawnIntervalSeconds(int day) => day switch
    {
        <= 1 => 18.0,
        2 => 16.0,
        _ => Math.Max(8.5, 14.5 - (day - 1) * 0.8)
    };

    public static double GetAcceptTimeoutSeconds(int day) => day switch
    {
        <= 1 => 30.0,
        2 => 25.0,
        _ => GameConstants.OnlineOrderAcceptTimeoutSeconds
    };

    public static double GetShipperPatienceSeconds(int day, int patienceUpgradeLevel)
    {
        var basePatience = day switch
        {
            <= 1 => 60.0,
            2 => 50.0,
            3 => 42.0,
            _ => Math.Max(26.0, 38.0 - (day - 1) * 1.2)
        };
        return basePatience * (1.0 + 0.20 * patienceUpgradeLevel);
    }

    public void Update(
        GameSessionState session,
        double deltaTime,
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        UpdateActiveOnlineOrders(session, deltaTime, pendingSounds);
        UpdateSpawning(session, deltaTime, random, pendingSounds);
    }

    public static bool AcceptOnlineOrder(
        GameSessionState session,
        int slotIndex,
        List<SoundEvent> pendingSounds)
    {
        if (slotIndex < 0 || slotIndex >= session.OnlineOrderSlots.Length)
        {
            return false;
        }

        var order = session.OnlineOrderSlots[slotIndex];
        if (order is null || !order.IsPendingAccept)
        {
            return false;
        }

        var brand = DeliveryBrandCatalog.GetBrand(order.Brand);
        order.Phase = OnlineOrderPhase.ShipperArriving;
        order.ArriveProgress = 0.0;

        session.FloatingTexts.Add(new FloatingTextState
        {
            Text = $"Shipper {brand.Name} đang đến!",
            X = 914.0,
            Y = 128.0 + slotIndex * 116.0,
            Color = brand.PrimaryColor,
            Duration = 1.3
        });
        pendingSounds.Add(SoundEvent.Click);
        return true;
    }

    public static void DeliverItemToShipper(
        GameSessionState session,
        ServingSlotRef slot,
        int onlineSlotIndex,
        Hitbox shipperHitbox,
        List<SoundEvent> pendingSounds)
    {
        if (onlineSlotIndex < 0 || onlineSlotIndex >= session.OnlineOrderSlots.Length)
        {
            return;
        }

        var menuItemId = session.GetTraySlots(slot.Kind)[slot.SlotIndex];
        var servedSize = session.GetTrayItemSize(slot);
        var onlineOrder = session.OnlineOrderSlots[onlineSlotIndex];
        if (menuItemId is null || onlineOrder is null || !onlineOrder.IsShipperAtCounter)
        {
            return;
        }

        session.ClearTrayItem(slot);

        var matchingItem = onlineOrder.Order.Items.FirstOrDefault(i =>
            i.MenuItemId == menuItemId
            && i.DrinkSize == servedSize
            && !i.IsCompleted);

        var centerX = shipperHitbox.X + shipperHitbox.Width / 2.0;
        var textY = shipperHitbox.Y + 26.0;
        var brand = DeliveryBrandCatalog.GetBrand(onlineOrder.Brand);

        if (matchingItem is null)
        {
            var isWrongSize = onlineOrder.Order.Items.Any(i => i.MenuItemId == menuItemId && !i.IsCompleted);
            var orderSummary = CustomerFeedbackCatalog.FormatOrderShortSummary(onlineOrder.Order);
            CustomerFeedbackCatalog.CreateEntry(
                session,
                CustomerFeedbackKind.ShipperWrongItem,
                orderSummary,
                new SystemRandomSource(),
                brandName: brand.Name);

            session.OnlineOrderSlots[onlineSlotIndex] = null;
            session.CustomersLost++;
            session.Reputation = Math.Max(0, session.Reputation - 1);
            session.FloatingTexts.Add(new FloatingTextState
            {
                Text = isWrongSize ? $"Sai size {brand.Name}! -1 ♥" : $"Sai món {brand.Name}! -1 ♥",
                X = centerX,
                Y = textY,
                Color = "#E05A47"
            });
            pendingSounds.Add(SoundEvent.CustomerAngry);
            return;
        }

        matchingItem.IsCompleted = true;
        if (!onlineOrder.Order.IsAllCompleted)
        {
            pendingSounds.Add(SoundEvent.Click);
            return;
        }

        // Đơn Online thanh toán qua ví app (không cần thối tiền mặt), thưởng +15% nếu giao lúc kiên nhẫn Xanh
        var basePrice = onlineOrder.Order.TotalPrice;
        var fastBonus = onlineOrder.PatienceLevel == PatienceLevel.Green
            ? (int)Math.Round(basePrice * GameConstants.OnlineFastDeliveryBonusRate / 1000.0, MidpointRounding.AwayFromZero) * 1000
            : 0;
        var payout = basePrice + fastBonus;

        var completedSummary = CustomerFeedbackCatalog.FormatOrderShortSummary(onlineOrder.Order);
        CustomerFeedbackCatalog.CreateEntry(
            session,
            onlineOrder.PatienceLevel == PatienceLevel.Green ? CustomerFeedbackKind.FastShipper : CustomerFeedbackKind.SlowServed,
            completedSummary,
            new SystemRandomSource(),
            brandName: brand.Name);

        session.Money += payout;
        session.DayRevenue += payout;
        session.CustomersServed++;
        session.TotalCustomersServed++;
        session.OnlineOrdersCompleted++;
        session.TotalOnlineOrdersCompleted++;
        session.OnlineOrderSlots[onlineSlotIndex] = null;

        session.FloatingTexts.Add(new FloatingTextState
        {
            Text = $"+{CurrencyFormatter.FormatVnd(payout)} ({brand.Name})",
            X = centerX,
            Y = textY,
            Color = brand.Brand == DeliveryBrand.BeFood ? "#B8860B" : brand.PrimaryColor,
            Duration = 1.6
        });
        pendingSounds.Add(SoundEvent.ServeSuccess);
    }

    private static void UpdateActiveOnlineOrders(
        GameSessionState session,
        double deltaTime,
        List<SoundEvent> pendingSounds)
    {
        for (var i = 0; i < session.OnlineOrderSlots.Length; i++)
        {
            var order = session.OnlineOrderSlots[i];
            if (order is null)
            {
                continue;
            }

            if (order.Phase == OnlineOrderPhase.PendingAccept)
            {
                if (session.IsClosingTime)
                {
                    continue;
                }

                order.AcceptTimeRemaining = Math.Max(0, order.AcceptTimeRemaining - deltaTime);
                if (order.AcceptTimeRemaining <= 0)
                {
                    var brand = DeliveryBrandCatalog.GetBrand(order.Brand);
                    session.OnlineOrderSlots[i] = null;
                    session.FloatingTexts.Add(new FloatingTextState
                    {
                        Text = $"Hết giờ nhận {brand.Name}",
                        X = 914.0,
                        Y = 140.0 + i * 116.0,
                        Color = "#8C6249",
                        Duration = 1.1
                    });
                }

                continue;
            }

            var remaining = deltaTime;
            if (order.Phase == OnlineOrderPhase.ShipperArriving)
            {
                var duration = GameConstants.OnlineShipperArriveDurationSeconds;
                var needed = (1.0 - order.ArriveProgress) * duration;
                if (remaining + 1e-9 < needed)
                {
                    order.ArriveProgress = Math.Min(1.0, order.ArriveProgress + remaining / duration);
                    continue;
                }

                remaining = Math.Max(0, remaining - needed);
                order.ArriveProgress = 1.0;
                order.Phase = OnlineOrderPhase.ShipperWaiting;
            }

            if (session.IsClosingTime || remaining <= 0)
            {
                continue;
            }

            order.Patience = Math.Max(0, order.Patience - remaining);
            if (order.Patience <= 0)
            {
                var brand = DeliveryBrandCatalog.GetBrand(order.Brand);
                var orderSummary = CustomerFeedbackCatalog.FormatOrderShortSummary(order.Order);
                CustomerFeedbackCatalog.CreateEntry(
                    session,
                    CustomerFeedbackKind.ShipperTimeout,
                    orderSummary,
                    new SystemRandomSource(),
                    brandName: brand.Name);

                session.OnlineOrderSlots[i] = null;
                session.CustomersLost++;
                session.Reputation = Math.Max(0, session.Reputation - 1);
                session.FloatingTexts.Add(new FloatingTextState
                {
                    Text = $"Shipper {brand.Name} hủy! -1 ♥",
                    X = 914.0,
                    Y = 140.0 + i * 116.0,
                    Color = "#E05A47"
                });
                pendingSounds.Add(SoundEvent.CustomerAngry);
            }
        }
    }

    private static void UpdateSpawning(
        GameSessionState session,
        double deltaTime,
        IRandomSource random,
        List<SoundEvent> pendingSounds)
    {
        if (session.GuidedTutorial.IsActive || session.IsClosingTime)
        {
            return;
        }

        session.OnlineOrderSpawnTimer -= deltaTime;
        if (session.OnlineOrderSpawnTimer > 1e-9)
        {
            return;
        }

        var emptySlot = FindFirstEmptySlot(session.OnlineOrderSlots);
        if (emptySlot < 0)
        {
            session.OnlineOrderSpawnTimer = 0;
            return;
        }

        var brandIndex = random.NextInt(0, DeliveryBrandCatalog.AllBrands.Count);
        var brand = DeliveryBrandCatalog.AllBrands[brandIndex].Brand;
        var order = BuildOnlineOrder(session, random);
        var maxPatience = GetShipperPatienceSeconds(session.Day, session.PatienceUpgradeLevel);

        var maxAcceptTime = GetAcceptTimeoutSeconds(session.Day);
        session.OnlineOrderSlots[emptySlot] = new OnlineOrderState
        {
            SlotIndex = emptySlot,
            OrderSequence = session.NextOnlineOrderSequence++,
            Brand = brand,
            Order = order,
            Phase = OnlineOrderPhase.PendingAccept,
            MaxAcceptTime = maxAcceptTime,
            AcceptTimeRemaining = maxAcceptTime,
            ArriveProgress = 0.0,
            MaxPatience = maxPatience,
            Patience = maxPatience
        };

        var brandDef = DeliveryBrandCatalog.GetBrand(brand);
        session.FloatingTexts.Add(new FloatingTextState
        {
            Text = $"Đơn {brandDef.Name} mới!",
            X = 914.0,
            Y = 122.0 + emptySlot * 116.0,
            Color = brandDef.Brand == DeliveryBrand.BeFood ? "#B8860B" : brandDef.PrimaryColor,
            Duration = 1.3
        });
        pendingSounds.Add(SoundEvent.ItemReady);

        session.OnlineOrderSpawnTimer = GetSpawnIntervalSeconds(session.Day);
    }

    private static int FindFirstEmptySlot(OnlineOrderState?[] slots)
    {
        for (var i = 0; i < slots.Length; i++)
        {
            if (slots[i] is null)
            {
                return i;
            }
        }

        return -1;
    }

    private static CustomerOrder BuildOnlineOrder(GameSessionState session, IRandomSource random)
    {
        var unlocked = MenuCatalog.GetUnlockedMenuItems(session.UnlockedMenuItemIds);
        var twoItemChance = Math.Min(0.70, CustomerSystem.GetTwoItemOrderChance(session.Day) + 0.12);
        var itemCount = random.NextDouble() < twoItemChance ? 2 : 1;

        var items = new List<OrderItemState>(itemCount);
        for (var i = 0; i < itemCount; i++)
        {
            var menuIndex = random.NextInt(0, unlocked.Count);
            var menu = unlocked[menuIndex];
            DrinkSize? size = menu.Category == MenuItemCategory.Drink
                ? MenuCatalog.AllDrinkSizes[random.NextInt(0, MenuCatalog.AllDrinkSizes.Count)]
                : null;
            items.Add(new OrderItemState(menu.Id, size));
        }

        return new CustomerOrder(items);
    }
}

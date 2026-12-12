using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Điều phối hướng dẫn tương tác trực tiếp trong lần đầu chơi, tự động cập nhật bước và chỉ định mục tiêu cần đánh dấu.
/// </summary>
public sealed class GuidedTutorialSystem
{
    public void Start(GameSessionState session)
    {
        session.GuidedTutorial.Start();
        session.CustomerSpawnTimer = 0.25;
    }

    public bool TrySpawnGuidedCustomer(GameSessionState session)
    {
        var guided = session.GuidedTutorial;
        if (!guided.IsActive)
        {
            return false;
        }

        if (guided.GuidedCustomerSpawned)
        {
            return true;
        }

        if (session.CustomerSpawnTimer > 1e-9)
        {
            return true;
        }

        var slot = guided.TargetCustomerSlot;
        var maxPatience = CustomerSystem.GetBasePatienceSeconds(session.Day, session.PatienceUpgradeLevel);
        var order = new CustomerOrder([new OrderItemState(guided.TargetDrinkMenuItemId, guided.TargetDrinkSize)]);
        session.CustomerSlots[slot] = new CustomerState
        {
            SlotIndex = slot,
            OrderSequence = session.NextOrderSequence++,
            Order = order,
            MaxPatience = maxPatience,
            Patience = maxPatience,
            EnterProgress = 0.0,
            Phase = CustomerPhase.EnteringCounter,
            PhaseProgress = 0.0,
            OrderConfirmed = false,
            AvatarVariant = 0
        };
        guided.GuidedCustomerSpawned = true;
        session.CustomerSpawnTimer = CustomerSystem.GetSpawnIntervalSeconds(session.Day);
        return true;
    }

    public bool SyncAndUpdate(GameSessionState session)
    {
        var guided = session.GuidedTutorial;
        if (!guided.IsActive)
        {
            return false;
        }

        // Hoàn thành hướng dẫn ngay khi người chơi phục vụ thành công đơn đầu tiên
        if (session.CustomersServed > 0)
        {
            guided.Finish();
            session.CustomerSpawnTimer = Math.Min(session.CustomerSpawnTimer, 2.0);
            session.FloatingTexts.Add(new FloatingTextState
            {
                Text = "Hoàn thành hướng dẫn!",
                X = 640,
                Y = 180,
                Color = "#4D8B52",
                Duration = 2.0
            });
            return true;
        }

        // Bảo vệ người mới nếu lỡ giao sai trong lúc đang học: khôi phục tim và mời lại khách hướng dẫn
        var customer = session.CustomerSlots[guided.TargetCustomerSlot];
        if (guided.GuidedCustomerSpawned && customer is null)
        {
            session.Reputation = session.MaxReputation;
            session.CustomersLost = 0;
            guided.GuidedCustomerSpawned = false;
            session.CustomerSpawnTimer = 0.2;
            guided.Step = GuidedTutorialStep.WaitForCustomer;
            return false;
        }

        if (customer is not null)
        {
            customer.Patience = Math.Max(customer.Patience, customer.MaxPatience * 0.85);
        }

        guided.Step = ComputeCurrentStep(session, guided, customer);
        return false;
    }

    public static int FindMatchingCounterSlot(GameSessionState session)
    {
        var guided = session.GuidedTutorial;
        var station = session.DrinkStation;
        for (var i = 0; i < station.DrinkCounterSlots.Length; i++)
        {
            if (station.DrinkCounterSlots[i] == guided.TargetDrinkMenuItemId
                && station.DrinkCounterSizes[i] == guided.TargetDrinkSize)
            {
                return i;
            }
        }

        return -1;
    }

    public static string? GetHighlightTargetHitboxId(GameSessionState session)
    {
        var guided = session.GuidedTutorial;
        if (!guided.IsActive)
        {
            return null;
        }

        var recipe = MenuCatalog.DrinkRecipes.First(r => r.MenuItemId == guided.TargetDrinkMenuItemId);
        return guided.Step switch
        {
            GuidedTutorialStep.ConfirmCustomerOrder => HitboxIds.ConfirmOrderButton,
            GuidedTutorialStep.SelectBaseIngredient => HitboxIds.Ingredient(recipe.BaseIngredientId),
            GuidedTutorialStep.SelectMixIngredient => HitboxIds.Ingredient(recipe.MixIngredientId),
            GuidedTutorialStep.SelectToppingIngredient => HitboxIds.Ingredient(recipe.ToppingIngredientId),
            GuidedTutorialStep.SelectDrinkSize => HitboxIds.DrinkSize(guided.TargetDrinkSize),
            GuidedTutorialStep.StartBrew => HitboxIds.BrewDrinkButton,
            GuidedTutorialStep.SelectReadyDrink => FindMatchingCounterSlot(session) is var slot && slot >= 0
                ? HitboxIds.DrinkCounterSlot(slot)
                : null,
            GuidedTutorialStep.DeliverToCustomer => HitboxIds.CustomerSlot(guided.TargetCustomerSlot),
            GuidedTutorialStep.CollectPayment => HitboxIds.CustomerSlot(guided.TargetCustomerSlot),
            _ => null
        };
    }

    public static (string StepBadge, string Instruction, string TargetCue) GetStepPrompt(GuidedTutorialStep step) => step switch
    {
        GuidedTutorialStep.WaitForCustomer => (
            "Bước 1/8",
            "Khách đang bước vào Quầy Thu Ngân để gọi Trà sữa trân châu [M]...",
            "Khách vào"),
        GuidedTutorialStep.ConfirmCustomerOrder => (
            "Bước 1/8",
            "Khách đang gọi Trà sữa [M] tại Quầy Thu Ngân! Bấm Xác nhận đơn để khách về Bàn 1",
            "Xác nhận đơn!"),
        GuidedTutorialStep.SelectBaseIngredient => (
            "Bước 2/8",
            "Bấm chọn cốt trà: Trà Đen (nhìn khung nhấp nháy bên dưới)",
            "Chọn Trà Đen"),
        GuidedTutorialStep.SelectMixIngredient => (
            "Bước 2/8",
            "Tuyệt! Bấm tiếp pha nền: Sữa Tươi",
            "Chọn Sữa Tươi"),
        GuidedTutorialStep.SelectToppingIngredient => (
            "Bước 2/8",
            "Bấm tiếp topping: Trân Châu để đủ 3 nguyên liệu",
            "Chọn Trân Châu"),
        GuidedTutorialStep.SelectDrinkSize => (
            "Bước 3/8",
            "Khách gọi Size M — bấm chọn nút M (+4k) ở hàng Size!",
            "Chọn Size M"),
        GuidedTutorialStep.StartBrew => (
            "Bước 4/8",
            "Đủ công thức & Size M! Bấm Pha/Lắc để máy bắt đầu pha chế",
            "Bấm Pha/Lắc"),
        GuidedTutorialStep.WaitForBrew => (
            "Bước 4/8",
            "Đang lắc ly Trà sữa Size M... chờ thanh tiến trình chạy xong!",
            "Đang pha..."),
        GuidedTutorialStep.SelectReadyDrink => (
            "Bước 5/8",
            "Ly đã xong trên Quầy ly! Bấm chọn (hoặc kéo) ly Trà sữa Size M",
            "Chọn ly này"),
        GuidedTutorialStep.DeliverToCustomer => (
            "Bước 6/8",
            "Bấm vào (hoặc thả ly lên) Bàn 1 để giao món cho khách!",
            "Giao Bàn 1"),
        GuidedTutorialStep.CollectPayment => (
            "Bước 7/8",
            "Khách đưa 50.000đ! Bấm vào Bàn 1 để nhận tiền và mở tủ tiền thối",
            "Thu tiền!"),
        GuidedTutorialStep.GiveChange => (
            "Bước 8/8",
            "Chọn đủ 26.000đ tiền thối (gợi ý: 20k + 5k + 1k) rồi bấm Trả tiền thối!",
            "Thối 26k"),
        _ => ("Hướng dẫn", "Làm theo vùng đánh dấu trên màn hình", "Bấm đây")
    };

    private static GuidedTutorialStep ComputeCurrentStep(
        GameSessionState session,
        GuidedTutorialState guided,
        CustomerState? customer)
    {
        if (session.CashRegister.IsOpen)
        {
            return GuidedTutorialStep.GiveChange;
        }

        if (customer is null || customer.Phase == CustomerPhase.EnteringCounter)
        {
            return GuidedTutorialStep.WaitForCustomer;
        }

        if (customer.IsWaitingOrderConfirmation)
        {
            return GuidedTutorialStep.ConfirmCustomerOrder;
        }

        if (customer.IsWaitingToPay)
        {
            return GuidedTutorialStep.CollectPayment;
        }

        var readySlot = FindMatchingCounterSlot(session);
        if (readySlot >= 0)
        {
            var interaction = session.ServingInteraction;
            var targetRef = new ServingSlotRef(ServingTrayKind.DrinkCounter, readySlot);
            if (interaction.SelectedSlot == targetRef
                || (interaction.IsDragging && interaction.PressedSlot == targetRef))
            {
                return GuidedTutorialStep.DeliverToCustomer;
            }

            return GuidedTutorialStep.SelectReadyDrink;
        }

        var station = session.DrinkStation;
        if (station.IsBrewing
            && station.BrewingMenuItemId == guided.TargetDrinkMenuItemId
            && station.BrewingDrinkSize == guided.TargetDrinkSize)
        {
            return GuidedTutorialStep.WaitForBrew;
        }

        var recipe = MenuCatalog.DrinkRecipes.First(r => r.MenuItemId == guided.TargetDrinkMenuItemId);
        if (station.SelectedBaseId != recipe.BaseIngredientId)
        {
            return GuidedTutorialStep.SelectBaseIngredient;
        }

        if (station.SelectedMixId != recipe.MixIngredientId)
        {
            return GuidedTutorialStep.SelectMixIngredient;
        }

        if (station.SelectedToppingId != recipe.ToppingIngredientId)
        {
            return GuidedTutorialStep.SelectToppingIngredient;
        }

        if (station.SelectedSize != guided.TargetDrinkSize)
        {
            return GuidedTutorialStep.SelectDrinkSize;
        }

        return GuidedTutorialStep.StartBrew;
    }
}

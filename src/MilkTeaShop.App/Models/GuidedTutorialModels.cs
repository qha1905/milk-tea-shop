namespace MilkTeaShop.App.Models;

/// <summary>
/// Các bước hướng dẫn tương tác trực tiếp trong lần đầu vào chơi, đánh dấu rõ từng thao tác cần làm.
/// </summary>
public enum GuidedTutorialStep
{
    Inactive,
    WaitForCustomer,
    ConfirmCustomerOrder,
    SelectBaseIngredient,
    SelectMixIngredient,
    SelectToppingIngredient,
    SelectDrinkSize,
    StartBrew,
    WaitForBrew,
    SelectReadyDrink,
    DeliverToCustomer,
    CollectPayment,
    GiveChange,
    Completed
}

/// <summary>
/// Trạng thái chế độ hướng dẫn tương tác trực tiếp trên màn chơi cho người chơi lần đầu.
/// </summary>
public sealed class GuidedTutorialState
{
    public bool IsActive { get; set; }
    public GuidedTutorialStep Step { get; set; } = GuidedTutorialStep.Inactive;
    public int TargetCustomerSlot { get; set; }
    public string TargetDrinkMenuItemId { get; set; } = MenuCatalog.DrinkPearlMilkTeaId;
    public DrinkSize TargetDrinkSize { get; set; } = DrinkSize.Medium;
    public bool GuidedCustomerSpawned { get; set; }

    public void Start()
    {
        IsActive = true;
        Step = GuidedTutorialStep.WaitForCustomer;
        TargetCustomerSlot = 0;
        TargetDrinkMenuItemId = MenuCatalog.DrinkPearlMilkTeaId;
        TargetDrinkSize = DrinkSize.Medium;
        GuidedCustomerSpawned = false;
    }

    public void Finish()
    {
        IsActive = false;
        Step = GuidedTutorialStep.Completed;
    }

    public void ResetInactive()
    {
        IsActive = false;
        Step = GuidedTutorialStep.Inactive;
        GuidedCustomerSpawned = false;
    }
}

/// <summary>
/// Trạng thái trình phát video minh họa động cho từng tình huống trong màn Hướng dẫn.
/// </summary>
public sealed class TutorialVideoState
{
    public const int ScenarioCount = 4;
    public const double ScenarioDurationSeconds = 6.0;

    public int ActiveScenarioIndex { get; set; }
    public bool IsPlaying { get; set; } = true;
    public double ElapsedSeconds { get; set; }

    public double Progress =>
        ScenarioDurationSeconds > 0
            ? Math.Clamp((ElapsedSeconds % ScenarioDurationSeconds) / ScenarioDurationSeconds, 0, 1)
            : 0;

    public void SelectScenario(int index)
    {
        ActiveScenarioIndex = Math.Clamp(index, 0, ScenarioCount - 1);
        ElapsedSeconds = 0;
        IsPlaying = true;
    }

    public void Replay()
    {
        ElapsedSeconds = 0;
        IsPlaying = true;
    }

    public void Advance(double deltaTime)
    {
        if (!IsPlaying || deltaTime <= 0)
        {
            return;
        }

        ElapsedSeconds = (ElapsedSeconds + deltaTime) % ScenarioDurationSeconds;
    }
}

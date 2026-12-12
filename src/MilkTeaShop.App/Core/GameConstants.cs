namespace MilkTeaShop.App.Core;

/// <summary>
/// Các hằng số logic cốt lõi của trò chơi (tọa độ 1280x720, chu kỳ ngày, uy tín).
/// </summary>
public static class GameConstants
{
    public const int LogicalWidth = 1280;
    public const int LogicalHeight = 720;
    public const double MaxDeltaTimeSeconds = 0.1;

    public const int InitialDay = 1;
    public const double ServingDurationSeconds = 180.0;
    public const int MaxReputation = 5;

    public const int BaseCustomerSlots = 4;
    public const int MaxCustomerSlots = 6;
    public const double FirstCustomerSpawnDelaySeconds = 1.5;
    public const double CustomerEnterDurationSeconds = 0.4;
    public const double CustomerCounterOrderDurationSeconds = 0.55;
    public const double CustomerWalkToTableDurationSeconds = 0.60;

    public const double DrinkBrewDurationSeconds = 2.2;
    public const int BaseDrinkCounterCapacity = 2;
    public const int MaxDrinkCounterCapacity = 4;
    public const int BaseWarmingTrayCapacity = 3;
    public const int MaxWarmingTrayCapacity = 4;
    public const double FriedFishBallsDurationSeconds = 3.0;
    public const double MixedRicePaperDurationSeconds = 2.5;
    public const double CheeseFriesDurationSeconds = 3.2;
    public const double FriedSausageDurationSeconds = 2.8;
    public const double ShakenMangoDurationSeconds = 2.2;
    public const double TipThresholdRatio = 0.60;
    public const double TipRate = 0.25;

    public const int MaxOnlineOrderSlots = 2;
    public const double FirstOnlineOrderDelaySeconds = 11.5;
    public const double OnlineOrderAcceptTimeoutSeconds = 20.0;
    public const double OnlineShipperArriveDurationSeconds = 0.75;
    public const double OnlineFastDeliveryBonusRate = 0.15;

    public const string SaveStorageKey = "milk-tea-shop-save-v1";
    public const string MidDaySaveStorageKey = "milk-tea-shop-midday-v1";
    public const double MidDayAutoSaveIntervalSeconds = 5.0;
    public const string TutorialSeenStorageKey = "milk-tea-shop-tutorial-seen-v1";
}

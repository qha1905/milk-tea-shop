using System.Text.Json.Serialization;

namespace MilkTeaShop.App.Models;

/// <summary>
/// Các sự kiện âm thanh Web Audio API được phát trong một frame.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<SoundEvent>))]
public enum SoundEvent
{
    Click,
    ItemReady,
    ServeSuccess,
    CustomerAngry,
    DayComplete
}

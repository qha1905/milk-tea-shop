namespace MilkTeaShop.App.Models;

/// <summary>
/// Trạng thái tổng thể của vòng đời trò chơi.
/// </summary>
public enum GameState
{
    Menu,
    Tutorial,
    Playing,
    CashRegister,
    Paused,
    RecipeBook,
    MusicPlayer,
    Feedback,
    Shop,
    GameOver
}

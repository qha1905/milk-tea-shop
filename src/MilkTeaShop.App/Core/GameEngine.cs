using MilkTeaShop.App.Models;
using MilkTeaShop.App.Rendering;
using MilkTeaShop.App.Systems;

namespace MilkTeaShop.App.Core;

/// <summary>
/// Bộ máy trò chơi trung tâm điều phối vòng đời game, xử lý input 1280x720 và sinh batch render mỗi frame.
/// </summary>
public sealed class GameEngine
{
    private readonly IRandomSource _random;
    private readonly IStorageAdapter _storage;
    private readonly CanvasRenderer _renderer;
    private readonly ServingPhaseSystem _servingPhaseSystem;
    private readonly ShopPhaseSystem _shopPhaseSystem;
    private readonly List<SoundEvent> _pendingSounds = new();
    private InputState _lastInput = InputState.Empty;

    public GameEngine(IRandomSource random, IStorageAdapter storage)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _renderer = new CanvasRenderer();
        _servingPhaseSystem = new ServingPhaseSystem();
        _shopPhaseSystem = new ShopPhaseSystem();
    }

    public GameState State { get; private set; } = GameState.Menu;
    public GameSessionState Session { get; } = new();

    public void Update(double deltaTime, InputState input)
    {
        var clampedDelta = ClampDeltaTime(deltaTime);
        _lastInput = input;

        if (State == GameState.Menu)
        {
            HandleMenuInput(input);
            return;
        }

        if (State == GameState.Playing)
        {
            var hitboxes = _renderer.GetPlayingHitboxes(Session);
            _servingPhaseSystem.Update(Session, clampedDelta, input, hitboxes, _random, _pendingSounds);
            if (Session.TimeRemaining <= 0)
            {
                TransitionToShop();
            }
            return;
        }

        if (State == GameState.Shop)
        {
            var hitboxes = _renderer.GetShopHitboxes();
            if (_shopPhaseSystem.Update(Session, input, hitboxes, _pendingSounds))
            {
                State = GameState.Playing;
            }
        }
    }

    private void TransitionToShop()
    {
        Session.TimeRemaining = 0;
        Session.ServingInteraction.Reset();
        Session.DrinkStation.SelectedCounterSlot = null;
        Session.SnackStation.SelectedTraySlot = null;
        State = GameState.Shop;
        _pendingSounds.Add(SoundEvent.DayComplete);
    }

    private void HandleMenuInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetMenuHitboxes())
        {
            if (hitbox.Id == HitboxIds.NewGameButton && hitbox.Contains(input.PointerX, input.PointerY))
            {
                Session.ResetNewRun();
                State = GameState.Playing;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }
        }
    }

    public RenderBatch Render()
    {
        var sounds = _pendingSounds.ToArray();
        _pendingSounds.Clear();
        return _renderer.Render(State, Session, _lastInput, sounds);
    }

    private static double ClampDeltaTime(double deltaTime) =>
        double.IsNaN(deltaTime) || double.IsInfinity(deltaTime)
            ? 0
            : Math.Clamp(deltaTime, 0, GameConstants.MaxDeltaTimeSeconds);
}

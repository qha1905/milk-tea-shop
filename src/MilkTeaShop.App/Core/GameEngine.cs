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
            if (HandleServingHudInput(input, hitboxes, out var muteClicked))
            {
                return;
            }

            var gameplayInput = muteClicked ? InputState.Empty : input;
            _servingPhaseSystem.Update(Session, clampedDelta, gameplayInput, hitboxes, _random, _pendingSounds);
            if (Session.TimeRemaining <= 0)
            {
                TransitionToShop();
            }
            return;
        }

        if (State == GameState.Paused)
        {
            HandlePausedInput(input);
            return;
        }

        if (State == GameState.RecipeBook)
        {
            HandleRecipeBookInput(input);
            return;
        }

        if (State == GameState.Shop)
        {
            var hitboxes = _renderer.GetShopHitboxes();
            if (TryHandleMuteToggle(input, hitboxes))
            {
                return;
            }

            if (_shopPhaseSystem.Update(Session, input, hitboxes, _pendingSounds))
            {
                State = GameState.Playing;
            }
        }
    }

    private bool HandleServingHudInput(InputState input, IReadOnlyList<Hitbox> hitboxes, out bool muteClicked)
    {
        muteClicked = false;
        if (!input.JustPressed)
        {
            return false;
        }

        foreach (var hitbox in hitboxes)
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id == HitboxIds.PauseButton)
            {
                EnterServingOverlay(GameState.Paused);
                return true;
            }

            if (hitbox.Id == HitboxIds.RecipeBookButton)
            {
                EnterServingOverlay(GameState.RecipeBook);
                return true;
            }

            if (hitbox.Id == HitboxIds.MuteButton)
            {
                ToggleMute();
                muteClicked = true;
                return false;
            }
        }

        return false;
    }

    private void EnterServingOverlay(GameState overlayState)
    {
        Session.ServingInteraction.IsDragging = false;
        Session.ServingInteraction.PressedSlot = null;
        State = overlayState;
        _pendingSounds.Add(SoundEvent.Click);
    }

    private bool TryHandleMuteToggle(InputState input, IReadOnlyList<Hitbox> hitboxes)
    {
        if (!input.JustPressed)
        {
            return false;
        }

        foreach (var hitbox in hitboxes)
        {
            if (hitbox.Id == HitboxIds.MuteButton && hitbox.Contains(input.PointerX, input.PointerY))
            {
                ToggleMute();
                return true;
            }
        }

        return false;
    }

    private void ToggleMute()
    {
        Session.IsMuted = !Session.IsMuted;
        if (!Session.IsMuted)
        {
            _pendingSounds.Add(SoundEvent.Click);
        }
    }

    private void HandleRecipeBookInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetRecipeBookHitboxes())
        {
            if (hitbox.Id == HitboxIds.CloseRecipeBookButton && hitbox.Contains(input.PointerX, input.PointerY))
            {
                State = GameState.Playing;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }
        }
    }

    private void HandlePausedInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetPausedHitboxes())
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id == HitboxIds.ResumeButton)
            {
                State = GameState.Playing;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.BackToMenuButton)
            {
                Session.ServingInteraction.Reset();
                State = GameState.Menu;
                _pendingSounds.Add(SoundEvent.Click);
                return;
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
        var sounds = Session.IsMuted
            ? Array.Empty<SoundEvent>()
            : _pendingSounds.ToArray();
        _pendingSounds.Clear();
        return _renderer.Render(State, Session, _lastInput, sounds);
    }

    private static double ClampDeltaTime(double deltaTime) =>
        double.IsNaN(deltaTime) || double.IsInfinity(deltaTime)
            ? 0
            : Math.Clamp(deltaTime, 0, GameConstants.MaxDeltaTimeSeconds);
}

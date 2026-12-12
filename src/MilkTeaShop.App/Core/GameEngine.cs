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
    private readonly CashRegisterSystem _cashRegisterSystem;
    private readonly SaveSystem _saveSystem;
    private readonly List<SoundEvent> _pendingSounds = new();
    private InputState _lastInput = InputState.Empty;
    private GameState _tutorialReturnState = GameState.Playing;
    private GameState _musicReturnState = GameState.Playing;

    public GameEngine(IRandomSource random, IStorageAdapter storage)
    {
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _renderer = new CanvasRenderer();
        _servingPhaseSystem = new ServingPhaseSystem();
        _shopPhaseSystem = new ShopPhaseSystem();
        _cashRegisterSystem = new CashRegisterSystem();
        _saveSystem = new SaveSystem();
        RefreshSaveAvailability();
        HasSeenTutorial = _saveSystem.HasSeenTutorial(_storage);
    }

    public GameState State { get; private set; } = GameState.Menu;
    public GameSessionState Session { get; } = new();
    public bool HasValidSave { get; private set; }
    public bool HasSeenTutorial { get; private set; }

    private void RefreshSaveAvailability()
    {
        HasValidSave = _saveSystem.Load(_storage) is not null;
    }

    public void Update(double deltaTime, InputState input)
    {
        var clampedDelta = ClampDeltaTime(deltaTime);
        _lastInput = input;

        if (State == GameState.Menu)
        {
            HandleMenuInput(input);
            return;
        }

        if (State == GameState.Tutorial)
        {
            Session.TutorialVideo.Advance(clampedDelta);
            HandleTutorialInput(input);
            return;
        }

        if (State == GameState.MusicPlayer)
        {
            Session.ElapsedVisualTime += clampedDelta;
            HandleMusicPlayerInput(input);
            return;
        }

        if (State == GameState.CashRegister)
        {
            Session.ElapsedVisualTime += clampedDelta;
            var registerHitboxes = _renderer.GetCashRegisterHitboxes();
            if (_cashRegisterSystem.HandleInput(Session, input, registerHitboxes, _pendingSounds))
            {
                if (_servingPhaseSystem.SyncGuidedTutorial(Session))
                {
                    MarkTutorialCompleted();
                }

                State = GameState.Playing;
            }
            return;
        }

        if (State == GameState.Playing)
        {
            var hitboxes = _renderer.GetPlayingHitboxes(Session);
            if (HandleServingHudInput(input, hitboxes, out var hudActionConsumed))
            {
                return;
            }

            var gameplayInput = hudActionConsumed ? InputState.Empty : input;
            var guidedCompletedNow = _servingPhaseSystem.Update(Session, clampedDelta, gameplayInput, hitboxes, _random, _pendingSounds);
            if (guidedCompletedNow)
            {
                MarkTutorialCompleted();
            }

            if (Session.CashRegister.IsOpen)
            {
                State = GameState.CashRegister;
                return;
            }

            if (Session.Reputation <= 0 && !Session.GuidedTutorial.IsActive)
            {
                TransitionToGameOver();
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
            Session.ElapsedVisualTime += clampedDelta;
            var hitboxes = _renderer.GetShopHitboxes();
            if (TryHandleShopUtilityButtons(input, hitboxes))
            {
                return;
            }

            if (_shopPhaseSystem.Update(Session, input, hitboxes, _pendingSounds))
            {
                _saveSystem.Save(_storage, Session);
                HasValidSave = true;
                State = GameState.Playing;
            }
            return;
        }

        if (State == GameState.GameOver)
        {
            HandleGameOverInput(input);
        }
    }

    private void MarkTutorialCompleted()
    {
        if (!HasSeenTutorial)
        {
            HasSeenTutorial = true;
            _saveSystem.MarkTutorialSeen(_storage);
        }
    }

    private bool HandleServingHudInput(InputState input, IReadOnlyList<Hitbox> hitboxes, out bool hudActionConsumed)
    {
        hudActionConsumed = false;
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

            if (hitbox.Id == HitboxIds.CloseShopButton && Session.IsClosingTime)
            {
                TransitionToShop();
                return true;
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

            if (hitbox.Id == HitboxIds.HudMusicButton)
            {
                _musicReturnState = GameState.Playing;
                EnterServingOverlay(GameState.MusicPlayer);
                return true;
            }

            if (hitbox.Id == HitboxIds.HudTutorialButton)
            {
                _tutorialReturnState = GameState.Playing;
                Session.TutorialVideo.SelectScenario(0);
                EnterServingOverlay(GameState.Tutorial);
                return true;
            }

            if (hitbox.Id == HitboxIds.SkipGuidedTutorialButton && Session.GuidedTutorial.IsActive)
            {
                Session.GuidedTutorial.Finish();
                MarkTutorialCompleted();
                _pendingSounds.Add(SoundEvent.Click);
                return true;
            }

            if (hitbox.Id == HitboxIds.MuteButton)
            {
                ToggleMute();
                hudActionConsumed = true;
                return false;
            }
        }

        return false;
    }

    private void HandleMusicPlayerInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetMusicPlayerHitboxes())
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id == HitboxIds.CloseMusicPlayerButton)
            {
                State = _musicReturnState;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.MusicTogglePlayButton)
            {
                Session.IsMusicPlaying = !Session.IsMusicPlaying;
                _saveSystem.UpdateMusicSettings(_storage, Session.ActiveMusicTrackId, Session.IsMusicPlaying);
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (HitboxIds.TryParseSuffix(hitbox.Id, HitboxIds.MusicTrackPrefix, out var trackId)
                && LofiMusicCatalog.ContainsTrack(trackId))
            {
                Session.ActiveMusicTrackId = trackId;
                Session.IsMusicPlaying = true;
                _saveSystem.UpdateMusicSettings(_storage, Session.ActiveMusicTrackId, Session.IsMusicPlaying);
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }
        }
    }

    private void HandleTutorialInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetTutorialHitboxes())
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (HitboxIds.TryParseIndex(hitbox.Id, HitboxIds.TutorialScenarioPrefix, out var scenarioIndex))
            {
                Session.TutorialVideo.SelectScenario(scenarioIndex);
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.TutorialPlayPauseButton)
            {
                Session.TutorialVideo.IsPlaying = !Session.TutorialVideo.IsPlaying;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.TutorialReplayButton)
            {
                Session.TutorialVideo.Replay();
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.CloseTutorialButton)
            {
                State = _tutorialReturnState;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }
        }
    }

    private void EnterServingOverlay(GameState overlayState)
    {
        Session.ServingInteraction.IsDragging = false;
        Session.ServingInteraction.PressedSlot = null;
        State = overlayState;
        _pendingSounds.Add(SoundEvent.Click);
    }

    private bool TryHandleShopUtilityButtons(InputState input, IReadOnlyList<Hitbox> hitboxes)
    {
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

            if (hitbox.Id == HitboxIds.MuteButton)
            {
                ToggleMute();
                return true;
            }

            if (hitbox.Id == HitboxIds.HudMusicButton)
            {
                _musicReturnState = GameState.Shop;
                State = GameState.MusicPlayer;
                _pendingSounds.Add(SoundEvent.Click);
                return true;
            }
        }

        return false;
    }

    private void ToggleMute()
    {
        Session.IsMuted = !Session.IsMuted;
        _saveSystem.UpdateMuted(_storage, Session.IsMuted);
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
                RefreshSaveAvailability();
                State = GameState.Menu;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }
        }
    }

    private void TransitionToShop()
    {
        Session.TimeRemaining = 0;
        Session.ClearActiveSelections();
        State = GameState.Shop;
        _pendingSounds.Add(SoundEvent.DayComplete);
    }

    private void TransitionToGameOver()
    {
        Session.Reputation = 0;
        Session.ClearActiveSelections();
        State = GameState.GameOver;
    }

    private void HandleGameOverInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetGameOverHitboxes())
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id == HitboxIds.RetryDayButton)
            {
                var saved = _saveSystem.Load(_storage);
                if (saved is not null)
                {
                    _saveSystem.ApplyToSession(saved, Session);
                }
                else if (Session.Day <= GameConstants.InitialDay)
                {
                    Session.ResetNewRun();
                }
                else
                {
                    Session.Reputation = GameConstants.MaxReputation;
                    Session.ResetForDay();
                }

                State = GameState.Playing;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.RestartRunButton)
            {
                _saveSystem.Clear(_storage);
                HasValidSave = false;
                Session.ResetNewRun();
                State = GameState.Playing;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }
        }
    }

    private void HandleMenuInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetMenuHitboxes(HasValidSave))
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id == HitboxIds.MuteButton)
            {
                ToggleMute();
                return;
            }

            if (hitbox.Id == HitboxIds.ContinueButton && HasValidSave)
            {
                var saved = _saveSystem.Load(_storage);
                if (saved is not null)
                {
                    _saveSystem.ApplyToSession(saved, Session);
                    State = GameState.Playing;
                    _pendingSounds.Add(SoundEvent.Click);
                    return;
                }

                RefreshSaveAvailability();
                return;
            }

            if (hitbox.Id == HitboxIds.MenuTutorialButton)
            {
                _tutorialReturnState = GameState.Menu;
                Session.TutorialVideo.SelectScenario(0);
                State = GameState.Tutorial;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.NewGameButton)
            {
                Session.ResetNewRun();
                _saveSystem.Save(_storage, Session);
                HasValidSave = true;
                if (!HasSeenTutorial)
                {
                    _servingPhaseSystem.StartGuidedTutorial(Session);
                }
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
        return _renderer.Render(
            State,
            Session,
            _lastInput,
            sounds,
            HasValidSave,
            tutorialFromMenu: _tutorialReturnState == GameState.Menu,
            isFirstTimeTutorial: !HasSeenTutorial && _tutorialReturnState == GameState.Playing,
            musicFromShop: _musicReturnState == GameState.Shop);
    }

    private static double ClampDeltaTime(double deltaTime) =>
        double.IsNaN(deltaTime) || double.IsInfinity(deltaTime)
            ? 0
            : Math.Clamp(deltaTime, 0, GameConstants.MaxDeltaTimeSeconds);
}

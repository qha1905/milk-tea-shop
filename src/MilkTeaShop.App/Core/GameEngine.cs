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
    private GameState _feedbackReturnState = GameState.Playing;
    private double _midDayAutoSaveTimer;
    private ProgressSaveSnapshot? _lastSavedSnapshot;

    private readonly record struct ProgressSaveSnapshot(
        int Day,
        int Money,
        int Reputation,
        int CustomersServed,
        int OnlineOrdersCompleted,
        int ShopExpansionLevel,
        int DrinkSpeedUpgradeLevel,
        int SnackSpeedUpgradeLevel,
        int PatienceUpgradeLevel,
        int UnlockedMenuCount,
        bool IsClosingTime,
        bool IsInShop);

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
    public string? SaveSummaryText { get; private set; }
    public bool HasSeenTutorial { get; private set; }

    private void RefreshSaveAvailability()
    {
        SaveSummaryText = _saveSystem.GetLatestSaveSummary(_storage);
        HasValidSave = SaveSummaryText is not null;
    }

    /// <summary>
    /// Lưu tức thì tiến trình giữa ngày (đồng hồ, tiền, uy tín, cấp quán, trạng thái Shop) xuống bộ nhớ trình duyệt.
    /// </summary>
    public void SaveMidDayProgress()
    {
        if (!CanPersistMidDayProgress())
        {
            return;
        }

        var isInShop = State == GameState.Shop
            || (State == GameState.MusicPlayer && _musicReturnState == GameState.Shop)
            || (State == GameState.Feedback && _feedbackReturnState == GameState.Shop);
        _saveSystem.SaveMidDay(_storage, Session, isInShop);
        _lastSavedSnapshot = CaptureSnapshot(isInShop);
        _midDayAutoSaveTimer = 0;
        HasValidSave = true;
    }

    private bool CanPersistMidDayProgress()
    {
        if (Session.GuidedTutorial.IsActive || Session.Reputation <= 0)
        {
            return false;
        }

        return State is GameState.Playing
            or GameState.CashRegister
            or GameState.Paused
            or GameState.RecipeBook
            or GameState.Shop
            or GameState.MusicPlayer
            or GameState.Feedback
            || (State == GameState.Tutorial && _tutorialReturnState == GameState.Playing);
    }

    private ProgressSaveSnapshot CaptureSnapshot(bool isInShop) =>
        new(
            Session.Day,
            Session.Money,
            Session.Reputation,
            Session.CustomersServed,
            Session.OnlineOrdersCompleted,
            Session.ShopExpansionLevel,
            Session.DrinkSpeedUpgradeLevel,
            Session.SnackSpeedUpgradeLevel,
            Session.PatienceUpgradeLevel,
            Session.UnlockedMenuItemIds.Count,
            Session.IsClosingTime,
            isInShop);

    private void SyncMidDaySaveTracking(bool isInShop)
    {
        _lastSavedSnapshot = CaptureSnapshot(isInShop);
        _midDayAutoSaveTimer = 0;
    }

    private void SaveMidDayProgressIfDirty(bool isInShop, bool forcePeriodic = false)
    {
        if (!CanPersistMidDayProgress())
        {
            return;
        }

        var current = CaptureSnapshot(isInShop);
        if (forcePeriodic || _lastSavedSnapshot != current)
        {
            _saveSystem.SaveMidDay(_storage, Session, isInShop);
            _lastSavedSnapshot = current;
            _midDayAutoSaveTimer = 0;
            HasValidSave = true;
        }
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

        if (State == GameState.Feedback)
        {
            Session.ElapsedVisualTime += clampedDelta;
            HandleFeedbackInput(input);
            return;
        }

        if (State == GameState.CashRegister)
        {
            Session.ElapsedVisualTime += clampedDelta;
            if (!input.JustPressed)
            {
                return;
            }

            var registerHitboxes = _renderer.GetCashRegisterHitboxes();
            if (_cashRegisterSystem.HandleInput(Session, input, registerHitboxes, _pendingSounds))
            {
                if (_servingPhaseSystem.SyncGuidedTutorial(Session))
                {
                    MarkTutorialCompleted();
                }

                State = GameState.Playing;
                SaveMidDayProgressIfDirty(isInShop: false);
            }
            return;
        }

        if (State == GameState.Playing)
        {
            // Bỏ qua bước quét hitbox tốn CPU trên các frame không có thao tác chạm/nhả kéo
            var needsHitboxes = input.JustPressed
                || (input.JustReleased && Session.ServingInteraction.PressedSlot is not null);
            var hitboxes = needsHitboxes
                ? _renderer.GetPlayingHitboxes(Session)
                : Array.Empty<Hitbox>();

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
                return;
            }

            _midDayAutoSaveTimer += clampedDelta;
            SaveMidDayProgressIfDirty(
                isInShop: false,
                forcePeriodic: _midDayAutoSaveTimer >= GameConstants.MidDayAutoSaveIntervalSeconds);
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
            if (!input.JustPressed)
            {
                return;
            }

            var hitboxes = _renderer.GetShopHitboxes();
            if (TryHandleShopUtilityButtons(input, hitboxes))
            {
                return;
            }

            if (_shopPhaseSystem.Update(Session, input, hitboxes, _pendingSounds))
            {
                _saveSystem.ClearMidDay(_storage);
                _saveSystem.Save(_storage, Session);
                HasValidSave = true;
                State = GameState.Playing;
                SyncMidDaySaveTracking(isInShop: false);
                return;
            }

            SaveMidDayProgressIfDirty(isInShop: true);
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

            if (hitbox.Id == HitboxIds.HudFeedbackButton)
            {
                _feedbackReturnState = GameState.Playing;
                Session.UnreadFeedbackCount = 0;
                Session.FeedbackScrollOffset = 0;
                EnterServingOverlay(GameState.Feedback);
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

    private void HandleFeedbackInput(InputState input)
    {
        if (!input.JustPressed)
        {
            return;
        }

        foreach (var hitbox in _renderer.GetFeedbackHitboxes())
        {
            if (!hitbox.Contains(input.PointerX, input.PointerY))
            {
                continue;
            }

            if (hitbox.Id == HitboxIds.CloseFeedbackButton)
            {
                State = _feedbackReturnState;
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.FeedbackScrollUpButton)
            {
                Session.FeedbackScrollOffset = Math.Max(0, Session.FeedbackScrollOffset - 1);
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.FeedbackScrollDownButton)
            {
                var maxOffset = Math.Max(0, Session.CustomerFeedbacks.Count - 4);
                Session.FeedbackScrollOffset = Math.Min(maxOffset, Session.FeedbackScrollOffset + 1);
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

            if (hitbox.Id == HitboxIds.HudFeedbackButton)
            {
                _feedbackReturnState = GameState.Shop;
                Session.UnreadFeedbackCount = 0;
                Session.FeedbackScrollOffset = 0;
                State = GameState.Feedback;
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
                SaveMidDayProgress();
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
        SaveMidDayProgress();
        _pendingSounds.Add(SoundEvent.DayComplete);
    }

    private void TransitionToGameOver()
    {
        Session.Reputation = 0;
        Session.ClearActiveSelections();
        _saveSystem.ClearMidDay(_storage);
        _lastSavedSnapshot = null;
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
                _saveSystem.ClearMidDay(_storage);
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
                SyncMidDaySaveTracking(isInShop: false);
                _pendingSounds.Add(SoundEvent.Click);
                return;
            }

            if (hitbox.Id == HitboxIds.RestartRunButton)
            {
                _saveSystem.Clear(_storage);
                HasValidSave = false;
                SaveSummaryText = null;
                Session.ResetNewRun();
                State = GameState.Playing;
                SyncMidDaySaveTracking(isInShop: false);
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
                var midDay = _saveSystem.LoadMidDay(_storage);
                if (midDay is not null)
                {
                    _saveSystem.ApplyMidDayToSession(midDay, Session);
                    State = midDay.IsInShop ? GameState.Shop : GameState.Playing;
                    SyncMidDaySaveTracking(isInShop: midDay.IsInShop);
                    _pendingSounds.Add(SoundEvent.Click);
                    return;
                }

                var saved = _saveSystem.Load(_storage);
                if (saved is not null)
                {
                    _saveSystem.ApplyToSession(saved, Session);
                    State = GameState.Playing;
                    SyncMidDaySaveTracking(isInShop: false);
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
                _saveSystem.ClearMidDay(_storage);
                Session.ResetNewRun();
                _saveSystem.Save(_storage, Session);
                RefreshSaveAvailability();
                if (!HasSeenTutorial)
                {
                    _servingPhaseSystem.StartGuidedTutorial(Session);
                }
                State = GameState.Playing;
                SyncMidDaySaveTracking(isInShop: false);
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
            musicFromShop: _musicReturnState == GameState.Shop,
            saveSummaryText: SaveSummaryText,
            feedbackFromShop: _feedbackReturnState == GameState.Shop);
    }

    private static double ClampDeltaTime(double deltaTime) =>
        double.IsNaN(deltaTime) || double.IsInfinity(deltaTime)
            ? 0
            : Math.Clamp(deltaTime, 0, GameConstants.MaxDeltaTimeSeconds);
}

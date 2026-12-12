using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.Tests;

public class GameEngineTests
{
    private sealed class FakeRandomSource : IRandomSource
    {
        public double NextDouble() => 0.5;
        public int NextInt(int minInclusive, int maxExclusive) => minInclusive;
    }

    private sealed class InMemoryStorageAdapter : IStorageAdapter
    {
        private readonly Dictionary<string, string> _store = new();

        public string? Load(string key) => _store.TryGetValue(key, out var value) ? value : null;
        public void Save(string key, string value) => _store[key] = value;
        public void Remove(string key) => _store.Remove(key);
    }

    private static GameEngine CreateEngine() =>
        new(new FakeRandomSource(), new InMemoryStorageAdapter());

    [Fact]
    public void InitialState_IsMenu_AndRenderProducesMenuWithNewGameButton()
    {
        var engine = CreateEngine();

        Assert.Equal(GameState.Menu, engine.State);

        var batch = engine.Render();

        Assert.NotEmpty(batch.Commands);
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Tiệm Chill Nhà Mình");
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chơi mới");
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.MuteButton);

        // Vừa vào game là nhạc Lofi không lời mặc định và có thể tắt/bật âm ngay từ màn hình Menu
        Assert.Equal(LofiMusicCatalog.MilkTeaAfternoonId, engine.Session.ActiveMusicTrackId);
        Assert.False(LofiMusicCatalog.GetTrack(engine.Session.ActiveMusicTrackId).HasVocals);
        Assert.False(engine.Session.IsMuted);

        var muteBox = Assert.Single(batch.Hitboxes, h => h.Id == HitboxIds.MuteButton);
        engine.Update(0.016, new InputState(muteBox.X + muteBox.Width / 2, muteBox.Y + muteBox.Height / 2, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(muteBox.X + muteBox.Width / 2, muteBox.Y + muteBox.Height / 2, IsPointerDown: false, JustPressed: false, JustReleased: true));
        Assert.True(engine.Session.IsMuted);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Âm: Tắt");
    }

    [Fact]
    public void ClickingOutsideNewGameButton_RemainsInMenu()
    {
        var engine = CreateEngine();

        engine.Update(0.016, new InputState(10, 10, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(10, 10, IsPointerDown: false, JustPressed: false, JustReleased: true));

        Assert.Equal(GameState.Menu, engine.State);
    }

    private static void SkipGuidedTutorialIfActive(GameEngine engine)
    {
        if (!engine.Session.GuidedTutorial.IsActive)
        {
            return;
        }

        var skipBox = Assert.Single(engine.Render().Hitboxes, h => h.Id == HitboxIds.SkipGuidedTutorialButton);
        engine.Update(0.016, new InputState(skipBox.X + 10, skipBox.Y + 10, true, true, false));
    }

    [Fact]
    public void ClickingNewGameButton_EntersPlayingWithGuidedTutorialFirstTime_AndInitializesHud()
    {
        var engine = CreateEngine();
        var menuBatch = engine.Render();
        var newGameBox = Assert.Single(menuBatch.Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        var clickX = newGameBox.X + newGameBox.Width / 2;
        var clickY = newGameBox.Y + newGameBox.Height / 2;

        engine.Update(0.016, new InputState(clickX, clickY, IsPointerDown: true, JustPressed: true, JustReleased: false));

        Assert.Equal(GameState.Playing, engine.State);
        Assert.True(engine.Session.GuidedTutorial.IsActive);
        Assert.False(engine.HasSeenTutorial);
        Assert.Equal(1, engine.Session.Day);
        Assert.Equal(180.0, engine.Session.TimeRemaining, precision: 2);
        Assert.Equal(0, engine.Session.Money);
        Assert.Equal(5, engine.Session.Reputation);
        Assert.Equal(5, engine.Session.MaxReputation);

        var playingBatch = engine.Render();
        Assert.Contains(SoundEvent.Click, playingBatch.SoundEvents);
        Assert.Contains(playingBatch.Hitboxes, h => h.Id == HitboxIds.SkipGuidedTutorialButton);
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Ngày 1");
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cấp 1");
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "08:00");
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "0đ");
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "5/5");
        Assert.Equal(5, playingBatch.Commands.Count(c => c.Kind == RenderCommandKind.Heart));

        SkipGuidedTutorialIfActive(engine);
        Assert.False(engine.Session.GuidedTutorial.IsActive);
        Assert.True(engine.HasSeenTutorial);
    }

    [Fact]
    public void Update_InMenu_DoesNotDecrementTimer()
    {
        var engine = CreateEngine();

        for (var i = 0; i < 10; i++)
        {
            engine.Update(0.05, InputState.Empty);
        }

        Assert.Equal(GameState.Menu, engine.State);
        Assert.Equal(180.0, engine.Session.TimeRemaining, precision: 2);
    }

    [Fact]
    public void Update_InPlaying_CountsDownEvenlyAndClampsDeltaTimeAndZero()
    {
        var engine = CreateEngine();
        var newGameBox = Assert.Single(engine.Render().Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        engine.Update(0.016, new InputState(newGameBox.X + 10, newGameBox.Y + 10, true, true, false));
        SkipGuidedTutorialIfActive(engine);

        // 15 frames * 0.1s = 1.5s trôi qua -> 178.5s còn lại
        for (var i = 0; i < 15; i++)
        {
            engine.Update(0.1, InputState.Empty);
        }

        Assert.Equal(178.5, engine.Session.TimeRemaining, precision: 2);
        var midBatch = engine.Render();
        Assert.Contains(midBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == DayTimeClock.FormatClock(178.5));

        // Tab switch deltaTime lớn (5.0s) phải bị kẹp tối đa 0.1s
        engine.Update(5.0, InputState.Empty);
        Assert.Equal(178.4, engine.Session.TimeRemaining, precision: 2);

        // Giữa ngày (còn 90s / 180s) -> 14:30
        engine.Session.TimeRemaining = 90.0;
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "14:30");

        // Chạy hết thời gian cuối ngày -> kẹp ở 0s (21:00) và hiển thị nút Đóng quán
        engine.Session.TimeRemaining = 0.5;
        for (var i = 0; i < 10; i++)
        {
            engine.Update(0.1, InputState.Empty);
        }

        Assert.Equal(0.0, engine.Session.TimeRemaining, precision: 2);
        var endBatch = engine.Render();
        Assert.Contains(endBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "21:00");
        Assert.Contains(endBatch.Hitboxes, h => h.Id == HitboxIds.CloseShopButton);
    }
}

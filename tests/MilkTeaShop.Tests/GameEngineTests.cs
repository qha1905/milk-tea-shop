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
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Quán Trà Sữa"));
        Assert.Contains(batch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Chơi mới");
        Assert.Contains(batch.Hitboxes, h => h.Id == HitboxIds.NewGameButton);
    }

    [Fact]
    public void ClickingOutsideNewGameButton_RemainsInMenu()
    {
        var engine = CreateEngine();

        engine.Update(0.016, new InputState(10, 10, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(10, 10, IsPointerDown: false, JustPressed: false, JustReleased: true));

        Assert.Equal(GameState.Menu, engine.State);
    }

    private static void DismissTutorial(GameEngine engine)
    {
        if (engine.State != GameState.Tutorial)
        {
            return;
        }

        var closeBox = Assert.Single(engine.Render().Hitboxes, h => h.Id == HitboxIds.CloseTutorialButton);
        engine.Update(0.016, new InputState(closeBox.X + 10, closeBox.Y + 10, true, true, false));
    }

    [Fact]
    public void ClickingNewGameButton_ShowsTutorialFirstTime_ThenTransitionsToPlayingWithHud()
    {
        var engine = CreateEngine();
        var menuBatch = engine.Render();
        var newGameBox = Assert.Single(menuBatch.Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        var clickX = newGameBox.X + newGameBox.Width / 2;
        var clickY = newGameBox.Y + newGameBox.Height / 2;

        engine.Update(0.016, new InputState(clickX, clickY, IsPointerDown: true, JustPressed: true, JustReleased: false));

        Assert.Equal(GameState.Tutorial, engine.State);
        Assert.False(engine.HasSeenTutorial);
        var tutorialBatch = engine.Render();
        Assert.Contains(SoundEvent.Click, tutorialBatch.SoundEvents);
        Assert.Contains(tutorialBatch.Hitboxes, h => h.Id == HitboxIds.CloseTutorialButton);

        DismissTutorial(engine);

        Assert.Equal(GameState.Playing, engine.State);
        Assert.True(engine.HasSeenTutorial);
        Assert.Equal(1, engine.Session.Day);
        Assert.Equal(90.0, engine.Session.TimeRemaining, precision: 2);
        Assert.Equal(0, engine.Session.Money);
        Assert.Equal(5, engine.Session.Reputation);
        Assert.Equal(5, engine.Session.MaxReputation);

        var playingBatch = engine.Render();
        Assert.Contains(SoundEvent.Click, playingBatch.SoundEvents);
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Ngày 1");
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "90s");
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "$0");
        Assert.Contains(playingBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "5/5");
        Assert.Equal(5, playingBatch.Commands.Count(c => c.Kind == RenderCommandKind.Heart));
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
        Assert.Equal(90.0, engine.Session.TimeRemaining, precision: 2);
    }

    [Fact]
    public void Update_InPlaying_CountsDownEvenlyAndClampsDeltaTimeAndZero()
    {
        var engine = CreateEngine();
        var newGameBox = Assert.Single(engine.Render().Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        engine.Update(0.016, new InputState(newGameBox.X + 10, newGameBox.Y + 10, true, true, false));
        DismissTutorial(engine);

        // 15 frames * 0.1s = 1.5s trôi qua -> 88.5s còn lại (HUD hiển thị 89s)
        for (var i = 0; i < 15; i++)
        {
            engine.Update(0.1, InputState.Empty);
        }

        Assert.Equal(88.5, engine.Session.TimeRemaining, precision: 2);
        var midBatch = engine.Render();
        Assert.Contains(midBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "89s");

        // Tab switch deltaTime lớn (5.0s) phải bị kẹp tối đa 0.1s
        engine.Update(5.0, InputState.Empty);
        Assert.Equal(88.4, engine.Session.TimeRemaining, precision: 2);

        // Chạy vượt quá thời gian còn lại cuối ca (tránh AFK 67.5s kích hoạt GameOver do hết Patience) -> kẹp ở 0s
        engine.Session.TimeRemaining = 0.5;
        for (var i = 0; i < 10; i++)
        {
            engine.Update(0.1, InputState.Empty);
        }

        Assert.Equal(0.0, engine.Session.TimeRemaining, precision: 2);
        var endBatch = engine.Render();
        Assert.Contains(endBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "0s");
    }
}

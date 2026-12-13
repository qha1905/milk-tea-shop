using MilkTeaShop.App.Core;
using MilkTeaShop.App.Models;

namespace MilkTeaShop.Tests;

public class HudOverlaysAndAudioTests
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

    private static GameEngine CreateStartedEngine()
    {
        var storage = new InMemoryStorageAdapter();
        storage.Save(GameConstants.TutorialSeenStorageKey, "1");
        var engine = new GameEngine(new FakeRandomSource(), storage);
        var newGameBox = Assert.Single(engine.Render().Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        engine.Update(0.016, new InputState(newGameBox.X + 10, newGameBox.Y + 10, true, true, false));
        engine.Render();
        return engine;
    }

    private static void AdvanceSeconds(GameEngine engine, double seconds, double step = 0.1)
    {
        var remaining = seconds;
        while (remaining > 1e-9)
        {
            var dt = Math.Min(step, remaining);
            engine.Update(dt, InputState.Empty);
            remaining -= dt;
        }
    }

    private static void ClickHitbox(GameEngine engine, string hitboxId)
    {
        var batch = engine.Render();
        var box = Assert.Single(batch.Hitboxes, h => h.Id == hitboxId);
        var x = box.X + box.Width / 2;
        var y = box.Y + box.Height / 2;
        engine.Update(0.016, new InputState(x, y, IsPointerDown: true, JustPressed: true, JustReleased: false));
        engine.Update(0.016, new InputState(x, y, IsPointerDown: false, JustPressed: false, JustReleased: true));
    }

    [Fact]
    public void ServingHud_ExposesNonOverlappingUtilityButtons_AndPauseFreezesAllGameplayAndSupportsResumeOrMenu()
    {
        var engine = CreateStartedEngine();
        var batch = engine.Render();

        var musicBox = Assert.Single(batch.Hitboxes, h => h.Id == HitboxIds.HudMusicButton);
        var feedbackBox = Assert.Single(batch.Hitboxes, h => h.Id == HitboxIds.HudFeedbackButton);
        var tutorialBox = Assert.Single(batch.Hitboxes, h => h.Id == HitboxIds.HudTutorialButton);
        var recipeBookBox = Assert.Single(batch.Hitboxes, h => h.Id == HitboxIds.RecipeBookButton);
        var muteBox = Assert.Single(batch.Hitboxes, h => h.Id == HitboxIds.MuteButton);
        var pauseBox = Assert.Single(batch.Hitboxes, h => h.Id == HitboxIds.PauseButton);

        // Nằm trên thanh HUD (y <= 64), bên phải vùng Reputation (x <= 566) và không chồng lấn nhau
        Hitbox[] hudButtons = [musicBox, feedbackBox, tutorialBox, recipeBookBox, muteBox, pauseBox];
        foreach (var box in hudButtons)
        {
            Assert.True(box.X > 566);
            Assert.True(box.X + box.Width <= GameConstants.LogicalWidth);
            Assert.True(box.Y >= 0 && box.Y + box.Height <= 64);
        }
        Assert.True(musicBox.X + musicBox.Width < feedbackBox.X);
        Assert.True(feedbackBox.X + feedbackBox.Width < tutorialBox.X);
        Assert.True(tutorialBox.X + tutorialBox.Width < recipeBookBox.X);
        Assert.True(recipeBookBox.X + recipeBookBox.Width < muteBox.X);
        Assert.True(muteBox.X + muteBox.Width < pauseBox.X);

        // Sinh 1 khách, bấm Xác nhận đơn để khách ra bàn ngồi rồi khởi động đồng thời máy pha trà, bếp chiên, quầy trộn
        AdvanceSeconds(engine, 1.6);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        AdvanceSeconds(engine, 0.8);

        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackMixedRicePaperId));
        AdvanceSeconds(engine, 0.5);

        var timeBeforePause = engine.Session.TimeRemaining;
        var patienceBeforePause = customer.Patience;
        var spawnTimerBeforePause = engine.Session.CustomerSpawnTimer;
        var brewElapsedBeforePause = engine.Session.DrinkStation.BrewElapsed;
        var fryerElapsedBeforePause = engine.Session.SnackStation.Fryer.CookElapsed;
        var mixerElapsedBeforePause = engine.Session.SnackStation.Mixer.CookElapsed;

        // Mở Pause
        ClickHitbox(engine, HitboxIds.PauseButton);
        Assert.Equal(GameState.Paused, engine.State);

        var pauseBatch = engine.Render();
        Assert.Contains(SoundEvent.Click, pauseBatch.SoundEvents);
        Assert.Contains(pauseBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text != null && c.Text.Contains("Tạm dừng"));
        Assert.Contains(pauseBatch.Hitboxes, h => h.Id == HitboxIds.ResumeButton);
        Assert.Contains(pauseBatch.Hitboxes, h => h.Id == HitboxIds.BackToMenuButton);

        // Giả lập trôi qua 10 giây khi đang Pause -> toàn bộ đồng hồ và tiến độ đóng băng
        AdvanceSeconds(engine, 10.0);
        Assert.Equal(GameState.Paused, engine.State);
        Assert.Equal(timeBeforePause, engine.Session.TimeRemaining, precision: 5);
        Assert.Equal(patienceBeforePause, customer.Patience, precision: 5);
        Assert.Equal(spawnTimerBeforePause, engine.Session.CustomerSpawnTimer, precision: 5);
        Assert.Equal(brewElapsedBeforePause, engine.Session.DrinkStation.BrewElapsed, precision: 5);
        Assert.Equal(fryerElapsedBeforePause, engine.Session.SnackStation.Fryer.CookElapsed, precision: 5);
        Assert.Equal(mixerElapsedBeforePause, engine.Session.SnackStation.Mixer.CookElapsed, precision: 5);
        Assert.Equal(1, engine.Session.CustomerSlots.Count(c => c != null));

        // Chọn Tiếp tục -> khôi phục trạng thái Playing và chạy tiếp bình thường
        ClickHitbox(engine, HitboxIds.ResumeButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);

        AdvanceSeconds(engine, 0.5);
        Assert.True(engine.Session.TimeRemaining < timeBeforePause);
        Assert.True(customer.Patience < patienceBeforePause);
        Assert.True(engine.Session.DrinkStation.BrewElapsed > brewElapsedBeforePause);
        Assert.True(engine.Session.SnackStation.Fryer.CookElapsed > fryerElapsedBeforePause);
        Assert.True(engine.Session.SnackStation.Mixer.CookElapsed > mixerElapsedBeforePause);

        // Mở Pause lần nữa và chọn Về Menu
        ClickHitbox(engine, HitboxIds.PauseButton);
        Assert.Equal(GameState.Paused, engine.State);
        ClickHitbox(engine, HitboxIds.BackToMenuButton);
        Assert.Equal(GameState.Menu, engine.State);
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);
    }

    [Fact]
    public void RecipeBook_PausesTime_ShowsOnlyUnlockedDrinkRecipes_AndReflectsShopUnlock()
    {
        var engine = CreateStartedEngine();

        AdvanceSeconds(engine, 1.6);
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        ClickHitbox(engine, HitboxIds.ConfirmOrderButton);
        AdvanceSeconds(engine, 0.8);

        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        AdvanceSeconds(engine, 0.4);

        var timeBefore = engine.Session.TimeRemaining;
        var patienceBefore = customer.Patience;
        var brewBefore = engine.Session.DrinkStation.BrewElapsed;
        var fryerBefore = engine.Session.SnackStation.Fryer.CookElapsed;

        // Mở Recipe Book
        ClickHitbox(engine, HitboxIds.RecipeBookButton);
        Assert.Equal(GameState.RecipeBook, engine.State);

        var recipeBatch = engine.Render();
        Assert.Contains(SoundEvent.Click, recipeBatch.SoundEvents);
        Assert.Contains(recipeBatch.Hitboxes, h => h.Id == HitboxIds.CloseRecipeBookButton);

        // Hiển thị đúng 2 món đồ uống mở sẵn kèm nguyên liệu và giá bán VND, chưa có Matcha Kem Cheese
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà sữa trân châu");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "20.000đ");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà Đen");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Sữa Tươi");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trân Châu");

        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà đào cam sả");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "22.000đ");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Trà Đào");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Cam Sả");
        Assert.Contains(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Đào Miếng");

        Assert.DoesNotContain(recipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Matcha Kem Cheese");

        // Thời gian đóng băng trong lúc xem Recipe Book
        AdvanceSeconds(engine, 5.0);
        Assert.Equal(GameState.RecipeBook, engine.State);
        Assert.Equal(timeBefore, engine.Session.TimeRemaining, precision: 5);
        Assert.Equal(patienceBefore, customer.Patience, precision: 5);
        Assert.Equal(brewBefore, engine.Session.DrinkStation.BrewElapsed, precision: 5);
        Assert.Equal(fryerBefore, engine.Session.SnackStation.Fryer.CookElapsed, precision: 5);

        // Đóng modal -> tiếp tục chơi bình thường
        ClickHitbox(engine, HitboxIds.CloseRecipeBookButton);
        Assert.Equal(GameState.Playing, engine.State);
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);

        AdvanceSeconds(engine, 0.5);
        Assert.True(engine.Session.TimeRemaining < timeBefore);
        Assert.True(customer.Patience < patienceBefore);
        Assert.True(engine.Session.DrinkStation.BrewElapsed > brewBefore);

        // Kết thúc ngày (21:00 -> bấm Đóng quán), mở khóa Matcha Kem Cheese trong Shop rồi mở quán Ngày 2
        engine.Session.Money = 200_000;
        engine.Session.TimeRemaining = 0.1;
        AdvanceSeconds(engine, 0.1);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);

        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.UnlockMatchaId));
        ClickHitbox(engine, HitboxIds.NextDayButton);
        Assert.Equal(GameState.Playing, engine.State);

        // Mở lại Recipe Book -> tự động hiển thị thêm Matcha Kem Cheese
        ClickHitbox(engine, HitboxIds.RecipeBookButton);
        var unlockedRecipeBatch = engine.Render();
        Assert.Contains(unlockedRecipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Matcha Kem Cheese");
        Assert.Contains(unlockedRecipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "32.000đ");
        Assert.Contains(unlockedRecipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Matcha");
        Assert.Contains(unlockedRecipeBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Kem Cheese");
    }

    [Fact]
    public void MuteButton_TogglesIsMuted_UpdatesHudLabel_AndSuppressesAllSoundEventsInBatch()
    {
        var engine = CreateStartedEngine();
        Assert.False(engine.Session.IsMuted);
        Assert.Contains(engine.Render().Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Âm: Bật");

        // Bấm Mute -> IsMuted = true, nhãn đổi thành Âm: Tắt, và SoundEvents rỗng
        ClickHitbox(engine, HitboxIds.MuteButton);
        Assert.True(engine.Session.IsMuted);

        var mutedBatch = engine.Render();
        Assert.Empty(mutedBatch.SoundEvents);
        Assert.Contains(mutedBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Âm: Tắt");

        // Khi đang Mute: chọn nguyên liệu, pha sai, pha đúng xong món, hết ngày -> không có sound event nào được phát
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton); // sai công thức
        Assert.Empty(engine.Render().SoundEvents);

        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        AdvanceSeconds(engine, 2.3);
        Assert.Empty(engine.Render().SoundEvents);

        engine.Session.TimeRemaining = 0.1;
        AdvanceSeconds(engine, 0.1);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);
        Assert.Empty(engine.Render().SoundEvents);

        // Bấm Mute lại ngay trong Shop -> bật lại âm thanh và phát Click
        ClickHitbox(engine, HitboxIds.MuteButton);
        Assert.False(engine.Session.IsMuted);
        var unmutedBatch = engine.Render();
        Assert.Contains(SoundEvent.Click, unmutedBatch.SoundEvents);
        Assert.Contains(unmutedBatch.Commands, c => c.Kind == RenderCommandKind.Text && c.Text == "Âm: Bật");
    }

    [Fact]
    public void AllFiveSoundEvents_AreEmittedInCorrectGameplayContexts_WhenUnmuted()
    {
        var engine = new GameEngine(new FakeRandomSource(), new InMemoryStorageAdapter());
        var newGameBox = Assert.Single(engine.Render().Hitboxes, h => h.Id == HitboxIds.NewGameButton);
        engine.Update(0.016, new InputState(newGameBox.X + 10, newGameBox.Y + 10, true, true, false));
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);
        ClickHitbox(engine, HitboxIds.SkipGuidedTutorialButton);
        engine.Render();

        // 1. Click & CustomerAngry khi sai công thức
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngBlackTeaId));
        Assert.Contains(SoundEvent.Click, engine.Render().SoundEvents);
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        Assert.Contains(SoundEvent.CustomerAngry, engine.Render().SoundEvents);

        // 2. ItemReady khi pha trà xong & nấu ăn vặt xong
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngFreshMilkId));
        ClickHitbox(engine, HitboxIds.Ingredient(MenuCatalog.IngPearlId));
        ClickHitbox(engine, HitboxIds.BrewDrinkButton);
        engine.Render();
        AdvanceSeconds(engine, 2.3);
        Assert.Contains(SoundEvent.ItemReady, engine.Render().SoundEvents);

        ClickHitbox(engine, HitboxIds.SnackButton(MenuCatalog.SnackFriedFishBallsId));
        engine.Render();
        AdvanceSeconds(engine, 3.1);
        Assert.Contains(SoundEvent.ItemReady, engine.Render().SoundEvents);

        // 3. ServeSuccess khi giao trọn đơn và thu tiền/thối tiền cho khách
        var customer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        ClickHitbox(engine, HitboxIds.DrinkCounterSlot(0));
        engine.Render();
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        Assert.Equal(CustomerPhase.WaitingToPay, customer.Phase);
        ClickHitbox(engine, HitboxIds.CustomerSlot(customer.SlotIndex));
        if (engine.State == GameState.CashRegister)
        {
            var remaining = engine.Session.CashRegister.ChangeDue;
            foreach (var denom in new[] { 20_000, 10_000, 5_000, 2_000, 1_000 })
            {
                while (remaining >= denom)
                {
                    ClickHitbox(engine, HitboxIds.CashBill(denom));
                    remaining -= denom;
                }
            }

            ClickHitbox(engine, HitboxIds.ConfirmChangeButton);
        }
        Assert.Contains(SoundEvent.ServeSuccess, engine.Render().SoundEvents);

        // 4. CustomerAngry khi giao sai món hoặc khách hết kiên nhẫn
        AdvanceSeconds(engine, 9.0);
        var nextCustomer = Assert.Single(engine.Session.CustomerSlots, c => c != null)!;
        ClickHitbox(engine, HitboxIds.WarmingTraySlot(0));
        engine.Render();
        ClickHitbox(engine, HitboxIds.CustomerSlot(nextCustomer.SlotIndex));
        Assert.Contains(SoundEvent.CustomerAngry, engine.Render().SoundEvents);

        // 5. DayComplete khi bấm Đóng quán lúc 21:00 và khi mua nâng cấp trong Shop
        engine.Session.TimeRemaining = 0.1;
        AdvanceSeconds(engine, 0.1);
        ClickHitbox(engine, HitboxIds.CloseShopButton);
        Assert.Equal(GameState.Shop, engine.State);
        Assert.Contains(SoundEvent.DayComplete, engine.Render().SoundEvents);

        engine.Session.Money = 100_000;
        ClickHitbox(engine, HitboxIds.UpgradeButton(UpgradeCatalog.DrinkSpeedId));
        Assert.Contains(SoundEvent.DayComplete, engine.Render().SoundEvents);
    }
}

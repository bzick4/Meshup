using System.Linq;
using TMPro;
using UnityEngine;

namespace GenreMashup.Core
{
    public abstract class GameScreen : ScreenView
    {
        protected MinigameDefinition Game { get; private set; }
        protected LevelDefinition Level { get; private set; }
        protected MinigameProgress Progress { get; private set; }
        protected RectTransform World { get; private set; }
        protected RectTransform Mechanics { get; private set; }
        protected TMP_Text Status { get; private set; }
        protected TMP_Text TrialStatus { get; private set; }
        protected abstract IMinigameSession Session { get; }
        private readonly AdaptiveLayoutController _layout = new();

        protected override void Start()
        {
            var scene = gameObject.scene.name;
            Game = System.Array.Find(App.Catalog.Games, item => item.Scene == scene);
            if (Game == null || !Game.Available) { App.Menu(false); return; }
            var index = App.Game == Game ? App.LevelIndex : 0;
            if (App.Game != Game) App.Select(Game);
            Level = Game.Levels[index];
            Progress = App.Save.LoadProgress(Game.Id);
            Progress.Attempts++;
            App.Save.Save(Game.Id, Progress);
            var bar = Ui.Fill(Safe, "Панель состояния", Ui.Panel).rectTransform;
            Ui.Place(bar, .012f, .915f, .988f, .99f);
            Status = Ui.Text(bar, "", 43, Ui.Paper, TextAlignmentOptions.MidlineLeft);
            bool hasTrial = !string.IsNullOrEmpty(Level.TrialGoal);
            Ui.Place(Status.rectTransform, .023f, hasTrial ? .43f : 0, .80f, 1);
            if (hasTrial)
            {
                TrialStatus = Ui.Text(bar, Level.TrialGoal, 26, Ui.Muted, TextAlignmentOptions.MidlineLeft);
                Ui.Place(TrialStatus.rectTransform, .023f, 0, .80f, .43f);
            }
            Ui.ButtonAt(bar, "Пауза", Pause, .81f, .08f, .995f, .92f, Ui.Gold);
            var content = Ui.Rect(Safe, "Игровые области");
            Ui.Place(content, .009f, .008f, .991f, .908f);
            Mechanics = Ui.Fill(content, "MechanicsContainer", Ui.Panel).rectTransform;
            World = Ui.Fill(content, "WorldContainer", Ui.Panel).rectTransform;
            Events.sendNavigationEvents = false;
            BuildGame();
            base.Start();
        }

        protected abstract void BuildGame();

        protected override void OnLayout()
        {
            if (Mechanics != null) _layout.Apply(Mechanics, World, Portrait, App.Settings.Layout, Game.Layout);
        }

        protected void Pause()
        {
            if (Session == null || Session.Result != RunResult.Playing) return;
            Session.Paused = true;
            Events.sendNavigationEvents = true;
            var card = Modal("Пауза");
            Ui.ButtonAt(card, "Продолжить", Resume, .13f, .66f, .87f, .81f, Ui.Gold);
            Ui.ButtonAt(card, "Перезапустить уровень", Restart, .13f, .51f, .87f, .64f);
            Ui.ButtonAt(card, "Настройки", () => Settings(Pause, Game.Layout), .13f, .36f, .87f, .49f);
            Ui.ButtonAt(card, "Меню мини-игры", () => App.Menu(true), .13f, .21f, .87f, .34f);
            Ui.ButtonAt(card, "Главное меню", () => App.Menu(false), .13f, .06f, .87f, .19f);
        }

        protected void TogglePause()
        {
            if (Session == null || Session.Result != RunResult.Playing) return;
            if (Session.Paused && Overlay != null && Overlay.Find("Настройки") != null) Pause();
            else if (Session.Paused) Resume();
            else Pause();
        }

        private void Resume()
        {
            Session.Paused = false;
            Events.sendNavigationEvents = false;
            Events.SetSelectedGameObject(null);
            CloseOverlay();
        }

        private void Restart() => App.Play(Game, App.LevelIndex);

        protected void ShowResult(int score, int stars, string reason, string retryTip, bool trialReached = false)
        {
            Events.sendNavigationEvents = true;
            bool won = Session.Result == RunResult.Victory;
            bool unlockedStyle = won && Progress.Award(Level, stars, score, trialReached);
            App.Save.Save(Game.Id, Progress);
            bool campaignWon = won && Game.Levels.Length > 1 && Game.Levels.All(item => Progress.Record(item.Id) != null)
                && App.LevelIndex == Game.Levels.Length - 1;
            var card = Modal(campaignWon ? "Кампания завершена" : won ? "Победа" : "Поражение");
            int trialBonus = Level.TrialBonus(won && trialReached);
            var body = won
                ? $"{Level.Title}\nЗвёзды: {stars}/3   ·   Счёт: {score}\nНаграда: {Game.Currency} +{Level.Reward + trialBonus}"
                : $"{reason}\nСчёт: {score}";
            if (trialBonus > 0)
                body += $"\nБонус испытания: +{trialBonus} (+{LevelDefinition.TrialBonusPercent}%)";
            if (won && !string.IsNullOrEmpty(Level.TrialGoal))
                body += unlockedStyle ? $"\nОблик открыт: {Level.TrialReward}"
                    : trialReached ? "\nИспытание выполнено"
                    : Progress.Record(Level.Id)?.TrialCompleted == true ? $"\nОблик уже открыт: {Level.TrialReward}"
                    : "\nИспытание можно выполнить при повторе.";
            bool showTip = !won && !string.IsNullOrEmpty(retryTip);
            Ui.Place(Ui.Text(card, body, 66, Ui.Paper).rectTransform, .11f, showTip ? .60f : .38f, .89f, .80f);
            if (showTip)
                Ui.Place(Ui.Text(card, retryTip, 48, Ui.Gold).rectTransform, .12f, .38f, .88f, .59f);
            int next = App.LevelIndex + 1;
            if (won && Progress.IsUnlocked(Game, next))
            {
                Ui.ButtonAt(card, "Дальше · " + Game.Levels[next].Title, () => App.Play(Game, next),
                    .14f, .21f, .86f, .35f, Ui.Gold);
                Ui.ButtonAt(card, "Повторить", Restart, .14f, .06f, .48f, .19f);
                Ui.ButtonAt(card, "Меню мини-игры", () => App.Menu(true), .50f, .06f, .86f, .19f);
                return;
            }
            Ui.ButtonAt(card, won ? "Повторить" : "Попробовать снова", Restart, .14f, .21f, .86f, .35f, Ui.Gold);
            Ui.ButtonAt(card, "Меню мини-игры", () => App.Menu(true), .14f, .06f, .86f, .19f);
        }
    }
}

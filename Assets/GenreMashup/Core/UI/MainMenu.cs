using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.Core
{
    public sealed class MainMenu : ScreenView
    {
        private RectTransform _catalog;
        private RectTransform _list;
        private RectTransform _details;
        private MinigameDefinition _selected;

        protected override void Start()
        {
            if (App.Catalog == null || App.Catalog.Games.Length == 0)
            {
                Ui.Text(Safe, "Каталог не найден. Запустите Genre Mashup / Setup Prototype.", 46, Ui.Paper);
                return;
            }
            _selected = App.Game != null ? App.Game : App.Catalog.Games[0];
            _catalog = Ui.Rect(Safe, "Каталог");
            var title = Ui.Text(_catalog, App.Catalog.Title, 100, Ui.Paper, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 4;
            Ui.Place(title.rectTransform, .04f, .866f, .96f, .984f);
            Ui.Place(Ui.Fill(_catalog, "Линия каталога", Ui.Line).rectTransform, .04f, .849f, .96f, .853f);
            Ui.Place(Ui.Fill(_catalog, "Акцент каталога", Ui.Gold).rectTransform, .04f, .849f, .18f, .853f);
            Ui.ButtonAt(_catalog, "Настройки", () => Settings(CloseOverlay, _selected.Layout), .04f, .02f, .25f, .09f);
            Ui.ButtonAt(_catalog, "Статистика", AllStats, .26f, .02f, .49f, .09f);
            Ui.ButtonAt(_catalog, "Об игре", () => Info("Об игре", "Коллекция мини-игр, в которых поле и игровой мир влияют друг на друга.", CloseOverlay),
                .50f, .02f, .72f, .09f);
#if UNITY_STANDALONE || UNITY_EDITOR
            Ui.ButtonAt(_catalog, "Выход", Application.Quit, .73f, .02f, .96f, .09f);
#endif
            _list = Ui.Rect(_catalog, "Игры");
            _details = Ui.Rect(_catalog, "Выбранная игра");
            DrawCatalog();
            base.Start();
            App.Audio.Music(gameObject.AddComponent<AudioSource>(), Resources.Load<AudioClip>("ArcadeTheme"));
            if (App.OpenGameMenu && _selected.Available) GameMenu();
        }

        protected override void OnLayout()
        {
            if (_list == null) return;
            if (Portrait)
            {
                Ui.Place(_list, .04f, .11f, .96f, .44f);
                Ui.Place(_details, .04f, .46f, .96f, .845f);
            }
            else
            {
                Ui.Place(_list, .04f, .12f, .37f, .835f);
                Ui.Place(_details, .39f, .12f, .96f, .835f);
            }
        }

        private void DrawCatalog()
        {
            Clear(_list);
            Clear(_details);
            var games = App.Catalog.Games;
            var list = _list.gameObject.GetComponent<VerticalLayoutGroup>() ?? _list.gameObject.AddComponent<VerticalLayoutGroup>();
            list.spacing = 9;
            list.childControlWidth = true;
            list.childControlHeight = true;
            list.childForceExpandWidth = true;
            list.childForceExpandHeight = true;
            foreach (var game in games)
            {
                bool selected = game == _selected;
                var progress = App.Save.LoadProgress(game.Id);
                var button = Ui.Button(_list, game.Title, () => { _selected = game; DrawCatalog(); }, size: 45);
                button.image.color = selected ? new Color(.124f, .237f, .29f) : Ui.Plate;
                var heading = button.GetComponentInChildren<TMP_Text>();
                heading.alignment = TextAlignmentOptions.MidlineLeft;
                heading.color = selected ? game.Accent : Ui.Paper;
                Ui.Place(heading.rectTransform, .22f, .40f, .97f, .88f);

                string status = game.Available ? $"Уровни  {progress.Records.Length}/{game.Levels.Length}" : "В разработке";
                var state = Ui.Text(button.transform, status, 25, Ui.Muted, TextAlignmentOptions.MidlineLeft);
                Ui.Place(state.rectTransform, .22f, .12f, .97f, .41f);
                Ui.Place(Ui.Fill(button.transform, "Выбор", selected ? game.Accent : Ui.Line).rectTransform, 0, 0, .014f, 1);
                if (game.Icon == null) continue;
                var mark = Ui.Fill(button.transform, "Иконка", Color.white);
                mark.sprite = game.Icon;
                mark.preserveAspect = true;
                Ui.Place(mark.rectTransform, .044f, .16f, .185f, .84f);
            }

            var panel = Ui.Fill(_details, "Карточка", Ui.Panel).rectTransform;
            var accent = _selected.Accent;
            var picture = Ui.Fill(panel, "Рамка превью", Ui.Ink).rectTransform;
            Ui.Place(picture, 0, .40f, 1, 1, 3);
            var art = Ui.Fill(picture, "Превью", _selected.Preview != null ? Color.white : Ui.Plate);
            art.sprite = _selected.Preview;
            art.preserveAspect = true;
            var title = Ui.Text(panel, _selected.Title, 80, Ui.Paper, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            Ui.Place(title.rectTransform, .04f, .27f, .96f, .40f);
            var desc = Ui.Text(panel, _selected.Subtitle, 33, accent, TextAlignmentOptions.MidlineLeft);
            Ui.Place(desc.rectTransform, .045f, .20f, .95f, .28f);
            var summary = Ui.Text(panel, _selected.Description, 29, Ui.Muted, TextAlignmentOptions.MidlineLeft);
            Ui.Place(summary.rectTransform, .045f, .11f, .95f, .20f);

            var save = App.Save.LoadProgress(_selected.Id);
            int best = save.Records.Length > 0 ? save.Records.Max(record => record.Score) : 0;
            string progressText = _selected.Available
                ? $"Пройдено {save.Records.Length}/{_selected.Levels.Length}  ·  Рекорд {best}"
                : "В разработке";
            var recordLabel = Ui.Text(panel, progressText, 26, Ui.Muted, TextAlignmentOptions.MidlineLeft);
            Ui.Place(recordLabel.rectTransform, .045f, .014f, .56f, .11f);
            var open = Ui.ButtonAt(panel, _selected.Available ? "Открыть игру" : "В разработке", () =>
                { App.Select(_selected); GameMenu(); }, .57f, .010f, .97f, .106f, accent, 40);
            open.interactable = _selected.Available;
        }

        private void GameMenu()
        {
            var card = Modal(_selected.Title);
            var progress = App.Save.LoadProgress(_selected.Id);
            var levels = _selected.Levels;
            int index = 0;
            while (index + 1 < levels.Length && progress.Record(levels[index].Id) != null &&
                   progress.IsUnlocked(_selected, index + 1)) index++;
            Ui.ButtonAt(card, "Продолжить · " + levels[index].Title, () => App.Play(_selected, index),
                .10f, .70f, .90f, .83f, _selected.Accent);
            string[] names = { "Выбор уровня", "Улучшения", "Коллекция", "Обучение", "Статистика", "Испытания и облики", "Назад" };
            Action[] actions = { Levels, Upgrades, () => Info("Коллекция", progress.Collection.Length == 0 ? "Коллекция пока пуста." :
                string.Join("  ·  ", progress.Collection), GameMenu), Tutorial,
                () => Stats(progress), Trials, CloseOverlay };
            for (int i = 0; i < names.Length; i++)
            {
                float x = i % 2 == 0 ? .10f : .51f;
                float y = .53f - i / 2 * .16f;
                Ui.ButtonAt(card, names[i], actions[i], x, y, x + .39f, y + .13f);
            }
        }

        private void Tutorial()
        {
            var game = _selected;
            int index = game.TutorialLevel != null ? Array.IndexOf(game.Levels, game.TutorialLevel) : -1;
            if (index >= 0 && App.Save.LoadProgress(game.Id).IsUnlocked(game, index))
            {
                App.Play(game, index);
                return;
            }
            Info("Обучение", game.Tutorial, GameMenu);
        }

        private void Levels()
        {
            var card = Modal("Выбор уровня");
            var progress = App.Save.LoadProgress(_selected.Id);
            int count = _selected.Levels.Length;
            int columns = count > 6 ? 2 : 1;
            int rows = (count + columns - 1) / columns;
            float rowStep = .58f / Mathf.Max(5, rows);
            float height = Mathf.Min(.10f, rowStep * .9f);
            for (int i = 0; i < count; i++)
            {
                int number = i;
                var level = _selected.Levels[i];
                var record = progress.Record(level.Id);
                bool unlocked = progress.IsUnlocked(_selected, i);
                float y = .72f - i / columns * rowStep;
                float x = columns == 1 ? .10f : .045f + i % columns * .46f;
                float width = columns == 1 ? .80f : .45f;
                var button = Ui.ButtonAt(card, $"{i + 1}. {level.Title}" +
                    (record != null ? $"   ·   Звёзды {record.Stars}/3" : unlocked ? "" : "   ·   Закрыто"),
                    () => App.Play(_selected, number), x, y, x + width, y + height, unlocked ? _selected.Accent : null);
                button.interactable = unlocked;
            }
            Ui.ButtonAt(card, "Назад", GameMenu, .26f, .025f, .74f, .13f);
        }

        private void Trials()
        {
            var card = Modal("Испытания и облики");
            var game = _selected;
            var progress = App.Save.LoadProgress(game.Id);
            var levels = game.Levels.Where(level => !string.IsNullOrEmpty(level.TrialGoal)).ToArray();
            if (levels.Length > 0)
                Ui.Place(Ui.Text(card, $"При победе испытание даёт +{LevelDefinition.TrialBonusPercent}% к награде. Первое выполнение открывает облик.", 25, Ui.Muted).rectTransform,
                    .08f, .828f, .92f, .874f);
            if (levels.Length == 0)
                Ui.Place(Ui.Text(card, "Для этого режима пока нет испытаний.", 43, Ui.Muted).rectTransform,
                    .08f, .27f, .92f, .77f);

            for (int i = 0; i < levels.Length; i++)
            {
                var level = levels[i];
                bool unlocked = progress.Record(level.Id)?.TrialCompleted == true;
                bool equipped = unlocked && progress.Equipped == level.Id;
                string reward = equipped ? $"«{level.TrialReward}» · выбран" :
                    unlocked ? $"Выбрать «{level.TrialReward}»" : $"Награда · «{level.TrialReward}»";
                float row = .73f - i * (.55f / Mathf.Max(5, levels.Length));
                var rowPanel = Ui.Fill(card, level.Title, Ui.Plate).rectTransform;
                Ui.Place(rowPanel, .09f, row, .91f, row + .097f);
                var label = Ui.Text(rowPanel, $"{level.Title} · {level.TrialGoal}", 33, Ui.Paper, TextAlignmentOptions.MidlineLeft);
                Ui.Place(label.rectTransform, .025f, .055f, .65f, .945f);
                var button = Ui.ButtonAt(rowPanel, reward, () =>
                {
                    progress.Equipped = level.Id;
                    App.Save.Save(game.Id, progress);
                    Trials();
                }, .66f, .04f, .99f, .96f, unlocked ? level.TrialTint : null, 30);
                button.interactable = unlocked && !equipped;
            }

            Ui.ButtonAt(card, "Обычный облик", () =>
            {
                progress.Equipped = null;
                App.Save.Save(game.Id, progress);
                Trials();
            }, .09f, .023f, .50f, .16f).interactable = !string.IsNullOrEmpty(progress.Equipped);
            Ui.ButtonAt(card, "Назад", GameMenu, .53f, .023f, .91f, .16f);
        }

        private void Upgrades()
        {
            var card = Modal("Улучшения");
            var progress = App.Save.LoadProgress(_selected.Id);
            Ui.Place(Ui.Text(card, $"{_selected.Currency} · {progress.Currency}", 58, Ui.Paper).rectTransform, .10f, .65f, .90f, .83f);
            Add(false, _selected.VitalityUpgradeName, progress.Vitality, .47f);
            Add(true, _selected.PowerUpgradeName, progress.Power, .28f);
            Ui.ButtonAt(card, "Назад", GameMenu, .26f, .06f, .74f, .19f);
            void Add(bool power, string name, int rank, float y)
            {
                var cost = progress.UpgradeCost(power);
                var buy = Ui.ButtonAt(card, $"{name} · ур. {rank} · цена {cost}", () =>
                {
                    if (!progress.Buy(power)) return;
                    App.Save.Save(_selected.Id, progress);
                    Upgrades();
                }, .12f, y, .88f, y + .15f);
                buy.interactable = progress.Currency >= cost;
            }
        }

        private void Stats(MinigameProgress progress)
        {
            var card = Modal("Статистика режима");
            Ui.Place(Ui.Text(card, $"Попытки: {progress.Attempts}\nПобеды: {progress.Wins}\nЗвёзды: {progress.Records.Sum(record => record.Stars)}",
                55, Ui.Paper).rectTransform, .12f, .28f, .88f, .77f);
            Ui.ButtonAt(card, "Сбросить прогресс", ConfirmReset, .13f, .08f, .51f, .22f);
            Ui.ButtonAt(card, "Назад", GameMenu, .53f, .08f, .87f, .22f);
        }

        private void ConfirmReset()
        {
            var card = Modal("Сброс прогресса");
            Ui.Place(Ui.Text(card, $"Удалить прогресс {_selected.Title}?", 58, Ui.Paper).rectTransform, .1f, .35f, .9f, .75f);
            Ui.ButtonAt(card, "Удалить", () => { App.Save.Reset(_selected.Id); DrawCatalog(); GameMenu(); },
                .15f, .13f, .48f, .28f);
            Ui.ButtonAt(card, "Отмена", () => Stats(App.Save.LoadProgress(_selected.Id)), .52f, .13f, .85f, .28f, Ui.Gold);
        }

        private void AllStats() => Info("Общая статистика", string.Join("\n", App.Catalog.Games.Select(game =>
        {
            var progress = App.Save.LoadProgress(game.Id);
            return $"{game.Title} · победы {progress.Wins} · звёзды {progress.Records.Sum(record => record.Stars)}";
        })), CloseOverlay);

        private void Info(string title, string body, Action back)
        {
            var card = Modal(title);
            Ui.Place(Ui.Text(card, body, 56, Ui.Paper).rectTransform, .09f, .24f, .91f, .81f);
            Ui.ButtonAt(card, "Назад", back, .26f, .06f, .74f, .20f);
        }

        private static void Clear(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }
    }
}

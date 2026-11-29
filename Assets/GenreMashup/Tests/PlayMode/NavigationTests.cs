using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GenreMashup.Core;
using GenreMashup.SoulMerge;
using GenreMashup.SnakeSurvivor;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GenreMashup.Tests
{
    public sealed class NavigationTests
    {
        [UnityTest]
        public IEnumerator BootstrapMenuPlayPauseSettingsRestartAndReturn()
        {
            Flow.Get(storage: new TestStorage());
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            yield return WaitForScene("MainMenu");
            AssertDisplayCamera();
            Press("Открыть игру");
            Press("Испытания и облики");
            Assert.That(FindButton("Награда · «Лунный клинок»").interactable, Is.False);
            Press("Назад");
            Press("Выбор уровня");
            Assert.That(FindButton("1. Старое кладбище"), Is.Not.Null);
            Press("Назад");
            Press("Обучение");
            yield return WaitForScene("SoulMerge");
            Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            AssertDisplayCamera();
            var scene = SceneManager.GetActiveScene();
            var board = GameObject.Find("Поле 2048").GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
            Assert.That(board.rect.width, Is.GreaterThan(0));
            Assert.That(board.rect.width, Is.EqualTo(board.rect.height).Within(.1f));
            Assert.That(ReadBoard(board).Count(tile => tile == "2"), Is.EqualTo(2));
            Assert.That(GameObject.Find("Скелет"), Is.Null);
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(text => text.text.Contains("Испытание · Призвать мечника")), Is.True);
            var lesson = GameObject.Find("Обучение").GetComponentsInChildren<TMP_Text>();
            Assert.That(lesson[0].text, Is.EqualTo("1 / 5 · Слияние"));
            Assert.That(FindButton("←").image.color, Is.EqualTo(Ui.Gold));
            Assert.That(FindButton("→").interactable, Is.False);
            Press("←");
            yield return null;
            Assert.That(lesson[0].text, Is.EqualTo("2 / 5 · Призыв"));
            var four = board.GetComponentsInChildren<TMP_Text>().First(tile => tile.text == "4");
            Assert.That(four.GetComponentInParent<Button>().image.color, Is.EqualTo(Ui.Gold));
            four.GetComponentInParent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(lesson[1].text, Does.Contain("или пробел"));
            Assert.That(FindButton("Призвать · 2").image.color, Is.EqualTo(Ui.Gold));
            Press("Призвать · 2");
            yield return null;
            Assert.That(GameObject.Find("Скелет"), Is.Not.Null);
            Assert.That(lesson[0].text, Is.EqualTo("3 / 5 · Бой"));
            Assert.That(FindButton("←").interactable, Is.False);
            Press("Начать бой");
            yield return null;
            Assert.That(FindButton("Начать бой"), Is.Null);
            Assert.That(FindButton("←").interactable, Is.True);
            var animationRun = CurrentSession();
            var archery = animationRun.Bridge.Definition(16);
            animationRun.Arena.Summon(archery.Fighter, archery.Tile);
            var archer = animationRun.Arena.Fighters.Last();
            for (int tick = 0; tick < 1200 && archer.Attacks == 0; tick++) animationRun.Tick(1 / 60f);
            Assert.That(archer.Attacks, Is.GreaterThan(0));
            Assert.That(archer.AttackTarget, Is.Not.Null);
            yield return null;
            Assert.That(GameObject.Find("Скелет-лучник").transform.Find("Спрайт").GetComponent<Image>().sprite,
                Is.SameAs(archery.Fighter.Sprite));
            yield return new WaitForSecondsRealtime(.095f);
            Assert.That(GameObject.Find("Замах или выстрел · Скелет-лучник").GetComponent<Image>().enabled, Is.True);
            var before = ReadBoard(board);
            var layout = Flow.Current.Settings.Layout;
            var originalOrientation = layout.Orientation;
            var originalSide = layout.ControlsRight;
            float originalSplit = layout.Split;
            try
            {
                Press("Пауза");
                Press("Настройки");
                Press("Управление справа");
                Press("Вертикально");
                var slider = Object.FindObjectsByType<Slider>(FindObjectsSortMode.None)
                    .Single(item => item.transform.parent.name == "Игровое поле");
                slider.value = .58f;
                yield return null;
                Assert.That(SceneManager.GetActiveScene().handle, Is.EqualTo(scene.handle));
                Assert.That(GameObject.Find("Поле 2048"), Is.SameAs(board.gameObject));
                Assert.That(ReadBoard(board), Is.EqualTo(before));
                var mechanics = GameObject.Find("MechanicsContainer").GetComponent<RectTransform>();
                Assert.That(mechanics.anchorMax.y, Is.EqualTo(.58f).Within(.001f));
                Press("Горизонтально");
                yield return null;
                Assert.That(mechanics.anchorMin.x, Is.EqualTo(.42f).Within(.001f));
                Assert.That(ReadBoard(board), Is.EqualTo(before));
                Press("Назад");
                Press("Перезапустить уровень");
                yield return null;
                yield return null;
                Assert.That(SceneManager.GetActiveScene().handle, Is.Not.EqualTo(scene.handle));
                Assert.That(Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
                Press("Пауза");
                Press("Меню мини-игры");
                yield return WaitForScene("MainMenu");
                Assert.That(FindButton("Выбор уровня"), Is.Not.Null);
            }
            finally
            {
                layout.Orientation = originalOrientation;
                layout.ControlsRight = originalSide;
                layout.Split = originalSplit;
                Flow.Current.Save.Save(Flow.Current.Settings);
            }

            Press("Выбор уровня");
            var lockedVillage = FindButton("2. Заброшенная деревня   ·   Закрыто");
            Assert.That(lockedVillage, Is.Not.Null);
            Assert.That(lockedVillage.interactable, Is.False);
            Assert.That(FindButton("3. Проклятый лес   ·   Закрыто").interactable, Is.False);
            Assert.That(FindButton("4. Руины монастыря   ·   Закрыто").interactable, Is.False);
            Press("1. Старое кладбище");
            yield return WaitForScene("SoulMerge");
            Press("←");
            yield return null;
            board = GameObject.Find("Поле 2048").GetComponent<RectTransform>();
            board.GetComponentsInChildren<TMP_Text>().First(tile => tile.text == "4")
                .GetComponentInParent<Button>().onClick.Invoke();
            yield return null;
            Press("Призвать · 2");
            yield return null;
            Press("Начать бой");

            yield return FastForwardBattle();
            yield return null;
            Press("Дальше · Заброшенная деревня");
            yield return null;
            yield return null;
            Assert.That(Flow.Current.LevelIndex, Is.EqualTo(1));
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(text => text.text.Contains("2. Заброшенная деревня")), Is.True);
            Assert.That(GameObject.Find("Обучение"), Is.Null);
            Assert.That(ReadBoard(GameObject.Find("Поле 2048").GetComponent<RectTransform>())
                .Count(tile => tile == "4"), Is.EqualTo(2));
            Press("←");
            yield return FastForwardBattle();
            yield return null;
            Press("Дальше · Проклятый лес");
            yield return null;
            yield return null;
            Assert.That(Flow.Current.LevelIndex, Is.EqualTo(2));
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(text => text.text.Contains("3. Проклятый лес")), Is.True);
            Assert.That(ReadBoard(GameObject.Find("Поле 2048").GetComponent<RectTransform>()), Does.Contain("7 с"));
            Press("←");
            yield return FastForwardBattle();
            yield return null;
            Press("Дальше · Руины монастыря");
            yield return null;
            yield return null;
            Assert.That(Flow.Current.LevelIndex, Is.EqualTo(3));
            var monastery = CurrentSession();
            monastery.StartBattle();
            for (int i = 0; i < 220; i++) monastery.Tick(1 / 60f);
            yield return null;
            var monasteryBoard = GameObject.Find("Поле 2048");
            monasteryBoard.GetComponentsInChildren<TMP_Text>().First(tile => tile.text == "4")
                .GetComponentInParent<Button>().onClick.Invoke();
            yield return null;
            Assert.That(FindButton("Призвать · 3"), Is.Not.Null);
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(text => text.text.Contains("Обет жреца")), Is.True);

            yield return FastForwardBattle();
            yield return null;
            Press("Дальше · Крепость паладина");
            yield return null;
            yield return null;
            Assert.That(Flow.Current.LevelIndex, Is.EqualTo(4));
            Assert.That(CurrentSession().Arena.WaveCount, Is.EqualTo(4));
            Press("←");
            yield return FastForwardBattle();
            yield return null;
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(text => text.text == "Кампания завершена"), Is.True);
            var progress = Flow.Current.Save.LoadProgress(Flow.Current.Game.Id);
            Assert.That(progress.Records.Length, Is.EqualTo(5));
            var game = Flow.Current.Game;
            progress.Award(game.Levels[0], 1, 0, trialCompleted: true);
            Flow.Current.Save.Save(game.Id, progress);
            Press("Меню мини-игры");
            yield return WaitForScene("MainMenu");
            Press("Испытания и облики");
            Press("Выбрать «Лунный клинок»");
            Assert.That(Flow.Current.Save.LoadProgress(game.Id).Equipped, Is.EqualTo(game.Levels[0].Id));
            Assert.That(FindButton("«Лунный клинок» · выбран").interactable, Is.False);
            Press("Обычный облик");
            Assert.That(Flow.Current.Save.LoadProgress(game.Id).Equipped, Is.Null.Or.Empty);
        }

        [UnityTest]
        public IEnumerator FoolsBladeTutorialOpensAndAcceptsALegalCard()
        {
            Flow.Get(storage: new TestStorage());
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            yield return WaitForScene("MainMenu");
            Press("Fool’s Blade");
            Press("Открыть игру");
            Press("Обучение");
            yield return WaitForScene("FoolsBlade");
            AssertDisplayCamera();
            var screen = Object.FindFirstObjectByType<GameScreen>();
            var session = typeof(GameScreen).GetProperty("Session", BindingFlags.Instance | BindingFlags.NonPublic);
            var duel = session.GetValue(screen);
            var modelType = duel.GetType();
            var attacker = modelType.GetField("_attacker", BindingFlags.Instance | BindingFlags.NonPublic);
            attacker.SetValue(duel, 0);
            screen.GetType().GetMethod("Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(screen, null);
            var arena = GameObject.Find("Арена поединка").transform;
            var playerHealth = GameObject.Find("Плашка · Сокол").GetComponentsInChildren<TMP_Text>();
            Assert.That(playerHealth.Select(label => label.text), Does.Contain("Сокол").And.Contain("32/32 ОЗ"));
            var knight = arena.Find("Сокол").GetComponent<Image>();
            var rival = arena.Find("Багряный рыцарь").GetComponent<Image>();
            Assert.That(knight.sprite.texture.name, Is.EqualTo("Idle"));
            Assert.That(rival.sprite.texture.name, Is.EqualTo("Idle"));
            Assert.That(knight.sprite.rect.height, Is.EqualTo(86));
            var playerSheet = knight.sprite.texture;
            var openingFrame = knight.sprite;
            var openingPosition = knight.rectTransform.anchorMin;
            var openingScale = knight.rectTransform.localScale;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(knight.sprite, Is.Not.EqualTo(openingFrame));
            Assert.That(knight.rectTransform.anchorMin, Is.EqualTo(openingPosition));
            Assert.That(knight.rectTransform.localScale, Is.EqualTo(openingScale));
            Assert.That(knight.rectTransform.localRotation, Is.EqualTo(Quaternion.identity));
            var hand = GameObject.Find("Ваши карты");
            Assert.That(hand, Is.Not.Null);
            var cards = hand.GetComponentsInChildren<Button>();
            Assert.That(cards.Length, Is.EqualTo(6));
            var table = GameObject.Find("Карточный стол");
            Assert.That(table, Is.Not.Null);
            Assert.That(GameObject.Find("Козырная карта").GetComponentsInChildren<TMP_Text>().Length, Is.EqualTo(3));
            foreach (var button in cards)
            {
                var labels = button.GetComponentsInChildren<TMP_Text>();
                Assert.That(labels.Count(label => label.name == "Номинал и масть" && label.text.Contains("\n")), Is.EqualTo(2));
                Assert.That(labels.Single(label => label.name == "Масть").text, Does.Match("^[♠♣♥♦]$"));
                Assert.That(button.image.color.a, Is.EqualTo(1));
            }
            var playableHand = hand.GetComponentsInChildren<Button>();
            var playable = playableHand.FirstOrDefault(card => card.interactable);
            Assert.That(playable, Is.Not.Null);
            var priorFrame = knight.sprite;
            playable.onClick.Invoke();
            Assert.That(knight.sprite, Is.EqualTo(priorFrame));
            Assert.That(table.GetComponentsInChildren<Image>().Any(image => image.name == "Карта на столе"), Is.True);
            Assert.That(hand.GetComponentsInChildren<Button>().Length, Is.EqualTo(playableHand.Length - 1));
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(label => label.text.StartsWith("Вы ·")), Is.True);

            yield return new WaitForSecondsRealtime(.08f);
            Assert.That(new[] { "Idle", "Guard" }, Has.Member(knight.sprite.texture.name));
            yield return new WaitForSecondsRealtime(.60f);
            Assert.That(knight.sprite.texture, Is.EqualTo(playerSheet));

            var enemySheets = new HashSet<Texture2D> { rival.sprite.texture };
            var game = Flow.Current.Game;
            var progress = Flow.Current.Save.LoadProgress(game.Id);
            var names = new[] { "Рыцарь Ворон", "Самурай", "Ниндзя", "Огненный маг", "Самурай-лучник",
                "Командир самураев", "Куноити", "Ниндзя-разведчик", "Маг молний", "Странствующий маг" };
            var frameWidths = new[] { 128, 128, 96, 128, 128, 128, 128, 96, 128, 128 };
            Assert.That(game.Levels.Length, Is.EqualTo(names.Length + 1));
            for (int i = 0; i < names.Length; i++)
            {
                progress.Award(game.Levels[i], 1, 0, false);
                Flow.Current.Save.Save(game.Id, progress);
                Flow.Current.Play(game, i + 1);
                yield return null;
                yield return WaitForScene("FoolsBlade");
                var nextArena = GameObject.Find("Арена поединка").transform;
                var nextKnight = nextArena.Find("Сокол").GetComponent<Image>();
                var nextEnemy = nextArena.Find(names[i]).GetComponent<Image>();
                Assert.That(nextKnight.sprite.texture, Is.EqualTo(playerSheet));
                Assert.That(enemySheets.Add(nextEnemy.sprite.texture), Is.True);
                Assert.That(nextEnemy.sprite.rect.width, Is.EqualTo(frameWidths[i]));
            }

            screen = Object.FindFirstObjectByType<GameScreen>();
            duel = session.GetValue(screen);
            var health = (int[])modelType.GetField("_health", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(duel);
            health[0] = 1;
            attacker.SetValue(duel, 1);

            float deadline = Time.realtimeSinceStartup + 3;
            while (FindButton("Взять") == null && Time.realtimeSinceStartup < deadline) yield return null;
            Press("Взять");
            var defeatedKnight = GameObject.Find("Арена поединка").transform.Find("Сокол").GetComponent<Image>();
            deadline = Time.realtimeSinceStartup + 7;
            var striker = GameObject.Find("Арена поединка").transform.Find("Странствующий маг").GetComponent<Image>();
            while (striker.sprite.texture.name == "Idle" && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(new[] { "Slash", "Heavy" }, Has.Member(striker.sprite.texture.name));
            Assert.That(health[0], Is.EqualTo(1));
            while (defeatedKnight.sprite.texture.name != "Hit" && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(defeatedKnight.sprite.texture.name, Is.EqualTo("Hit"));
            while (defeatedKnight.sprite.texture.name != "Fall" && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(defeatedKnight.sprite.texture.name, Is.EqualTo("Fall"));
            Assert.That(GameObject.Find("Поражение"), Is.Null);
            while (GameObject.Find("Поражение") == null && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(GameObject.Find("Поражение"), Is.Not.Null);
            Assert.That(defeatedKnight.sprite.rect.x, Is.EqualTo(defeatedKnight.sprite.texture.width - 128));
        }

        [UnityTest]
        public IEnumerator SnakeCatalogTutorialArenaAndRewardAreConnected()
        {
            Flow.Get(storage: new TestStorage());
            SceneManager.LoadScene("Bootstrap");
            yield return null;
            yield return WaitForScene("MainMenu");
            int oldSoulCurrency = Flow.Current.Save.LoadProgress("soul-merge").Currency;
            int oldSnakeCurrency = Flow.Current.Save.LoadProgress("snake-survivor").Currency;
            Press("Snake Survivor");
            Press("Открыть игру");
            Press("Обучение");
            yield return WaitForScene("SnakeSurvivor");
            AssertDisplayCamera();
            var grid = GameObject.Find("Поле змейки");
            Assert.That(grid, Is.Not.Null);
            var snakeGraphic = grid.GetComponentInChildren<SnakeBodyGraphic>();
            Assert.That(snakeGraphic, Is.Not.Null);
            snakeGraphic.enabled = false;
            Assert.That(GameObject.Find("Арена выжившего"), Is.Not.Null);
            var legend = GameObject.Find("Что дают припасы");
            Assert.That(legend.GetComponentsInChildren<TMP_Text>().Select(label => label.text),
                Does.Contain("Патроны · +6").And.Contain("Аптечка · до +4 ОЗ")
                    .And.Contain("Щит · защита 5 с").And.Contain("Граната · 5 урона рядом"));
            Assert.That(legend.GetComponentsInChildren<Image>().All(image => image.color.a == 1), Is.True);
            Press("→");
            yield return null;

            var screen = Object.FindFirstObjectByType<SnakeSurvivorScreen>();
            var property = typeof(GameScreen).GetProperty("Session", BindingFlags.Instance | BindingFlags.NonPublic);
            var run = (SurvivorSession)property.GetValue(screen);
            Assert.That(run.Arena.Ammo, Is.EqualTo(6));
            foreach (var cell in run.Board.Body)
            {
                var tile = grid.transform.Find($"Клетка {cell.x}:{cell.y}").GetComponent<Image>();
                Assert.That(tile.isActiveAndEnabled, Is.True);
                Assert.That(tile.canvasRenderer.cull, Is.False);
                Assert.That(tile.color.a, Is.EqualTo(1));
                Assert.That(tile.color.g, Is.GreaterThan(.35f));
            }
            snakeGraphic.enabled = true;
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Count(label => label.text == "На арену доставлены патроны · +6"), Is.EqualTo(2));
            for (int i = 0; i < 610; i++) run.Tick(1 / 60f);
            yield return null;
            Assert.That(run.Arena.Shots, Is.GreaterThan(0));
            Assert.That(run.BlocksPlaced, Is.GreaterThan(0));
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(label => label.text.Contains("Фиолетовые клетки перекрыты") ||
                    label.text.Contains("Мутант заблокировал клетку")), Is.True);

            Press("Пауза");
            float elapsed = run.Elapsed;
            run.Tick(1);
            Assert.That(run.Elapsed, Is.EqualTo(elapsed));
            Press("Продолжить");
            run.Arena.AddAmmo(100);
            for (int i = 0; i < 2200 && run.Result == RunResult.Playing; i++) run.Tick(1 / 60f);
            Assert.That(run.Result, Is.EqualTo(RunResult.Victory));
            yield return null;
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(label => label.text.Contains("Детали +35")), Is.True);
            Assert.That(Flow.Current.Save.LoadProgress("snake-survivor").Currency, Is.EqualTo(oldSnakeCurrency + 35));
            Assert.That(Flow.Current.Save.LoadProgress("soul-merge").Currency, Is.EqualTo(oldSoulCurrency));

            var game = Flow.Current.Game;
            for (int index = 1; index < game.Levels.Length; index++)
            {
                string title = game.Levels[index].Title;
                Press("Дальше · " + title);
                yield return null;
                yield return null;
                Assert.That(Flow.Current.LevelIndex, Is.EqualTo(index));
                Assert.That(GameObject.Find("Что дают припасы").GetComponentsInChildren<TMP_Text>()
                    .Any(label => label.text == "Патроны · +7"), Is.True);
                Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                    .Any(label => label.text.Contains(title)), Is.True);
                Press("→");
                yield return null;
                screen = Object.FindFirstObjectByType<SnakeSurvivorScreen>();
                run = (SurvivorSession)property.GetValue(screen);
                run.Arena.Shield(120);
                for (int i = 0; i < 6000 && run.Result == RunResult.Playing; i++)
                {
                    if (run.Arena.Ammo < 20) run.Arena.AddAmmo(50);
                    run.Tick(1 / 60f);
                }
                Assert.That(run.Result, Is.EqualTo(RunResult.Victory), title);
                if (index == game.Levels.Length - 1) Assert.That(run.Arena.BossDefeated, Is.True);
                yield return null;
            }
            Assert.That(Flow.Current.Save.LoadProgress("snake-survivor").Records.Length, Is.EqualTo(5));
            Assert.That(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None)
                .Any(label => label.text == "Кампания завершена"), Is.True);
            Assert.That(Flow.Current.Save.LoadProgress("soul-merge").Currency, Is.EqualTo(oldSoulCurrency));
        }

        private static SoulSession CurrentSession()
        {
            var screen = Object.FindFirstObjectByType<SoulMergeScreen>();
            var sessionProperty = typeof(GameScreen).GetProperty("Session", BindingFlags.Instance | BindingFlags.NonPublic);
            return (SoulSession)sessionProperty.GetValue(screen);
        }

        private static IEnumerator FastForwardBattle()
        {
            var run = CurrentSession();
            var random = new System.Random(33);
            for (int tick = 0; tick < 6000 && run.Result == RunResult.Playing; tick++)
            {
                if (tick % 10 == 0)
                {
                    run.Move((Direction)random.Next(4));
                    int strongest = Enumerable.Range(0, Board.Count).Where(run.Bridge.CanSummon)
                        .OrderByDescending(index => run.Board[index]).DefaultIfEmpty(-1).First();
                    int occupied = Enumerable.Range(0, Board.Count).Count(index => run.Board[index] > 0);
                    if (strongest >= 0 && occupied > 2 && (run.Board[strongest] >= 8 || tick % 40 == 0))
                        run.Summon(strongest);
                }
                run.Tick(1 / 60f);
                if (tick % 60 == 59) yield return null;
            }

            Assert.That(run.Result, Is.EqualTo(RunResult.Victory));
        }

        private static void AssertDisplayCamera()
        {
            var scene = SceneManager.GetActiveScene();
            var cameras = Camera.allCameras.Where(camera => camera.gameObject.scene == scene &&
                camera.targetDisplay == 0 && camera.targetTexture == null);
            Assert.That(cameras.Count(), Is.EqualTo(1));
        }

        private sealed class TestStorage : ISaveStorage
        {
            private readonly Dictionary<string, string> _data = new();
            public string Read(string key) => _data.TryGetValue(key, out var json) ? json : null;
            public void Write(string key, string json) => _data[key] = json;
            public void Delete(string key) => _data.Remove(key);
        }

        private static string[] ReadBoard(RectTransform board) =>
            board.GetComponentsInChildren<TMP_Text>().Select(label => label.text).ToArray();

        private static Button FindButton(string label) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
            .FirstOrDefault(button => button.GetComponentInChildren<TMP_Text>().text == label);

        private static void Press(string label)
        {
            var button = FindButton(label);
            Assert.That(button, Is.Not.Null, label);
            Assert.That(button.interactable, Is.True, label);
            button.onClick.Invoke();
        }

        private static IEnumerator WaitForScene(string name)
        {
            for (int i = 0; i < 90 && SceneManager.GetActiveScene().name != name; i++) yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
            yield return null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GenreMashup.Core;
using GenreMashup.SoulMerge;
using NUnit.Framework;
using UnityEngine;

namespace GenreMashup.Tests
{
    public sealed class PrototypeTests
    {
        private static MinigameCatalog Catalog => Resources.Load<MinigameCatalog>("MinigameCatalog");
        private static SoulLevel Level => (SoulLevel)Catalog.Games[0].Levels[0];

        private static Board Cells(params int[] values)
        {
            Array.Resize(ref values, Board.Count);
            return new Board(new System.Random(20), 0, values);
        }

        [Test]
        public void MergeDoesNotChainAndSpawnsOnce()
        {
            var board = Cells(2, 2, 4, 0, 4, 4, 4, 4);
            int[] merged = new int[3];
            int i = 0;
            board.Merged += value => merged[i++] = value;
            Assert.That(board.Move(Direction.Left), Is.True);
            Assert.That(merged, Is.EqualTo(new[] { 4, 8, 8 }));
            Assert.That(new[] { board[0], board[1], board[4], board[5] }, Is.EqualTo(new[] { 4, 4, 8, 8 }));
            Assert.That(board[board.Spawned], Is.EqualTo(2));
            Assert.That(Enumerable.Range(0, 16).Sum(index => board[index]), Is.EqualTo(26));
        }

        [TestCase(Direction.Left, 4)]
        [TestCase(Direction.Right, 7)]
        [TestCase(Direction.Up, 2)]
        [TestCase(Direction.Down, 14)]
        public void SlidesToCorrectBoundary(Direction direction, int target)
        {
            var board = Cells(0, 0, 0, 0, 0, 0, 8);
            Assert.That(board.Move(direction), Is.True);
            Assert.That(board[target], Is.EqualTo(8));
        }

        [Test]
        public void InvalidMoveDoesNotSpawn()
        {
            var board = Cells(2);
            Assert.That(board.Move(Direction.Left), Is.False);
            Assert.That(board.Spawned, Is.EqualTo(-1));
            Assert.That(board.Motions, Is.Empty);
        }

        [Test]
        public void CurseBlocksSlideAndExpires()
        {
            var board = Cells(2, 0, 8, 16, 16, 8, 4, 2, 2, 4, 8, 16, 16, 8, 4, 2);
            Assert.That(board.Curse(3), Is.EqualTo(1));
            Assert.That(board.CanMove(), Is.False);
            Assert.That(board.CanMove(true), Is.True);
            board.Tick(3);
            Assert.That(board.Move(Direction.Left), Is.True);
            Assert.That(board[1], Is.EqualTo(8));
        }

        [Test]
        public void MergeThenSummonSpendsTileWithoutSpawning()
        {
            var initial = new[] { 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            var run = new SoulSession(Level, new MinigameProgress(), new System.Random(11), initial);
            Assert.That(run.Move(Direction.Left), Is.True);
            var energy = run.Bridge.Energy;
            var spawn = run.Board.Spawned;
            Assert.That(energy, Is.GreaterThan(Level.StartingEnergy));
            Assert.That(run.Summon(0), Is.True);
            Assert.That(run.Bridge.Energy, Is.EqualTo(energy - run.Bridge.Definition(4).Cost));
            Assert.That(run.Board[0], Is.Zero);
            Assert.That(run.Board.Spawned, Is.EqualTo(spawn));
            Assert.That(run.Arena.Fighters.Single().Friendly, Is.True);
        }

        [Test]
        public void InsufficientEnergyPreservesTile()
        {
            var initial = new int[16];
            initial[0] = 2048;
            var run = new SoulSession(Level, new MinigameProgress(), new System.Random(11), initial);
            Assert.That(run.Summon(0), Is.False);
            Assert.That(run.Board[0], Is.EqualTo(2048));
        }

        [Test]
        public void DeadlockLosesWhenNoSummonIsAffordable()
        {
            int[] initial = { 512, 1024, 512, 1024, 1024, 512, 1024, 512, 512, 1024, 512, 1024, 1024, 512, 1024, 512 };
            var run = new SoulSession(Level, new MinigameProgress(), new System.Random(1), initial);
            run.StartBattle();
            Assert.That(run.Board.CanMove(), Is.False);
            run.Tick(Level.DeadlockGrace + .1f);
            Assert.That(run.Result, Is.EqualTo(RunResult.Defeat));
            Assert.That(run.RetryTip, Does.Contain("освободит клетку"));
        }

        [Test]
        public void FullFieldCanBeRecoveredBySummoning()
        {
            int[] initial = { 2, 4, 2, 4, 4, 2, 4, 2, 2, 4, 2, 4, 4, 2, 4, 2 };
            var run = new SoulSession(Level, new MinigameProgress(), new System.Random(1), initial);
            Assert.That(run.Board.CanMove(), Is.False);
            Assert.That(run.Summon(1), Is.True);
            Assert.That(run.Board.CanMove(), Is.True);
            Assert.That(run.Result, Is.EqualTo(RunResult.Playing));
        }

        [Test]
        public void BossCursesTheBoardAndArenaRewardsEnergy()
        {
            var level = UnityEngine.Object.Instantiate(Level);
            try
            {
                level.Waves = new[] { Level.Waves[^1] };
                var initial = new int[16];
                initial[0] = 32;
                initial[5] = 2;
                level.StartingEnergy = 100;
                var run = new SoulSession(level, new MinigameProgress(), new System.Random(11), initial);
                Assert.That(run.Summon(0), Is.True);
                var afterSummon = run.Bridge.Energy;
                bool curse = false;
                for (int i = 0; i < 1800 && run.Result == RunResult.Playing; i++)
                {
                    run.Tick(1 / 60f);
                    curse |= run.Board.HasCurse;
                }
                Assert.That(curse, Is.True);
                Assert.That(run.Bridge.Energy, Is.GreaterThan(afterSummon));
                Assert.That(run.Result, Is.EqualTo(RunResult.Victory));
            }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }

        [Test]
        public void IgnoringTheArenaLeadsToDefeat()
        {
            var run = new SoulSession(Level, new MinigameProgress(), new System.Random(77));
            run.StartBattle();
            for (int i = 0; i < 5000 && run.Result == RunResult.Playing; i++) run.Tick(1 / 60f);
            Assert.That(run.Result, Is.EqualTo(RunResult.Defeat));
            Assert.That(run.Arena.Health, Is.Zero);
            Assert.That(run.RetryTip, Does.Contain("скелета"));
        }

        [Test]
        public void PauseFreezesBoardCurseAndWorldClock()
        {
            var run = new SoulSession(Level, new MinigameProgress(), new System.Random(19));
            run.StartBattle();
            run.Tick(1);
            var cell = run.Board.Curse(3);
            float wave = run.Arena.NextWave;
            run.Paused = true;
            Assert.That(run.Move(Direction.Up), Is.False);
            run.Tick(2);
            Assert.That(run.Seconds, Is.EqualTo(1));
            Assert.That(run.Arena.NextWave, Is.EqualTo(wave));
            Assert.That(run.Board.CurseLeft(cell), Is.EqualTo(3));
            run.Paused = false;
            run.Tick(1);
            Assert.That(run.Board.CurseLeft(cell), Is.EqualTo(2));
            Assert.That(run.Arena.NextWave, Is.LessThan(wave));
        }

        [Test]
        public void CatalogHasIndependentModeIds()
        {
            Assert.That(Catalog.Games.Length, Is.EqualTo(4));
            Assert.That(Catalog.Games.Select(game => game.Id).Distinct().Count(), Is.EqualTo(4));
            Assert.That(Catalog.Games.Count(game => game.Available), Is.EqualTo(3));
            var blade = Catalog.Games.Single(game => game.Id == "fools-blade");
            Assert.That(blade.Available && blade.Levels.Contains(blade.TutorialLevel), Is.True);
        }

        [Test]
        public void LevelsUnlockAfterVictory()
        {
            var game = ScriptableObject.CreateInstance<MinigameDefinition>();
            var next = ScriptableObject.CreateInstance<LevelDefinition>();
            try
            {
                next.Id = "next";
                game.Levels = new[] { Level, next };
                var progress = new MinigameProgress();
                Assert.That(progress.IsUnlocked(game, 0), Is.True);
                Assert.That(progress.IsUnlocked(game, 1), Is.False);
                progress.Award(Level, 2, 60);
                progress.Award(Level, 1, 20);
                Assert.That(progress.IsUnlocked(game, 1), Is.True);
                Assert.That(progress.Record(Level.Id).Stars, Is.EqualTo(2));
                Assert.That(progress.Record(Level.Id).Score, Is.EqualTo(60));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(game);
                UnityEngine.Object.DestroyImmediate(next);
            }
        }

        [Test]
        public void SaveReloadUpgradeAndCorruptionRecovery()
        {
            var folder = Path.Combine(Path.GetTempPath(), "Genre-Test-" + Guid.NewGuid());
            try
            {
                var storage = new FileSaveStorage(folder);
                var save = new SaveService(storage);
                save.Save(new AppSettings { Layout = new LayoutSettings { Split = .58f, ControlsRight = true } });
                var progress = save.LoadProgress("soul");
                progress.Award(Level, 3, 200);
                save.Save("soul", progress);
                Assert.That(progress.Buy(true), Is.True);
                Assert.That(progress.Buy(true), Is.False);
                save.Save("soul", progress);
                Assert.That(save.LoadProgress("soul").Power, Is.EqualTo(1));
                Assert.That(save.LoadProgress("other").Currency, Is.Zero);
                Assert.That(save.LoadSettings().Layout.Split, Is.EqualTo(.58f));
                storage.Write("progress-other", "{broken JSON");
                Assert.That(save.LoadProgress("other").Attempts, Is.Zero);
                save.Reset("soul");
                Assert.That(save.LoadProgress("soul").Power, Is.Zero);
                Assert.That(save.LoadSettings().Layout.ControlsRight, Is.True);
            }
            finally { Directory.Delete(folder, true); }
        }

        [Test]
        public void AdaptiveLayoutsOnlyChangeAnchors()
        {
            var root = new GameObject("Root", typeof(RectTransform));
            try
            {
                var mechanics = Ui.Rect(root.transform, "MechanicsContainer");
                var world = Ui.Rect(root.transform, "WorldContainer");
                var tile = Ui.Rect(mechanics, "Existing tile");
                var settings = new LayoutSettings();
                var controller = new AdaptiveLayoutController();
                controller.Apply(mechanics, world, true, settings, null);
                Assert.That(controller.Mode, Is.EqualTo(GameplayLayoutMode.PortraitBottom));
                Assert.That(mechanics.anchorMax.y, Is.EqualTo(.5f));
                Assert.That(world.anchorMin.y, Is.EqualTo(.5f));
                controller.Apply(mechanics, world, false, settings, null);
                Assert.That(controller.Mode, Is.EqualTo(GameplayLayoutMode.LandscapeLeft));
                Assert.That(mechanics.anchorMax.x, Is.EqualTo(.45f));
                Assert.That(world.anchorMin.x, Is.EqualTo(.45f));
                settings.ControlsRight = true;
                settings.Split = .6f;
                controller.Apply(mechanics, world, false, settings, null);
                Assert.That(controller.Mode, Is.EqualTo(GameplayLayoutMode.LandscapeRight));
                Assert.That(mechanics.anchorMin.x, Is.EqualTo(.4f).Within(.0001f));
                Assert.That(world.anchorMax.x, Is.EqualTo(.4f).Within(.0001f));
                Assert.That(tile.parent, Is.SameAs(mechanics));
                Assert.That(tile.localScale, Is.EqualTo(Vector3.one));
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        [Test]
        public void FormationKeepsCrowdedFightersApartAndInsideArena()
        {
            var positions = new[] { .09f, .18f, .20f, .20f, .33f, .47f, .48f, .55f, .55f, .64f, .78f, .96f };
            var slots = new List<Rect>();
            new ArenaFormation().Arrange(positions, slots);
            Assert.That(slots.Count, Is.EqualTo(positions.Length));
            for (int i = 0; i < slots.Count; i++)
            {
                Assert.That(slots[i].xMin, Is.GreaterThan(.165f), "Позиция некроманта");
                Assert.That(slots[i].xMax, Is.LessThan(1));
                Assert.That(slots[i].yMin, Is.GreaterThan(0));
                Assert.That(slots[i].yMax, Is.LessThan(1));
                for (int j = i + 1; j < slots.Count; j++)
                    Assert.That(slots[i].Overlaps(slots[j]), Is.False, $"Бойцы {i} и {j}");
            }
        }

        [Test]
        public void FormationKeepsSpriteSizeWhenArmyOverflows()
        {
            var formation = new ArenaFormation();
            var slots = new List<Rect>();
            formation.Arrange(new[] { .5f }, slots);
            Vector2 singleSize = slots[0].size;
            formation.Arrange(Enumerable.Repeat(.50f, 24).ToArray(), slots);
            Assert.That(slots.Count, Is.EqualTo(24));
            var visible = slots.Where(slot => slot.width > 0).ToArray();
            Assert.That(visible.Length, Is.EqualTo(18));
            Assert.That(visible.All(slot => slot.size == singleSize), Is.True);
            for (int i = 0; i < visible.Length; i++)
                for (int j = i + 1; j < visible.Length; j++)
                    Assert.That(visible[i].Overlaps(visible[j]), Is.False);
        }

        [Test]
        public void EverySummonTierHasItsOwnSpriteAndReachesTheArena()
        {
            foreach (var level in Catalog.Games[0].Levels.Cast<SoulLevel>())
            {
                Assert.That(level.Summons.Length, Is.EqualTo(10));
                Assert.That(level.Summons.All(summon => summon.Fighter.Sprite != null), Is.True);
                Assert.That(level.Summons.Select(summon => summon.Fighter.Sprite).Distinct().Count(), Is.EqualTo(10));
            }

            var levelCopy = UnityEngine.Object.Instantiate(Level);
            try
            {
                levelCopy.StartingEnergy = 3000;
                var opening = new int[Board.Count];
                for (int i = 0; i < levelCopy.Summons.Length; i++) opening[i] = levelCopy.Summons[i].Tile;
                var run = new SoulSession(levelCopy, new MinigameProgress(), new System.Random(1), opening);
                for (int i = 0; i < levelCopy.Summons.Length; i++)
                {
                    Assert.That(run.Summon(i), Is.True);
                    Assert.That(run.Arena.Fighters[i].SummonTile, Is.EqualTo(levelCopy.Summons[i].Tile));
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(levelCopy); }
        }

        [TestCase(0, 0)]
        [TestCase(1, 4)]
        [TestCase(1, 8)]
        [TestCase(2, 0)]
        [TestCase(3, 0)]
        [TestCase(4, 0)]
        public void CampaignLevelCanBeWonWithBothVillageOpenings(int levelIndex, int firstSummon)
        {
            var level = (SoulLevel)Catalog.Games[0].Levels[levelIndex];
            var random = new System.Random(33);
            var run = new SoulSession(level, new MinigameProgress(), random);
            if (firstSummon > 0)
            {
                Assert.That(run.AwaitingFirstSummon, Is.False);
                Assert.That(Enumerable.Range(0, Board.Count).Count(i => run.Board[i] == 4), Is.EqualTo(2));
                if (firstSummon == 8) Assert.That(run.Move(Direction.Left), Is.True);
                int tile = Enumerable.Range(0, Board.Count).First(i => run.Board[i] == firstSummon);
                Assert.That(run.Summon(tile), Is.True);
                Assert.That(run.Arena.Fighters[0].Stats.Title, Is.EqualTo(firstSummon == 4 ? "Скелет" : "Скелет-мечник"));
            }
            for (int tick = 0; tick < 6000 && run.Result == RunResult.Playing; tick++)
            {
                if (tick % 10 == 0)
                {
                    var directions = new[] { Direction.Up, Direction.Left, Direction.Down, Direction.Right };
                    run.Move(directions[random.Next(directions.Length)]);
                    int best = -1;
                    int occupied = 0;
                    for (int index = 0; index < Board.Count; index++)
                    {
                        if (run.Board[index] > 0) occupied++;
                        if (run.Bridge.CanSummon(index) && (best < 0 || run.Board[index] > run.Board[best])) best = index;
                    }
                    if (best >= 0 && occupied > 2 && (run.Board[best] >= 8 || tick % 40 == 0)) run.Summon(best);
                }
                run.Tick(1 / 60f);
            }
            Assert.That(run.Result, Is.EqualTo(RunResult.Victory));
            Assert.That(run.Arena.Wave, Is.EqualTo(level.Waves.Length));
        }

        [Test]
        public void ForestOpensWithCurseAndFirstWaveAddsAnother()
        {
            var forest = (SoulLevel)Catalog.Games[0].Levels[2];
            var run = new SoulSession(forest, new MinigameProgress(), new System.Random(33));
            int openingCell = forest.OpeningCurseCell;
            Assert.That(run.Board.CurseLeft(openingCell), Is.EqualTo(forest.OpeningCurseSeconds));
            Assert.That(run.Board.CanMove(Direction.Left), Is.True);
            run.Tick(1);
            Assert.That(run.Board.CurseLeft(openingCell), Is.EqualTo(forest.OpeningCurseSeconds),
                "Стартовая блокировка ждёт первого действия.");
            Assert.That(run.Move(Direction.Left), Is.True);
            for (int i = 0; i < 395; i++) run.Tick(1 / 60f);
            Assert.That(run.Arena.Wave, Is.EqualTo(1));
            Assert.That(Enumerable.Range(0, Board.Count).Count(i => run.Board.CurseLeft(i) > 0), Is.GreaterThan(1));
            for (int i = 0; i < 40; i++) run.Tick(1 / 60f);
            Assert.That(run.Board.CurseLeft(openingCell), Is.Zero);
        }

        [Test]
        public void MonasteryVowRaisesActualCostAndEndsWithPriest()
        {
            var level = (SoulLevel)Catalog.Games[0].Levels[3];
            var run = new SoulSession(level, new MinigameProgress(), new System.Random(33));
            var skeleton = run.Bridge.Definition(4);
            Assert.That(run.Bridge.Cost(skeleton), Is.EqualTo(2));
            run.StartBattle();
            for (int i = 0; i < 220; i++) run.Tick(1 / 60f);
            Assert.That(run.Arena.SummonSurcharge, Is.EqualTo(1));
            Assert.That(run.Bridge.Cost(skeleton), Is.EqualTo(3));
            int before = run.Bridge.Energy;
            Assert.That(run.Summon(1), Is.True);
            Assert.That(run.Bridge.Energy, Is.EqualTo(before - 3));
            Assert.That(run.Summon(10), Is.False);
            Assert.That(run.Board[10], Is.EqualTo(8));

            run.Arena.Summon(new FighterStats { Health = 100, Damage = 100, Range = 1, Interval = .1f });
            for (int i = 0; i < 80; i++) run.Tick(1 / 60f);
            Assert.That(run.Arena.SummonSurcharge, Is.Zero);
            Assert.That(run.Bridge.Cost(skeleton), Is.EqualTo(2));
            Assert.That(run.Bridge.CanSummon(10), Is.True);
        }

        [Test]
        public void FortressPaladinSwitchesPhaseOnce()
        {
            var fortress = (SoulLevel)Catalog.Games[0].Levels[4];
            var level = UnityEngine.Object.Instantiate(fortress);
            try
            {
                level.OpeningSeconds = 0;
                var boss = fortress.Waves[^1].Enemies[0];
                level.Waves = new[] { new EnemyWave { Title = "Паладин", Enemies = new[] { boss } } };
                var arena = new Arena(level, 0, 0);
                int changes = 0;
                arena.FighterEnraged += fighter =>
                {
                    changes++;
                    Assert.That(fighter.Health, Is.InRange(1, (int)(boss.Health * boss.EnrageThreshold)));
                };
                arena.Summon(new FighterStats { Health = 500, Damage = 13, Range = 1, Interval = .25f });
                for (int i = 0; i < 330 && !arena.Completed; i++) arena.Tick(1 / 60f);
                Assert.That(changes, Is.EqualTo(1));
                Assert.That(arena.Completed, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }

        [Test]
        public void AllFiveStagesUseDistinctIllustrations()
        {
            var game = Catalog.Games[0];
            var levels = game.Levels.Cast<SoulLevel>().ToArray();
            Assert.That(levels.Length, Is.EqualTo(5));
            Assert.That(levels.Select(level => level.Backdrop).Distinct().Count(), Is.EqualTo(5));
            Assert.That(levels.All(level => level.Backdrop != null), Is.True);
            Assert.That(game.Preview.texture.name, Is.EqualTo("SoulCover"));
        }

        [Test]
        public void DuelistChargesOnApproachOncePerWave()
        {
            var level = UnityEngine.Object.Instantiate(Level);
            try
            {
                level.OpeningSeconds = 0;
                level.Waves = new[] { new EnemyWave { Enemies = new[]
                    { new FighterStats { Health = 250, Damage = 1, Speed = 0, Interval = 1 } } } };
                var arena = new Arena(level, 0, 0);
                var stats = level.Summons.Single(unit => unit.Tile == 8).Fighter;
                Assert.That(stats.Role, Is.EqualTo(FighterRole.Duelist));
                arena.Summon(stats, 8);
                var fighter = arena.Fighters[0];
                for (int i = 0; i < 500 && fighter.Attacks == 0; i++) arena.Tick(1 / 60f);
                Assert.That(fighter.LastAttackCharged, Is.True);
                Assert.That(fighter.AttackTarget.Health, Is.EqualTo(250 - stats.Damage - 2));
                for (int i = 0; i < 120 && fighter.Attacks < 2; i++) arena.Tick(1 / 60f);
                Assert.That(fighter.Attacks, Is.EqualTo(2));
                Assert.That(fighter.LastAttackCharged, Is.False);
            }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }

        [Test]
        public void GuardianInterceptsAnAttackAimedAtAnotherAlly()
        {
            var level = UnityEngine.Object.Instantiate(Level);
            try
            {
                level.OpeningSeconds = 0;
                level.Waves = new[] { new EnemyWave { Enemies = new[]
                    { new FighterStats { Health = 50, Damage = 8, Range = 1 } } } };
                var arena = new Arena(level, 0, 0);
                arena.Summon(level.Summons.Single(unit => unit.Tile == 4).Fighter, 4);
                arena.Summon(level.Summons.Single(unit => unit.Tile == 32).Fighter, 32);
                arena.Tick(1 / 60f);
                var ally = arena.Fighters[0];
                var guardian = arena.Fighters[1];
                Assert.That(guardian.Stats.Role, Is.EqualTo(FighterRole.Guardian));
                Assert.That(arena.Fighters[2].AttackTarget, Is.SameAs(guardian));
                Assert.That(ally.Health, Is.EqualTo(ally.Stats.Health));
                Assert.That(guardian.Health, Is.EqualTo(guardian.Stats.Health - (8 - guardian.Stats.Armor)));
                Assert.That(arena.ShieldIntercepts, Is.EqualTo(1));
                Assert.That(guardian.ShieldFlash, Is.Positive);
            }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }

        [Test]
        public void ArcherShootsFromRangeAndStepsBackFromCloseEnemy()
        {
            var level = UnityEngine.Object.Instantiate(Level);
            try
            {
                level.OpeningSeconds = 0;
                level.Waves = new[] { new EnemyWave { Enemies = new[]
                    { new FighterStats { Health = 250, Damage = 1, Speed = .09f, Range = .13f } } } };
                var arena = new Arena(level, 0, 0);
                var stats = level.Summons.Single(unit => unit.Tile == 16).Fighter;
                Assert.That(stats.Role, Is.EqualTo(FighterRole.Archer));
                arena.Summon(stats, 16);
                var archer = arena.Fighters[0];
                for (int i = 0; i < 500 && archer.Attacks == 0; i++) arena.Tick(1 / 60f);
                Assert.That(archer.Attacks, Is.EqualTo(1));
                Assert.That(archer.AttackTarget.X - archer.X, Is.GreaterThan(.15f));
                Assert.That(arena.HasActiveArcher, Is.True);
                bool retreated = false;
                for (int i = 0; i < 210 && !retreated; i++)
                {
                    float previous = archer.X;
                    arena.Tick(1 / 60f);
                    retreated = archer.X < previous;
                }
                Assert.That(retreated, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }

        [Test]
        public void TrialsHaveUniqueRewardsAndUnlockOnFirstQualifyingVictory()
        {
            var campaign = Catalog.Games[0].Levels.Cast<SoulLevel>().ToArray();
            Assert.That(campaign.All(level => level.TrialTarget > 0 && level.TrialRule != SoulTrialRule.None), Is.True);
            Assert.That(campaign.Select(level => level.TrialReward).Distinct().Count(), Is.EqualTo(5));
            var startingBoard = new int[Board.Count];
            startingBoard[0] = 8;
            startingBoard[1] = 2;
            var copy = UnityEngine.Object.Instantiate(campaign[0]);
            try
            {
                copy.StartingEnergy = 4;
                var run = new SoulSession(copy, new MinigameProgress(), new System.Random(33), startingBoard);
                Assert.That(run.TrialGoalReached, Is.False);
                Assert.That(run.Summon(0), Is.True);
                Assert.That(run.TrialGoalReached, Is.True);
                var progress = new MinigameProgress();
                Assert.That(progress.Award(copy, 2, 100), Is.False);
                Assert.That(progress.Record(copy.Id).TrialCompleted, Is.False);
                Assert.That(progress.Award(copy, 2, 100, run.TrialGoalReached), Is.True);
                Assert.That(progress.Award(copy, 2, 100, run.TrialGoalReached), Is.False);
                progress.Equipped = copy.Id;
                var loaded = JsonUtility.FromJson<MinigameProgress>(JsonUtility.ToJson(progress));
                Assert.That(loaded.Equipped, Is.EqualTo(copy.Id));
                Assert.That(loaded.Record(copy.Id).TrialCompleted, Is.True);
            }
            finally { UnityEngine.Object.DestroyImmediate(copy); }
        }

        [TestCase(30, 3)]
        [TestCase(45, 5)]
        [TestCase(60, 6)]
        [TestCase(75, 8)]
        [TestCase(100, 10)]
        public void OptionalTrialBonusAppliesOnEveryQualifyingWin(int baseReward, int bonus)
        {
            var level = ScriptableObject.CreateInstance<LevelDefinition>();
            try
            {
                level.Id = "bonus-trial";
                level.Reward = baseReward;
                level.TrialGoal = "Испытание";
                level.TrialReward = "Облик";
                var progress = new MinigameProgress();

                Assert.That(progress.Award(level, 1, 0), Is.False);
                Assert.That(progress.Currency, Is.EqualTo(baseReward));
                Assert.That(progress.Award(level, 1, 0, trialCompleted: true), Is.True);
                Assert.That(progress.Currency, Is.EqualTo(2 * baseReward + bonus));
                Assert.That(progress.Award(level, 1, 0, trialCompleted: true), Is.False);
                Assert.That(progress.Currency, Is.EqualTo(3 * baseReward + 2 * bonus));
                Assert.That(progress.Award(level, 1, 0), Is.False);
                Assert.That(progress.Currency, Is.EqualTo(4 * baseReward + 2 * bonus));
            }
            finally { UnityEngine.Object.DestroyImmediate(level); }
        }

        [TestCase(1920,1080,false)]
        [TestCase(1920,1200,false)]
        [TestCase(2340,1080,false)]
        [TestCase(2520,1080,false)]
        [TestCase(1080,1920,true)]
        [TestCase(1080,2340,true)]
        [TestCase(1080,2400,true)]
        [TestCase(1200,900,false)]
        [TestCase(900,1200,true)]
        public void DetectsLayoutForSupportedAspectRatios(int width, int height, bool portrait)
        {
            Assert.That(ScreenOrientationService.Portrait(new LayoutSettings(), new Rect(0, 0, width, height)), Is.EqualTo(portrait));
        }
    }
}

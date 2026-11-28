using System.Collections.Generic;
using System.Linq;
using GenreMashup.Core;
using GenreMashup.SnakeSurvivor;
using NUnit.Framework;
using UnityEngine;

namespace GenreMashup.Tests
{
    public sealed class SnakeSurvivorTests
    {
        private static MinigameDefinition Game => Resources.Load<MinigameCatalog>("MinigameCatalog")
            .Games.Single(game => game.Id == "snake-survivor");
        private static SurvivorLevel Yard => (SurvivorLevel)Game.Levels[0];

        private static readonly Vector2Int[] Directions =
            { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        [Test]
        public void FirstMoveDeliversAmmoGrowsSnakeAndStartsArena()
        {
            var run = new SurvivorSession(Yard, new MinigameProgress(), new System.Random(42));
            run.Tick(1);
            Assert.That(run.Elapsed, Is.Zero);
            Assert.That(run.Steer(SnakeDirection.Left), Is.False);
            Assert.That(run.Steer(SnakeDirection.Right), Is.True);
            run.Tick(1 / 60f);
            Assert.That(run.Arena.Ammo, Is.EqualTo(6));
            Assert.That(run.AmmoPickups, Is.EqualTo(1));
            Assert.That(run.Board.Body.Count, Is.EqualTo(4));
            Assert.That(run.Board.Supplies.Keys.Intersect(run.Board.Body), Is.Empty);

            for (int i = 0; i < 175; i++) run.Tick(1 / 60f);
            Assert.That(run.Arena.Shots, Is.GreaterThan(0));
        }

        [Test]
        public void TurnsAreBufferedAndImmediateReverseIsIgnored()
        {
            var board = new SnakeBoard(Yard, new System.Random(42));
            Assert.That(board.QueueTurn(SnakeDirection.Left), Is.False);
            Assert.That(board.QueueTurn(SnakeDirection.Up), Is.True);
            Assert.That(board.QueueTurn(SnakeDirection.Down), Is.False);
            Assert.That(board.QueueTurn(SnakeDirection.Left), Is.True);
            Assert.That(board.QueueTurn(SnakeDirection.Down), Is.False);
            var start = board.Body[0];

            Assert.That(board.PreviewStep(), Is.EqualTo((start + Vector2Int.up, (SnakeCollision?)null)));
            Assert.That(board.Step(out _), Is.Not.EqualTo(SnakeStep.Crashed));
            Assert.That(board.Body[0], Is.EqualTo(start + Vector2Int.up));
            Assert.That(board.PreviewStep(), Is.EqualTo((start + Vector2Int.up + Vector2Int.left, (SnakeCollision?)null)));
            Assert.That(board.Step(out _), Is.Not.EqualTo(SnakeStep.Crashed));
            Assert.That(board.Body[0], Is.EqualTo(start + Vector2Int.up + Vector2Int.left));
        }

        [Test]
        public void WallResetsLengthAndCostsAmmoWhileArenaContinues()
        {
            var run = new SurvivorSession(Yard, new MinigameProgress(), new System.Random(42));
            run.Steer(SnakeDirection.Right);
            run.Tick(.01f);
            int beforeCrash = run.Arena.Ammo;
            SnakeCollision? expectedCollision = null;
            while (!run.Recovering && run.Elapsed < 4)
            {
                beforeCrash = run.Arena.Ammo;
                expectedCollision = run.Board.PreviewStep().Collision;
                run.Tick(1 / 60f);
            }
            Assert.That(run.Crashes, Is.EqualTo(1));
            Assert.That(expectedCollision, Is.EqualTo(SnakeCollision.Border));
            Assert.That(run.Recovering, Is.True);
            Assert.That(run.Board.LastCollision, Is.EqualTo((SnakeCollision.Border,
                new Vector2Int(Yard.Columns - 1, Yard.Rows / 2))));
            Assert.That(run.RecoveryRemaining, Is.EqualTo(Yard.RecoverySeconds));
            Assert.That(run.CrashAmmoLost, Is.EqualTo(Yard.CrashAmmoLoss));
            Assert.That(run.Board.Body.Count, Is.EqualTo(3));
            Assert.That(run.Arena.Ammo, Is.LessThanOrEqualTo(beforeCrash - Yard.CrashAmmoLoss));
            Assert.That(run.Result, Is.EqualTo(RunResult.Playing));
            Assert.That(run.Steer(SnakeDirection.Up), Is.False);
            float during = run.Elapsed;
            run.Tick(.10f);
            Assert.That(run.Elapsed, Is.GreaterThan(during));
        }

        [Test]
        public void JammerBlocksAnEmptyCellAndItExpires()
        {
            var run = new SurvivorSession(Yard, new MinigameProgress(), new System.Random(42));
            run.Steer(SnakeDirection.Right);
            for (int i = 0; i < 610; i++) run.Tick(1 / 60f);
            Assert.That(run.Arena.Wave, Is.EqualTo(2));
            Assert.That(run.BlocksPlaced, Is.GreaterThan(0));
            var blocks = run.Board.Blocks;
            Assert.That(blocks.Keys.Intersect(run.Board.Supplies.Keys), Is.Empty);
            Assert.That(blocks.Keys.Intersect(run.Board.Body), Is.Empty);
            Assert.That(blocks.Values.All(value => value > 0), Is.True);
            run.Board.TickBlocks(Yard.BlockSeconds + 1);
            Assert.That(blocks, Is.Empty);
        }

        [Test]
        public void ArenaStopsFiringWithoutAmmoAndCanLose()
        {
            var run = new SurvivorSession(Yard, new MinigameProgress(), new System.Random(42));
            run.Steer(SnakeDirection.Right);
            run.Tick(.01f);
            run.Arena.LoseAmmo(100);
            for (int i = 0; i < 2000 && run.Result == RunResult.Playing; i++)
            {
                run.Arena.LoseAmmo(100);
                run.Tick(1 / 60f);
            }
            Assert.That(run.Arena.Shots, Is.Zero);
            Assert.That(run.Result, Is.EqualTo(RunResult.Defeat));
        }

        [TestCase(42, 0)]
        [TestCase(377, 0)]
        [TestCase(42, 1)]
        [TestCase(42, 2)]
        [TestCase(42, 3)]
        [TestCase(42, 4)]
        public void EvacuationCanBeReachedBySteeringForSupplies(int seed, int stage)
        {
            var level = (SurvivorLevel)Game.Levels[stage];
            var run = new SurvivorSession(level, new MinigameProgress(), new System.Random(seed));
            run.Steer(SnakeDirection.Right);
            run.Tick(1 / 60f);
            var previousHead = new Vector2Int(-1, -1);
            for (int i = 0; i <= (level.DurationSeconds + 12) * 60 && run.Result == RunResult.Playing; i++)
            {
                var head = run.Board.Body[0];
                if (!run.Recovering && head != previousHead)
                {
                    previousHead = head;
                    run.Steer(FindTurn(run, level));
                }
                run.Tick(1 / 60f);
            }
            Assert.That(run.Result, Is.EqualTo(RunResult.Victory), $"ОЗ {run.Arena.Health}; сборы {run.Pickups}");
            Assert.That(run.AmmoPickups, Is.GreaterThan(0));
            Assert.That(run.Arena.Shots, Is.GreaterThan(6));
            Assert.That(run.BlocksPlaced, Is.GreaterThan(0));
        }

        [Test]
        public void WarehouseCratesStayInPlaceAndAreExcludedFromSupplyCells()
        {
            var level = (SurvivorLevel)Game.Levels[2];
            var board = new SnakeBoard(level, new System.Random(33));
            Assert.That(board.Crates.Count, Is.GreaterThan(0));
            Assert.That(board.Crates.Any(cell => board.IsBlocked(cell)), Is.True);
            for (int i = 0; i < 4; i++) board.AddBlock();
            Assert.That(board.Blocks.Keys.Intersect(board.Crates), Is.Empty);
            Assert.That(board.Supplies.Keys.Intersect(board.Crates), Is.Empty);
            board.TickBlocks(level.BlockSeconds + 1);
            Assert.That(board.Blocks, Is.Empty);
            Assert.That(board.Crates.Count, Is.EqualTo(level.Crates.Length));
        }

        [Test]
        public void CarrierEnragesAndEvacuationWaitsForIt()
        {
            var source = (SurvivorLevel)Game.Levels[4];
            var copy = Object.Instantiate(source);
            try
            {
                copy.DurationSeconds = 1;
                copy.Waves = new[] { new SurvivorWave { StartsAt = .05f, Enemies = new[]
                    { source.Waves.Last().Enemies.Single(enemy => enemy.Kind == ZombieKind.Boss) } } };
                var run = new SurvivorSession(copy, new MinigameProgress(), new System.Random(11));
                int changes = 0;
                run.Arena.BossEnraged += () => changes++;
                run.Arena.Shield(50);
                run.Arena.AddAmmo(50);
                run.Steer(SnakeDirection.Right);
                for (int i = 0; i < 72; i++) run.Tick(1 / 60f);
                Assert.That(run.Elapsed, Is.GreaterThan(copy.DurationSeconds));
                Assert.That(run.Result, Is.EqualTo(RunResult.Playing));
                Assert.That(run.Arena.Boss, Is.Not.Null);
                for (int i = 0; i < 1000 && run.Result == RunResult.Playing; i++) run.Tick(1 / 60f);
                Assert.That(changes, Is.EqualTo(1));
                Assert.That(run.Arena.BossDefeated, Is.True);
                Assert.That(run.BlocksPlaced, Is.GreaterThan(1));
                Assert.That(run.Result, Is.EqualTo(RunResult.Victory));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void SnakeCampaignHasFiveIllustratedArenasAndFourOptionalTrials()
        {
            var levels = Game.Levels.Cast<SurvivorLevel>().ToArray();
            Assert.That(levels.Length, Is.EqualTo(5));
            Assert.That(levels.Select(level => level.Backdrop).Distinct().Count(), Is.EqualTo(5));
            Assert.That(levels.All(level => level.Backdrop != null), Is.True);
            Assert.That(levels.Skip(1).All(level => level.TrialBonus(true) > 0 && !string.IsNullOrEmpty(level.TrialGoal)), Is.True);
            Assert.That(levels[^1].Boss, Is.Not.Null);
        }

        private static SnakeDirection FindTurn(SurvivorSession run, SurvivorLevel level)
        {
            var board = run.Board;
            var head = board.Body[0];
            var queue = new Queue<(Vector2Int Cell, int First, int Distance)>();
            var visited = new HashSet<Vector2Int>(board.Body) { head };
            visited.UnionWith(board.Blocks.Keys);
            visited.UnionWith(board.Crates);
            for (int i = 0; i < Directions.Length; i++)
            {
                var next = head + Directions[i];
                if (i == ((int)board.Direction + 2) % 4 || !Inside(next) || !visited.Add(next)) continue;
                queue.Enqueue((next, i, 1));
            }
            if (queue.Count == 0) return board.Direction;
            int best = queue.Peek().First;
            int bestValue = int.MinValue;
            while (queue.Count > 0)
            {
                var (cell, first, distance) = queue.Dequeue();
                if (board.Supplies.TryGetValue(cell, out var supply))
                {
                    int value = supply.Kind switch
                    {
                        Supply.Ammo => run.Arena.Ammo < 6 ? 36 : 23,
                        Supply.Medkit => run.Arena.Health < run.Arena.MaxHealth - 3 ? 36 : 7,
                        Supply.Shield => 21,
                        _ => 19
                    };
                    if (value - distance * 2 > bestValue) { best = first; bestValue = value - distance * 2; }
                }
                foreach (var direction in Directions)
                {
                    var next = cell + direction;
                    if (Inside(next) && visited.Add(next)) queue.Enqueue((next, first, distance + 1));
                }
            }
            return (SnakeDirection)best;
            bool Inside(Vector2Int p) => p.x >= 0 && p.x < level.Columns && p.y >= 0 && p.y < level.Rows;
        }
    }
}

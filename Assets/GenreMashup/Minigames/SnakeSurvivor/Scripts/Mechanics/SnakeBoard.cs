using System;
using System.Collections.Generic;
using UnityEngine;

namespace GenreMashup.SnakeSurvivor
{
    public enum SnakeDirection { Right, Up, Left, Down }
    public enum SnakeStep { Moved, PickedUp, Crashed }
    public enum SnakeCollision { Border, Body, Crate, Block }

    public sealed class SnakeBoard
    {
        private static readonly Vector2Int[] Vectors =
            { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        private readonly System.Random _random;
        private readonly SurvivorLevel _level;
        private readonly List<Vector2Int> _body = new();
        private readonly List<Vector2Int> _free = new();
        private readonly Dictionary<Vector2Int, SupplyRules> _supplies = new();
        private readonly Dictionary<Vector2Int, float> _blocks = new();
        private readonly HashSet<Vector2Int> _crates = new();
        private readonly List<Vector2Int> _blockKeys = new();
        private readonly Queue<SnakeDirection> _turns = new(2);
        private SnakeDirection _lastQueued;
        private int _growth;
        public IReadOnlyList<Vector2Int> Body => _body;
        public IReadOnlyDictionary<Vector2Int, SupplyRules> Supplies => _supplies;
        public IReadOnlyDictionary<Vector2Int, float> Blocks => _blocks;
        public IReadOnlyCollection<Vector2Int> Crates => _crates;
        public int Revision { get; private set; }
        public SnakeDirection Direction { get; private set; }
        public (SnakeCollision Cause, Vector2Int Cell) LastCollision { get; private set; }

        public SnakeBoard(SurvivorLevel level, System.Random random)
        {
            _level = level;
            _random = random;
            Reset();
            var start = _body[0] + Vector2Int.right;
            if (level.Crates != null)
                foreach (var crate in level.Crates)
                    if (Inside(crate) && crate != start && !_body.Contains(crate)) _crates.Add(crate);
            var ammo = Array.Find(_level.Supplies, item => item.Kind == Supply.Ammo);
            if (ammo != null) _supplies[start] = ammo;
            Refill();
        }

        public bool QueueTurn(SnakeDirection direction)
        {
            var last = _turns.Count > 0 ? _lastQueued : Direction;
            if (_turns.Count == 2 || last == direction || ((int)last + 2) % 4 == (int)direction) return false;
            _lastQueued = direction;
            _turns.Enqueue(direction);
            return true;
        }

        public (Vector2Int Cell, SnakeCollision? Collision) PreviewStep() => PreviewStep(out _, out _);

        private (Vector2Int Cell, SnakeCollision? Collision) PreviewStep(out SupplyRules item, out int growth)
        {
            var direction = _turns.Count > 0 ? _turns.Peek() : Direction;
            var next = _body[0] + Vectors[(int)direction];
            _supplies.TryGetValue(next, out item);
            growth = _growth + (item?.Growth ?? 0);
            return (next, CollisionAt(next, growth));
        }

        public SnakeStep Step(out SupplyRules picked)
        {
            var (next, collision) = PreviewStep(out picked, out int growth);
            if (_turns.Count > 0) Direction = _turns.Dequeue();
            if (collision.HasValue)
            {
                LastCollision = (collision.Value, collision == SnakeCollision.Border ? _body[0] : next);
                picked = null;
                return SnakeStep.Crashed;
            }

            Revision++;
            _body.Insert(0, next);
            if (growth == 0) _body.RemoveAt(_body.Count - 1);
            _growth = Math.Max(0, growth - 1);
            if (picked == null) return SnakeStep.Moved;
            _supplies.Remove(next);
            Refill();
            return SnakeStep.PickedUp;
        }

        private SnakeCollision? CollisionAt(Vector2Int cell, int growth)
        {
            if (!Inside(cell)) return SnakeCollision.Border;
            int existing = _body.IndexOf(cell);
            if (existing >= 0 && (growth > 0 || existing < _body.Count - 1)) return SnakeCollision.Body;
            if (_crates.Contains(cell)) return SnakeCollision.Crate;
            if (_blocks.ContainsKey(cell)) return SnakeCollision.Block;
            return null;
        }

        public void Reset()
        {
            Revision++;
            _body.Clear();
            _turns.Clear();
            _growth = 0;
            Direction = SnakeDirection.Right;
            var head = new Vector2Int(3, _level.Rows / 2);
            for (int i = 0; i < 3; i++)
            {
                var cell = head + Vector2Int.left * i;
                _body.Add(cell);
                _blocks.Remove(cell);
                _supplies.Remove(cell);
            }
        }

        public void Refill()
        {
            foreach (var item in _level.Supplies)
            {
                bool onBoard = false;
                foreach (var existing in _supplies.Values)
                    if (existing.Kind == item.Kind) { onBoard = true; break; }
                if (onBoard) continue;
                ChooseFree(item.Kind == Supply.Ammo ? 6 : int.MaxValue, avoidNextSteps: false);
                if (_free.Count == 0 && item.Kind == Supply.Ammo) ChooseFree(int.MaxValue, avoidNextSteps: false);
                if (_free.Count > 0) _supplies[_free[_random.Next(_free.Count)]] = item;
            }
        }

        public bool IsBlocked(Vector2Int cell) => _crates.Contains(cell) || _blocks.ContainsKey(cell);

        public bool AddBlock()
        {
            if (_blocks.Count >= 6) return false;
            ChooseFree(5, avoidNextSteps: true);
            if (_free.Count == 0) return false;
            _blocks[_free[_random.Next(_free.Count)]] = _level.BlockSeconds;
            Revision++;
            return true;
        }

        public void TickBlocks(float seconds)
        {
            _blockKeys.Clear();
            _blockKeys.AddRange(_blocks.Keys);
            foreach (var cell in _blockKeys)
            {
                float left = _blocks[cell] - seconds;
                if (Mathf.CeilToInt(left) != Mathf.CeilToInt(_blocks[cell])) Revision++;
                if (left <= 0) _blocks.Remove(cell);
                else _blocks[cell] = left;
            }
        }

        private void ChooseFree(int radius, bool avoidNextSteps)
        {
            _free.Clear();
            var head = _body[0];
            var next = Vectors[(int)Direction];
            for (int y = 0; y < _level.Rows; y++)
                for (int x = 0; x < _level.Columns; x++)
                {
                    var cell = new Vector2Int(x, y);
                    int distance = Math.Abs(head.x - x) + Math.Abs(head.y - y);
                    if (distance > radius || _body.Contains(cell) || _supplies.ContainsKey(cell) || IsBlocked(cell)) continue;
                    if (avoidNextSteps && (distance < 2 || cell == head + next * 2)) continue;
                    _free.Add(cell);
                }
        }

        private bool Inside(Vector2Int cell) =>
            cell.x >= 0 && cell.y >= 0 && cell.x < _level.Columns && cell.y < _level.Rows;
    }
}

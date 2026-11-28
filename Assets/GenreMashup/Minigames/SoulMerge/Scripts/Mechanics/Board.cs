using System;
using System.Collections.Generic;

namespace GenreMashup.SoulMerge
{
    public enum Direction { Left, Right, Up, Down }

    public readonly struct TileMotion
    {
        public readonly int From, To;
        public readonly bool Merged;
        public TileMotion(int from, int to, bool merged) { From = from; To = to; Merged = merged; }
    }

    public sealed class Board
    {
        public const int Side = 4, Count = Side * Side;
        private static readonly Direction[] Directions = (Direction[])Enum.GetValues(typeof(Direction));
        private readonly int[] _cells = new int[Count];
        private readonly float[] _curse = new float[Count];
        private readonly int[] _sources = new int[Side];
        private readonly int[] _open = new int[Count];
        private readonly List<TileMotion> _motions = new(Count);
        private readonly Random _random;
        private readonly float _chanceOfFour;
        public int this[int index] => _cells[index];
        public IReadOnlyList<TileMotion> Motions => _motions;
        public int Spawned { get; private set; } = -1;
        public bool HasCurse => Array.Exists(_curse, duration => duration > 0);
        public event Action<int> Merged;

        public Board(Random random, float chanceOfFour, int[] initial = null)
        {
            _random = random;
            _chanceOfFour = chanceOfFour;
            if (initial != null)
            {
                if (initial.Length != Count) throw new ArgumentException("Поле должно содержать 16 клеток.", nameof(initial));
                initial.CopyTo(_cells, 0);
            }
            else { Spawn(); Spawn(); }
        }

        public float CurseLeft(int index) => _curse[index];
        public void Tick(float seconds)
        {
            for (int i = 0; i < Count; i++) _curse[i] = Math.Max(0, _curse[i] - seconds);
        }

        public int Curse(float seconds)
        {
            int count = 0;
            for (int i = 0; i < Count; i++)
                if (_cells[i] == 0 && _curse[i] <= 0) _open[count++] = i;
            if (count == 0) return -1;
            int index = _open[_random.Next(count)];
            SetCurse(index, seconds);
            return index;
        }

        public void SetCurse(int index, float seconds)
        {
            if (index >= 0 && index < Count && _cells[index] == 0 && seconds > 0)
                _curse[index] = Math.Max(_curse[index], seconds);
        }

        public void Consume(int index) => _cells[index] = 0;

        public bool CanMove(bool ignoreCurse = false)
        {
            foreach (var direction in Directions)
                if (Slide(direction, false, ignoreCurse)) return true;
            return false;
        }

        public bool CanMove(Direction direction) => Slide(direction, false, false);

        public bool Move(Direction direction)
        {
            _motions.Clear();
            Spawned = -1;
            if (!Slide(direction, false, false)) return false;
            Slide(direction, true, false);
            Spawn();
            return true;
        }

        private int Spawn()
        {
            int count = 0;
            for (int i = 0; i < Count; i++)
                if (_cells[i] == 0 && _curse[i] <= 0) _open[count++] = i;
            if (count == 0) return -1;
            Spawned = _open[_random.Next(count)];
            _cells[Spawned] = _random.NextDouble() < _chanceOfFour ? 4 : 2;
            return Spawned;
        }

        private bool Slide(Direction direction, bool apply, bool ignoreCurse)
        {
            for (int line = 0; line < Side; line++)
            {
                int first = 0;
                while (first < Side)
                {
                    if (!ignoreCurse && _curse[Index(direction, line, first)] > 0) { first++; continue; }
                    int end = first;
                    int count = 0;
                    while (end < Side)
                    {
                        int at = Index(direction, line, end);
                        if (!ignoreCurse && _curse[at] > 0) break;
                        if (_cells[at] != 0) _sources[count++] = at;
                        end++;
                    }
                    if (Pack(direction, line, first, end, count, apply) && !apply) return true;
                    first = end;
                }
            }
            return false;
        }

        private bool Pack(Direction direction, int line, int first, int end, int count, bool apply)
        {
            int write = first;
            for (int read = 0; read < count; read++)
            {
                int from = _sources[read];
                int to = Index(direction, line, write++);
                int value = _cells[from];
                bool merge = read + 1 < count && value < 2048 && value == _cells[_sources[read + 1]];
                if (!apply && (from != to || merge)) return true;
                if (!apply) continue;
                if (from != to) _cells[from] = 0;
                _motions.Add(new TileMotion(from, to, merge));
                if (merge)
                {
                    int next = _sources[++read];
                    _cells[next] = 0;
                    _motions.Add(new TileMotion(next, to, true));
                    value *= 2;
                    Merged?.Invoke(value);
                }
                _cells[to] = value;
            }
            for (; apply && write < end; write++) _cells[Index(direction, line, write)] = 0;
            return false;
        }

        private static int Index(Direction direction, int line, int offset) => direction switch
        {
            Direction.Left => line * Side + offset,
            Direction.Right => line * Side + Side - 1 - offset,
            Direction.Up => offset * Side + line,
            _ => (Side - 1 - offset) * Side + line
        };
    }
}

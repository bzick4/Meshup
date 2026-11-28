using System.Collections.Generic;
using UnityEngine;

namespace GenreMashup.SoulMerge
{
    public sealed class ArenaFormation
    {
        private const int Rows = 3;
        private const int Columns = 6;
        private const float Left = .17f;
        private const float ColumnWidth = .136f;
        private const float RowHeight = .203f;
        private readonly bool[] _occupied = new bool[Rows * Columns];

        // Размер клетки постоянен. При переполнении лишние бойцы представлены счётчиком.
        public void Arrange(IReadOnlyList<float> positions, List<Rect> slots)
        {
            System.Array.Clear(_occupied, 0, _occupied.Length);
            slots.Clear();
            foreach (float position in positions)
            {
                int best = -1;
                float bestDistance = float.MaxValue;
                for (int slot = 0; slot < _occupied.Length; slot++)
                {
                    if (_occupied[slot]) continue;
                    int row = slot / Columns;
                    float center = Left + (slot % Columns + .5f) * ColumnWidth;
                    float distance = Mathf.Abs(position - center) + row * .017f;
                    if (distance >= bestDistance) continue;
                    best = slot;
                    bestDistance = distance;
                }
                if (best < 0)
                {
                    slots.Add(Rect.zero);
                    continue;
                }

                _occupied[best] = true;
                float x = Left + best % Columns * ColumnWidth;
                float y = .04f + best / Columns * RowHeight;
                slots.Add(new Rect(x + .006f, y, .124f, .185f));
            }
        }
    }
}

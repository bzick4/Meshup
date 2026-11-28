using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.SnakeSurvivor
{
    [AddComponentMenu("")]
    public sealed class SnakeBodyGraphic : MaskableGraphic
    {
        private static readonly Vector2[] Directions = { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
        private static readonly Color32 Edge = new(17, 65, 53, 255);
        private static readonly Color32 Tail = new(41, 133, 101, 255);
        private static readonly Color32 Scales = new(96, 221, 152, 255);
        private static readonly Color32 Face = new(141, 246, 176, 255);
        private static readonly Color32 Eyes = new(12, 36, 33, 255);
        private SnakeBoard _board;
        private int _columns, _rows;
        private Vector2Int _pickupCell;
        private Color _pickupColor;
        private float _pickupProgress = 1;
        private Vector2Int? _crashCell;
        private (Vector2Int Cell, SnakeCollision? Collision)? _stepPreview;

        public void SetStepPreview((Vector2Int Cell, SnakeCollision? Collision)? preview)
        {
            if (_stepPreview == preview) return;
            _stepPreview = preview;
            SetVerticesDirty();
        }

        public void SetCrashMarker(Vector2Int? cell)
        {
            if (_crashCell == cell) return;
            _crashCell = cell;
            SetVerticesDirty();
        }

        public void BeginPickup(Vector2Int cell, Color color)
        {
            _pickupCell = cell;
            _pickupColor = color;
            _pickupProgress = 0;
            SetVerticesDirty();
        }

        public void SetPickupProgress(float progress)
        {
            if (_pickupProgress == progress) return;
            _pickupProgress = progress;
            SetVerticesDirty();
        }

        public void Initialize(SnakeBoard board, int columns, int rows)
        {
            _board = board;
            _columns = columns;
            _rows = rows;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (_board == null || _board.Body.Count == 0) return;

            var rect = rectTransform.rect;
            var pitch = new Vector2(rect.width / _columns, rect.height / _rows);
            float size = Mathf.Min(pitch.x, pitch.y);
            if (size <= 0) return;

            Vector2 Center(Vector2Int cell) => rect.min + Vector2.Scale(pitch, new Vector2(cell.x + .5f, cell.y + .5f));

            if (_pickupProgress < 1)
                DrawPickup(vertices, Center(_pickupCell), size);

            var body = _board.Body;
            for (int i = body.Count - 1; i > 0; i--)
            {
                var from = Center(body[i]);
                var to = Center(body[i - 1]);
                var bridgeSize = new Vector2(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y));
                var middle = (from + to) * .5f;
                AddBox(vertices, middle, bridgeSize + Vector2.one * (.58f * size), Edge);
                AddBox(vertices, middle, bridgeSize + Vector2.one * (.40f * size),
                    Color32.Lerp(Scales, Tail, i / (float)body.Count));
            }

            for (int i = body.Count - 1; i > 0; i--)
            {
                var center = Center(body[i]);
                float progress = i / (float)body.Count;
                float width = Mathf.Lerp(.76f, .59f, progress) * size;
                AddPlate(vertices, center, width, .13f * size, Edge);
                AddPlate(vertices, center, width - .095f * size, .10f * size, Color32.Lerp(Scales, Tail, progress));
            }

            var head = Center(body[0]);
            AddPlate(vertices, head, .89f * size, .17f * size, Edge);
            AddPlate(vertices, head, .77f * size, .14f * size, Face);
            var forward = Directions[(int)_board.Direction];
            var across = new Vector2(-forward.y, forward.x);
            var eyeLine = head + forward * (.20f * size);
            var eyeSize = Vector2.one * (.12f * size);
            AddBox(vertices, eyeLine + across * (.19f * size), eyeSize, Eyes);
            AddBox(vertices, eyeLine - across * (.19f * size), eyeSize, Eyes);
            if (_stepPreview.HasValue)
            {
                var (cell, collision) = _stepPreview.Value;
                Vector2 target = Center(cell);
                if (collision == SnakeCollision.Border)
                {
                    Vector2 exit = (target - head).normalized;
                    var edgeSize = new Vector2(exit.x == 0 ? .72f : .10f, exit.y == 0 ? .72f : .10f) * size;
                    AddBox(vertices, head + exit * (.45f * size), edgeSize, new Color32(255, 112, 105, 255));
                }
                else
                {
                    Color32 marker = collision.HasValue ? new(255, 138, 115, 255) : new(187, 225, 207, 220);
                    DrawStepCorners(vertices, target, size, marker);
                }
            }

            if (_crashCell.HasValue)
                DrawMarker(vertices, Center(_crashCell.Value), .44f * size, .93f * size, .10f * size,
                    new Color32(255, 112, 105, 255));
        }

        private static void DrawStepCorners(VertexHelper vertices, Vector2 center, float size, Color32 color)
        {
            float edge = .445f * size;
            float arm = .19f * size;
            float thickness = .07f * size;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    var corner = center + new Vector2(x, y) * edge;
                    AddBox(vertices, corner - Vector2.right * (x * arm * .32f), new Vector2(arm, thickness), color);
                    AddBox(vertices, corner - Vector2.up * (y * arm * .32f), new Vector2(thickness, arm), color);
                }
            }
        }

        private void DrawPickup(VertexHelper vertices, Vector2 center, float size)
        {
            float reach = Mathf.Lerp(.40f, .49f, _pickupProgress) * size;
            float width = .95f * size;
            float thickness = Mathf.Lerp(.11f, .035f, _pickupProgress) * size;
            Color color = _pickupColor;
            color.a = 1 - _pickupProgress;
            DrawMarker(vertices, center, reach, width, thickness, color);
        }

        private static void DrawMarker(VertexHelper vertices, Vector2 center, float reach, float width, float thickness, Color32 color)
        {
            var horizontal = new Vector2(width, thickness);
            var vertical = new Vector2(thickness, width);
            AddBox(vertices, center + Vector2.up * reach, horizontal, color);
            AddBox(vertices, center + Vector2.down * reach, horizontal, color);
            AddBox(vertices, center + Vector2.left * reach, vertical, color);
            AddBox(vertices, center + Vector2.right * reach, vertical, color);
        }

        private static void AddBox(VertexHelper vertices, Vector2 center, Vector2 size, Color32 color)
        {
            var half = size * .5f;
            int index = vertices.currentVertCount;
            AddVertex(vertices, center - half, color);
            AddVertex(vertices, center + new Vector2(-half.x, half.y), color);
            AddVertex(vertices, center + half, color);
            AddVertex(vertices, center + new Vector2(half.x, -half.y), color);
            vertices.AddTriangle(index, index + 1, index + 2);
            vertices.AddTriangle(index, index + 2, index + 3);
        }

        private static void AddPlate(VertexHelper vertices, Vector2 center, float width, float cut, Color32 color)
        {
            float edge = width * .5f;
            float corner = edge - cut;
            int index = vertices.currentVertCount;
            AddVertex(vertices, center + new Vector2(-corner, -edge), color);
            AddVertex(vertices, center + new Vector2(-edge, -corner), color);
            AddVertex(vertices, center + new Vector2(-edge, corner), color);
            AddVertex(vertices, center + new Vector2(-corner, edge), color);
            AddVertex(vertices, center + new Vector2(corner, edge), color);
            AddVertex(vertices, center + new Vector2(edge, corner), color);
            AddVertex(vertices, center + new Vector2(edge, -corner), color);
            AddVertex(vertices, center + new Vector2(corner, -edge), color);
            for (int i = 1; i < 7; i++) vertices.AddTriangle(index, index + i, index + i + 1);
        }

        private static void AddVertex(VertexHelper vertices, Vector2 position, Color32 color) =>
            vertices.AddVert(position, color, Vector2.zero);
    }
}

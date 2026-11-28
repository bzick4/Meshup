using System;
using GenreMashup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.SnakeSurvivor
{
    public sealed class SnakeBoardView
    {
        private static readonly string[] Arrows = { "→", "↑", "←", "↓" };
        private static readonly Color Mint = new(.38f, .98f, .67f);
        private static readonly Color Crash = new(1f, .53f, .49f);
        private static readonly Color Amber = new(1f, .73f, .30f);
        private static readonly Color Hazard = new(.48f, .22f, .65f);
        private static readonly Color HazardEdge = new(.82f, .57f, 1f);
        private static readonly Color TileDark = new(.08f, .14f, .16f);
        private static readonly Color HeadTile = new(.28f, .64f, .47f);
        private static readonly Color BodyTile = new(.13f, .38f, .30f);
        private static readonly Color TileLight = new(.095f, .16f, .18f);
        private readonly SurvivorLevel _level;
        private readonly SurvivorSession _session;
        private readonly RectTransform _grid;
        private readonly Image[] _cells;
        private readonly Button[] _controls = new Button[4];
        private readonly TMP_Text[] _labels = new TMP_Text[10];
        private readonly TMP_Text _hint, _stock;
        private readonly SnakeBodyGraphic _body;
        private readonly Image[] _hazardStripes = new Image[10];
        private const float PickupPulseSeconds = .42f;
        private const float PickupHintSeconds = 2.3f;
        private int _labelCount, _lastBoardRevision = -1;
        private float _pickupTime = -PickupHintSeconds;
        private string _pickupNotice;
        private Color _pickupColor;

        public SnakeBoardView(RectTransform panel, SurvivorLevel level, SurvivorSession session,
            Action<SnakeDirection> steer, Action<SnakeDirection> swipe)
        {
            _level = level;
            _session = session;
            var header = Ui.Fill(panel, "Ресурсы змейки", Ui.Ink).rectTransform;
            Ui.Place(header, .024f, .904f, .976f, .992f);
            _stock = Ui.Text(header, "", 38, Mint);
            _stock.fontStyle = FontStyles.Bold;
            var well = Ui.Rect(panel, "Вместилище сетки");
            Ui.Place(well, .022f, .292f, .978f, .90f);
            var frame = Ui.Fill(well, "Рамка поля", new Color(.25f, .38f, .40f)).rectTransform;
            GameplayViewportController.Fit(frame, (float)level.Columns / level.Rows);
            var rim = Ui.Fill(frame, "Кромка поля", new Color(.13f, .23f, .25f)).rectTransform;
            Ui.Place(rim, .007f, .005f, .993f, .995f);
            _grid = Ui.Fill(frame, "Поле змейки", Ui.Ink, true).rectTransform;
            Ui.Place(_grid, .023f, .023f, .977f, .977f);
            _grid.gameObject.AddComponent<SurvivorSwipe>().Steer = swipe;
            _cells = new Image[level.Columns * level.Rows];
            for (int y = 0; y < level.Rows; y++)
                for (int x = 0; x < level.Columns; x++)
                {
                    var cell = Ui.Fill(_grid, $"Клетка {x}:{y}", Ui.Plate);
                    PlaceCell(cell.rectTransform, new Vector2Int(x, y), 1);
                    _cells[y * level.Columns + x] = cell;
                }
            var bodyLayer = Ui.Rect(_grid, "Змейка");
            Ui.Place(bodyLayer, 0, 0, 1, 1);
            _body = bodyLayer.gameObject.AddComponent<SnakeBodyGraphic>();
            _body.raycastTarget = false;
            _body.Initialize(session.Board, level.Columns, level.Rows);
            for (int i = 0; i < _hazardStripes.Length; i++)
                _hazardStripes[i] = Ui.Fill(_grid, "Кромка помехи", HazardEdge);
            for (int i = 0; i < _labels.Length; i++)
            {
                _labels[i] = Ui.Text(_grid, "", 32, Ui.Ink);
                _labels[i].fontStyle = FontStyles.Bold;
            }

            var order = new[] { SnakeDirection.Left, SnakeDirection.Up, SnakeDirection.Down, SnakeDirection.Right };
            for (int i = 0; i < order.Length; i++)
            {
                var direction = order[i];
                _controls[(int)direction] = Ui.ButtonAt(panel, Arrows[(int)direction], () => steer(direction),
                    .025f + i * .24f, .194f, .25f + i * .24f, .285f, size: 47);
            }

            _hint = Ui.Text(panel, "", 34, Ui.Paper);
            Ui.Place(_hint.rectTransform, .025f, .115f, .975f, .19f);
            BuildSupplyLegend(panel);
            session.PickedUp += ShowPickup;
        }

        private void ShowPickup(Supply supply)
        {
            _pickupTime = _session.Elapsed;
            _pickupNotice = _session.Notice;
            _pickupColor = SupplyTag(supply).Color;
            _body.BeginPickup(_session.Board.Body[0], _pickupColor);
        }

        public void Refresh()
        {
            if (_lastBoardRevision != _session.Board.Revision)
            {
                _lastBoardRevision = _session.Board.Revision;
                RefreshGrid();
            }
            bool ready = !_session.Started;
            var right = _controls[(int)SnakeDirection.Right];
            right.image.color = ready ? Mint : Ui.Plate;
            right.GetComponentInChildren<TMP_Text>().color = ready ? Ui.Ink : Ui.Paper;
            _stock.text = $"Длина  {_session.Board.Body.Count}    ·    Сборы  {_session.Pickups}    ·    Счёт  {_session.Score}";
            foreach (var control in _controls)
                control.interactable = !_session.Recovering;
            _body.SetStepPreview(_session.Recovering ? null : _session.Board.PreviewStep());
            _body.SetCrashMarker(_session.Recovering ? _session.Board.LastCollision.Cell : (Vector2Int?)null);
            if (_session.Recovering) _pickupTime = -PickupHintSeconds;
            float sincePickup = _session.Elapsed - _pickupTime;
            _body.SetPickupProgress(_session.Recovering ? 1 : Mathf.Clamp01(sincePickup / PickupPulseSeconds));
            bool showPickup = sincePickup < PickupHintSeconds && !_session.Recovering && _session.Board.Blocks.Count == 0;
            _hint.color = _session.Recovering ? Crash : showPickup ? _pickupColor : Ui.Paper;
            _hint.text = ready ? "Нажмите → или свайпните вправо к жёлтым патронам." :
                _session.Recovering ? RecoveryHint() :
                _session.Board.Blocks.Count > 0 ? "Фиолетовые клетки перекрыты. Сверните и дождитесь таймера." :
                showPickup ? _pickupNotice :
                _session.Arena.Ammo == 0 ? "На арене нет патронов. Соберите жёлтую клетку «П»." :
                _session.Board.Crates.Count > 0 ? "Серые клетки — ящики. Обходите их." :
                "Метка на сетке показывает следующий шаг змейки.";
        }

        private string RecoveryHint()
        {
            float remaining = Mathf.Ceil(_session.RecoveryRemaining * 10) / 10;
            string delay = remaining.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
            string loss = _session.CrashAmmoLost > 0 ? $" · −{_session.CrashAmmoLost} патр." : "";
            return $"{_session.CrashReason}{loss}\nУправление через {delay} с";
        }

        private void BuildSupplyLegend(RectTransform panel)
        {
            var legend = Ui.Rect(panel, "Что дают припасы");
            Ui.Place(legend, .025f, .008f, .975f, .109f);

            foreach (var supply in _level.Supplies)
            {
                var (symbol, color) = SupplyTag(supply.Kind);
                int index = (int)supply.Kind;
                float x = index % 2 * .505f;
                float y = index / 2 == 0 ? .53f : 0;
                var row = Ui.Fill(legend, supply.Kind.ToString(), Ui.Ink).rectTransform;
                Ui.Place(row, x, y, x + .495f, y + .47f);
                var badge = Ui.Fill(row, "Буква", color).rectTransform;
                Ui.Place(badge, .02f, .07f, .15f, .93f);
                var glyph = Ui.Text(badge, symbol, 29, Ui.Ink);
                glyph.fontStyle = FontStyles.Bold;

                string description = supply.Kind switch
                {
                    Supply.Ammo => $"Патроны · +{supply.Amount}",
                    Supply.Medkit => $"Аптечка · до +{supply.Amount} ОЗ",
                    Supply.Shield => $"Щит · защита {supply.Amount} с",
                    _ => $"Граната · {supply.Amount} урона рядом"
                };
                var text = Ui.Text(row, description, 27, Ui.Paper, TextAlignmentOptions.MidlineLeft);
                Ui.Place(text.rectTransform, .18f, .02f, .98f, .98f);
            }
        }

        private static (string Symbol, Color Color) SupplyTag(Supply supply) => supply switch
        {
            Supply.Ammo => ("П", Amber),
            Supply.Medkit => ("+", new Color(1, .48f, .49f)),
            Supply.Shield => ("Щ", new Color(.44f, .89f, 1)),
            _ => ("Г", Mint)
        };

        private void RefreshGrid()
        {
            _labelCount = 0;
            for (int i = 0; i < _cells.Length; i++)
            {
                int parity = (i / _level.Columns + i % _level.Columns) % 2;
                Tint(_cells[i], parity == 0 ? TileDark : TileLight);
            }

            foreach (var crate in _session.Board.Crates)
                Tint(Cell(crate), new Color(.43f, .45f, .48f));
            foreach (var entry in _session.Board.Supplies)
            {
                var (symbol, color) = SupplyTag(entry.Value.Kind);
                Tint(Cell(entry.Key), color);
                Tag(entry.Key, symbol, Ui.Ink);
            }
            int stripeCount = 0;
            foreach (var block in _session.Board.Blocks)
            {
                Tint(Cell(block.Key), Hazard);
                if (stripeCount < _hazardStripes.Length)
                {
                    var stripe = _hazardStripes[stripeCount++];
                    var cell = block.Key;
                    Ui.Place(stripe.rectTransform, (cell.x + .13f) / _level.Columns, (cell.y + .13f) / _level.Rows,
                        (cell.x + .87f) / _level.Columns, (cell.y + .22f) / _level.Rows);
                }
                Tag(block.Key, Mathf.CeilToInt(block.Value).ToString(), Ui.Paper);
            }

            var body = _session.Board.Body;
            for (int i = 1; i < body.Count; i++)
                Tint(Cell(body[i]), BodyTile);
            Tint(Cell(body[0]), HeadTile);

            for (int i = 0; i < _hazardStripes.Length; i++) _hazardStripes[i].enabled = i < stripeCount;
            for (int i = 0; i < _labels.Length; i++) _labels[i].enabled = i < _labelCount;
            _body.SetVerticesDirty();
        }

        private Image Cell(Vector2Int cell) => _cells[cell.y * _level.Columns + cell.x];

        private static void Tint(Image image, Color color)
        {
            if (image.color != color) image.color = color;
        }

        private void Tag(Vector2Int cell, string text, Color color)
        {
            if (_labelCount >= _labels.Length) return;
            var label = _labels[_labelCount++];
            PlaceCell(label.rectTransform, cell, 0);
            label.text = text;
            label.color = color;
        }

        private void PlaceCell(RectTransform rect, Vector2Int cell, float inset) =>
            Ui.Place(rect, cell.x / (float)_level.Columns, cell.y / (float)_level.Rows,
                (cell.x + 1f) / _level.Columns, (cell.y + 1f) / _level.Rows, inset);
    }
}

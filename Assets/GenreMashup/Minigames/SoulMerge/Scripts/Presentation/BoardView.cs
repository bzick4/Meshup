using System;
using GenreMashup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.SoulMerge
{
    public sealed class BoardView
    {
        private readonly SoulSession _run;
        private readonly Image[] _tiles = new Image[Board.Count];
        private readonly Image[] _tileEdges = new Image[Board.Count];
        private readonly Image[] _portraits = new Image[Board.Count];
        private readonly int[] _displayedValues = new int[Board.Count];
        private readonly TMP_Text[] _numbers = new TMP_Text[Board.Count];
        private readonly TMP_Text _energy, _hint;
        private readonly Button _summon;
        private readonly Button[] _arrows = new Button[4];
        private readonly TMP_Text[] _arrowLabels = new TMP_Text[4];
        private static readonly string[] Arrows = { "←", "→", "↑", "↓" };
        private readonly Outline _summonFocus;
        private readonly TMP_Text _summonTitle;
        private readonly Color _accent;
        private readonly Vector2[] _offsets = new Vector2[Board.Count];
        private readonly bool[] _pulse = new bool[Board.Count];
        private readonly Outline[] _summonable = new Outline[Board.Count];
        private float _animation, _tileMessageTime;
        private int _selection = -1;
        public int Selection => _selection;

        private int GuidedTile
        {
            get
            {
                if (!_run.AwaitingFirstSummon) return -1;
                for (int index = 0; index < Board.Count; index++)
                    if (_run.Bridge.CanSummon(index)) return index;
                return -1;
            }
        }

        public bool CanMove(Direction direction)
        {
            if (!_run.AwaitingFirstSummon) return true;
            if (_run.Bridge.Score == 0) return direction == Direction.Left;
            return GuidedTile < 0;
        }

        public BoardView(RectTransform mechanics, SoulSession run, Color accent, Action<Direction> move, Action summon,
            Action<Direction> swipe)
        {
            _run = run;
            _accent = accent;
            var meter = Ui.Fill(mechanics, "Ресурсы", Ui.Ink).rectTransform;
            Ui.Place(meter, .030f, .905f, .97f, .99f);
            var meterLine = Ui.Fill(meter, "Шкала ресурса", _accent).rectTransform;
            Ui.Place(meterLine, 0, 0, .016f, 1);
            _energy = Ui.Text(meter, "", 43, _accent, TextAlignmentOptions.MidlineLeft);
            _energy.fontStyle = FontStyles.Bold;
            Ui.Place(_energy.rectTransform, .045f, 0, .975f, 1);
            var boardAnchor = Ui.Rect(mechanics, "Область поля");
            Ui.Place(boardAnchor, .018f, .207f, .982f, .9f);
            var grid = Ui.Fill(boardAnchor, "Поле 2048", new Color(.036f, .073f, .107f), true).rectTransform;
            GameplayViewportController.Fit(grid, 1);
            grid.gameObject.AddComponent<BoardGesture>().Swipe = swipe;
            for (int i = 0; i < Board.Count; i++)
            {
                int index = i;
                float x = i % Board.Side / 4f, y = 1 - i / Board.Side / 4f;
                var cell = Ui.Rect(grid, $"Клетка {i + 1}");
                Ui.Place(cell, x, y - .25f, x + .25f, y, 5);
                var tile = Ui.Fill(cell, "Плитка", Ui.Plate, true);
                var select = tile.gameObject.AddComponent<Button>();
                select.targetGraphic = tile;
                select.transition = Selectable.Transition.None;
                select.onClick.AddListener(() =>
                {
                    if (_run.Board[index] == 2)
                    {
                        _tileMessageTime = 2.5f;
                        return;
                    }
                    if (_run.Bridge.Definition(_run.Board[index]) == null) return;
                    int guided = GuidedTile;
                    if (guided >= 0 && index != guided) return;
                    _tileMessageTime = 0;
                    _selection = guided >= 0 || _selection != index ? index : -1;
                });
                var outline = tile.gameObject.AddComponent<Outline>();
                outline.effectColor = Ui.Gold;
                outline.effectDistance = new Vector2(3, -3);
                outline.enabled = false;
                _summonable[i] = outline;
                _tiles[i] = tile;
                var edge = Ui.Fill(tile.transform, "Грань плитки", Ui.Line);
                Ui.Place(edge.rectTransform, 0, .92f, 1, 1);
                _tileEdges[i] = edge;
                var shade = Ui.Fill(tile.transform, "Тень плитки", new Color(0, 0, 0, .26f)).rectTransform;
                Ui.Place(shade, 0, 0, 1, .058f);
                var portrait = Ui.Fill(tile.transform, "Боец плитки", Color.white);
                portrait.preserveAspect = true;
                portrait.enabled = false;
                Ui.Place(portrait.rectTransform, .64f, .09f, .95f, .43f);
                _portraits[i] = portrait;
                _numbers[i] = Ui.Text(tile.transform, "", 91, Ui.Paper);
                _numbers[i].fontStyle = FontStyles.Bold;
            }
            for (int i = 0; i < Arrows.Length; i++)
            {
                var direction = (Direction)i;
                _arrows[i] = Ui.ButtonAt(mechanics, Arrows[i], () => move(direction), .025f + i * .122f, .09f,
                    .14f + i * .122f, .199f, size: 54);
                _arrowLabels[i] = _arrows[i].GetComponentInChildren<TMP_Text>();
            }
            _summon = Ui.ButtonAt(mechanics, "Призвать", summon, .518f, .09f, .978f, .199f, accent);
            _summonTitle = _summon.GetComponentInChildren<TMP_Text>();
            _summonFocus = _summon.gameObject.AddComponent<Outline>();
            _summonFocus.effectColor = Ui.Gold;
            _summonFocus.effectDistance = new Vector2(4, -4);
            var guidance = Ui.Fill(mechanics, "Тактическая подсказка", Ui.Ink).rectTransform;
            Ui.Place(guidance, .03f, .012f, .97f, .083f);
            _hint = Ui.Text(guidance, "", 31, Ui.Muted, TextAlignmentOptions.MidlineLeft);
            Ui.Place(_hint.rectTransform, .036f, .04f, .98f, .96f);
        }

        public void AnimateMove()
        {
            _selection = -1;
            _tileMessageTime = 0;
            Array.Clear(_offsets, 0, _offsets.Length);
            Array.Clear(_pulse, 0, _pulse.Length);
            foreach (var motion in _run.Board.Motions)
            {
                if (motion.From == motion.To) continue;
                var size = _tiles[motion.To].rectTransform.rect.size;
                _offsets[motion.To] = new Vector2(motion.From % 4 - motion.To % 4, motion.To / 4 - motion.From / 4) *
                                      (size.x + 10);
                _pulse[motion.To] = motion.Merged;
            }
            if (_run.Board.Spawned >= 0) _pulse[_run.Board.Spawned] = true;
            _animation = .13f;
        }

        public void AnimateSummon()
        {
            if (_selection >= 0) _pulse[_selection] = true;
            _selection = -1;
            _animation = .13f;
        }

        public void Refresh(float time, bool lookAtArena, bool highlightEnergy)
        {
            _animation = Mathf.Max(0, _animation - time);
            _tileMessageTime = Mathf.Max(0, _tileMessageTime - time);
            float f = _animation / .13f;
            _energy.text = $"Энергия душ  {_run.Bridge.Energy}   ·   Счёт  {_run.Bridge.Score}";
            var creature = _selection >= 0 ? _run.Bridge.Definition(_run.Board[_selection]) : null;
            int surcharge = _run.Arena.SummonSurcharge;
            int cost = creature != null ? _run.Bridge.Cost(creature) : 0;
            string role = creature?.Fighter.Role switch
            {
                FighterRole.Duelist => "Рывок",
                FighterRole.Archer => "Держит дистанцию",
                FighterRole.Guardian => "Прикрывает союзников",
                _ when creature?.Fighter.Splash == true => "Урон по группе",
                _ => ""
            };
            _summonTitle.text = creature != null ? $"Призвать · {cost}" : "Призвать";
            _summon.interactable = !lookAtArena && _run.Bridge.CanSummon(_selection);
            bool firstSummon = _run.AwaitingFirstSummon;
            int guided = GuidedTile;
            bool selecting = guided >= 0 && _selection < 0;
            _summonFocus.enabled = guided >= 0 && _summon.interactable;
            _summon.image.color = _summonFocus.enabled ? Ui.Gold : _accent;
            _energy.color = selecting || highlightEnergy ? Ui.Gold : _accent;
            for (int i = 0; i < _arrows.Length; i++)
            {
                bool focus = i == (int)Direction.Left && firstSummon && _run.Bridge.Score == 0;
                _arrows[i].interactable = !lookAtArena && CanMove((Direction)i);
                _arrows[i].image.color = focus ? Ui.Gold : Ui.Plate;
                _arrowLabels[i].color = focus ? Ui.Ink : Ui.Paper;
            }
            if (lookAtArena) _hint.text = "Посмотрите на арену и нажмите «Начать бой».";
            else if (_tileMessageTime > 0) _hint.text = "Плитка 2 — для слияния. Нажмите подсвеченную стрелку.";
            else if (creature != null)
                _hint.text = _summon.interactable
                    ? surcharge > 0 ? $"{creature.Fighter.Title} · {creature.Fighter.Health} ОЗ · {creature.Fighter.Damage} урона · цена {creature.Cost} + {surcharge}"
                        : $"{creature.Fighter.Title} · {creature.Fighter.Health} ОЗ · {creature.Fighter.Damage} урона" +
                          (role.Length > 0 ? $" · {role}" : "")
                    : surcharge > 0 ? $"Нужно {cost} энергии. Слияния дадут энергию, гибель жреца снимет надбавку."
                        : $"Нужно {cost} энергии · объединяйте одинаковые плитки";
            else if (selecting) _hint.text = "Нажмите золотую плитку 4.";
            else if (firstSummon && _run.Bridge.Score == 0) _hint.text = "Нажмите ← под полем или свайпните влево.";
            else _hint.text = BattleTip();
            for (int i = 0; i < Board.Count; i++)
            {
                int value = _run.Board[i];
                if (_displayedValues[i] != value)
                {
                    _displayedValues[i] = value;
                    _portraits[i].sprite = _run.Bridge.Definition(value)?.Fighter.Sprite;
                    _portraits[i].enabled = _portraits[i].sprite != null;
                    Ui.Place(_numbers[i].rectTransform, 0, _portraits[i].enabled ? .17f : 0, 1, 1);
                }
                float curse = _run.Board.CurseLeft(i);
                var tile = _tiles[i];
                tile.rectTransform.anchoredPosition = _offsets[i] * f * f;
                tile.rectTransform.localScale = Vector3.one * (_pulse[i] ? 1 + .12f * Mathf.Sin(f * Mathf.PI) : 1);
                bool gold = i == _selection || selecting && i == guided;
                Color surface = curse > 0 ? new Color(.36f, .14f, .47f) : gold ? Ui.Gold : Tone(value);
                if (!gold && value > 0 && _pulse[i] && f > 0)
                    surface = Color.Lerp(surface, Ui.Paper, .37f * f);
                tile.color = surface;
                _tileEdges[i].color = value == 0 && curse <= 0 ? Ui.Line : Color.Lerp(surface, Ui.Paper, .27f);
                _summonable[i].enabled = selecting && i == guided;
                _numbers[i].color = gold ? Ui.Ink : Ui.Paper;
                _numbers[i].text = curse > 0 ? $"{Mathf.CeilToInt(curse)} с" : value == 0 ? "" : value.ToString();
            }
        }

        private string BattleTip()
        {
            var board = _run.Board;
            if (board.HasCurse)
            {
                for (int i = 0; i < Arrows.Length; i++)
                    if (board.CanMove((Direction)i))
                        return $"Проклятие разделило поле. Ход {Arrows[i]} доступен — можно продолжать слияния.";
                return _run.Bridge.HasSummon()
                    ? "Ходы перекрыты. Призовите бойца, чтобы освободить клетку."
                    : "Ходы перекрыты. Следите за таймером фиолетовой клетки.";
            }

            if (_run.Arena.SummonSurcharge > 0 && !_run.Bridge.HasSummon())
                return "Обет повысил цену призыва. Пополните энергию слияниями или дождитесь гибели жреца.";

            int occupied = 0;
            int fours = 0;
            bool canSummonFour = false;
            int strongest = 0;
            for (int i = 0; i < Board.Count; i++)
            {
                if (board[i] > 0) occupied++;
                if (board[i] == 4) fours++;
                if (!_run.Bridge.CanSummon(i)) continue;
                strongest = Mathf.Max(strongest, board[i]);
                canSummonFour |= board[i] == 4;
            }

            if (occupied == Board.Count && !board.CanMove() && strongest > 0)
                return $"Поле заполнено. Призовите бойца из плитки {strongest}, чтобы вернуть свободную клетку.";

            if (!_run.Started && fours >= 2 && canSummonFour)
                return "Призовите скелета из 4 сразу или соедините две 4, чтобы получить мечника из 8.";

            if (!_run.Arena.HasGuard)
            {
                if (canSummonFour) return "Некромант без защиты. Призовите скелета из плитки 4 сейчас.";
                if (strongest >= 8) return $"Некромант без защиты. Призовите бойца из плитки {strongest} сейчас.";
                return "Некромант без защиты. Слейте одинаковые плитки, чтобы подготовить боевой призыв.";
            }
            if (fours >= 2) return "Защита есть. Совместите две 4: плитка 8 даст более стойкого мечника.";
            if (strongest >= 8) return $"Плитку {strongest} уже можно призвать. Выберите её, чтобы сравнить цену, здоровье и урон.";
            return "Пока бойцы держат врага, копите плитку 8. Если защита падёт, призывайте доступного бойца.";
        }

        private static Color Tone(int value) => value switch
        {
            0 => new Color(.085f, .133f, .18f),
            2 => new Color(.18f, .25f, .37f),
            4 => new Color(.12f, .36f, .43f),
            8 => new Color(.09f, .47f, .45f),
            16 => new Color(.23f, .35f, .59f),
            32 => new Color(.37f, .27f, .62f),
            64 => new Color(.57f, .32f, .23f),
            _ => new Color(.46f, .23f, .46f)
        };
    }
}

using System;
using System.Linq;
using GenreMashup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GenreMashup.FoolsBlade
{
    public sealed class FoolsBladeScreen : GameScreen
    {
        private static readonly Color Felt = new(.17f, .27f, .20f);
        private readonly Button[] _cards = new Button[36];
        private readonly BladeCardView[] _handCards = new BladeCardView[36];
        private readonly RectTransform[] _pairs = new RectTransform[6];
        private readonly BladeCardView[] _attacks = new BladeCardView[6];
        private readonly BladeCardView[] _defenses = new BladeCardView[6];
        private readonly RectTransform[] _enemyBacks = new RectTransform[6];
        private RectTransform _deckBack;
        private BladeDuel _duel;
        [Header("Турнирные спрайты")]
        [SerializeField] private Sprite _Backdrop;
        [SerializeField] private bool _UseKnightPack = true;
        [Tooltip("Спрайт рыцаря, лицом вправо.")]
        [SerializeField] private Sprite _Knight;
        [Tooltip("Спрайт соперника, лицом влево.")]
        [SerializeField] private Sprite _Rival;
        private TMP_Text _deck, _enemyHand, _instruction, _passText;
        private BladeArenaView _arena;
        private float _resultDelay;
        private Button _pass;
        private bool _finished;
        protected override IMinigameSession Session => _duel;

        protected override void BuildGame()
        {
            var stage = Level as BladeLevel;
            _duel = new BladeDuel(new System.Random(), Progress.Vitality, Progress.Power,
                stage?.EnemyStyle ?? BladeEnemyStyle.Standard);
            Status.text = $"{Game.Title}  /  {Level.Title}";
            _arena = new BladeArenaView(World, _duel, _Backdrop, _Knight, _Rival, _UseKnightPack,
                stage);

            var felt = Ui.Fill(Mechanics, "Карточный стол", Felt).rectTransform;
            Ui.Place(felt, .022f, .117f, .978f, .989f);
            BuildStock(felt);
            BuildTable(felt);

            _instruction = Label(felt, "", 30, .03f, .232f, .97f, .326f);
            var hand = Ui.Rect(felt, "Ваши карты");
            Ui.Place(hand, .03f, .018f, .97f, .230f);
            for (int i = 0; i < _cards.Length; i++)
            {
                int index = i;
                var slot = Ui.Rect(hand, $"Место карты {index + 1}");
                var button = Ui.Button(slot, "", () => PlayCard(index), size: 55);
                _cards[i] = button;
                button.transition = Selectable.Transition.None;
                _handCards[i] = new BladeCardView(button.image, button.GetComponentInChildren<TMP_Text>());
                button.gameObject.AddComponent<BladeCardDrag>().Play = () => PlayCard(index);
            }
            _pass = Ui.ButtonAt(Mechanics, "", Pass, .19f, .015f, .81f, .12f, Ui.Gold);
            _passText = _pass.GetComponentInChildren<TMP_Text>();
            Refresh();
        }

        private static TMP_Text Label(RectTransform parent, string text, int size, float x1, float y1, float x2, float y2)
        {
            var label = Ui.Text(parent, text, size, Ui.Paper);
            Ui.Place(label.rectTransform, x1, y1, x2, y2);
            return label;
        }

        private void BuildStock(RectTransform felt)
        {
            var deckSlot = Ui.Rect(felt, "Колода");
            Ui.Place(deckSlot, .035f, .806f, .17f, .982f);
            _deckBack = BladeCardView.CreateBack(deckSlot);
            _deckBack.localRotation = Quaternion.Euler(0, 0, 5);
            _deck = Label(felt, "", 27, .172f, .81f, .34f, .975f);

            var trumpSlot = Ui.Rect(felt, "Козырная карта");
            Ui.Place(trumpSlot, .35f, .806f, .485f, .982f);
            var trump = new BladeCardView(Ui.Fill(trumpSlot, "Козырь", Ui.Gold));
            trump.Display(_duel.Trump);
            trump.Rect.localRotation = Quaternion.Euler(0, 0, -5);
            Label(felt, "Козырь", 27, .49f, .81f, .63f, .975f);

            _enemyHand = Label(felt, "", 25, .655f, .806f, .965f, .873f);
            for (int i = 0; i < _enemyBacks.Length; i++)
            {
                float x = .66f + i * .044f;
                var slot = Ui.Rect(felt, "Место карты соперника");
                Ui.Place(slot, x, .878f, x + .086f, .980f);
                _enemyBacks[i] = BladeCardView.CreateBack(slot);
                _enemyBacks[i].localRotation = Quaternion.Euler(0, 0, (2.5f - i) * 2.4f);
            }
        }

        private void BuildTable(RectTransform felt)
        {
            var table = Ui.Rect(felt, "Карты на столе");
            Ui.Place(table, .035f, .337f, .965f, .780f);
            Label(table, "Атака", 27, .01f, .70f, .16f, .94f);
            Label(table, "Отбой", 27, .01f, .14f, .16f, .38f);
            for (int i = 0; i < _pairs.Length; i++)
            {
                var pair = Ui.Rect(table, $"Пара {i + 1}");
                _pairs[i] = pair;
                _attacks[i] = TableCard(pair, .04f, .42f, .88f, .99f, i % 2 == 0 ? 5 : -3);
                _defenses[i] = TableCard(pair, .16f, .035f, .99f, .60f, i % 2 == 0 ? -6 : 4);
            }
        }

        private static BladeCardView TableCard(RectTransform pair, float x1, float y1, float x2, float y2, float angle)
        {
            var slot = Ui.Rect(pair, "Место карты");
            Ui.Place(slot, x1, y1, x2, y2);
            var card = new BladeCardView(Ui.Fill(slot, "Карта на столе", Ui.Ink));
            card.Rect.localRotation = Quaternion.Euler(0, 0, angle);
            return card;
        }

        private void PlayCard(int index)
        {
            if (_duel.Turn == 0 && _duel.Play(index)) Refresh();
        }

        private void Pass()
        {
            if (_duel.Turn != 0) return;
            bool changed = _duel.Phase == DuelPhase.Defend ? _duel.Take() : _duel.Pass();
            if (changed) Refresh();
        }

        protected override void Update()
        {
            base.Update();
            if (_duel == null || _duel.Paused || _finished) return;
            string action = _duel.ActionText;
            int count = _duel.Table.Count;
            var phase = _duel.Phase;
            float delta = Time.unscaledDeltaTime;
            _duel.Tick(delta);
            if (action != _duel.ActionText || count != _duel.Table.Count || phase != _duel.Phase) Refresh();
            _arena.Tick(delta);
            if (_duel.Result == RunResult.Playing || _arena.ActionPlaying) return;
            _resultDelay += delta;
            if (_resultDelay < .28f) return;

            _finished = true;
            if (_duel.Draw)
            {
                var card = Modal("Ничья");
                Label(card, "Карты закончились. Здоровье у обоих рыцарей одинаковое.", 52, .10f, .43f, .90f, .80f);
                Ui.ButtonAt(card, "Повторить", () => App.Play(Game, App.LevelIndex), .14f, .21f, .86f, .35f, Ui.Gold);
                Ui.ButtonAt(card, "Меню мини-игры", () => App.Menu(true), .14f, .06f, .86f, .19f);
                return;
            }
            ShowResult(_duel.Health * 10, _duel.Health >= 24 ? 3 : _duel.Health >= 12 ? 2 : 1,
                _duel.Health == 0 ? "Рыцарь пал в бою" : "У соперника закончились карты",
                "Берегите козыри. Они бьют любую некозырную масть.");
        }

        private void OnDestroy() => _arena?.Dispose();

        private string TurnHint(bool player, bool canDefend)
        {
            if (_duel.ResolvingStrike) return "Удар";
            bool throwingIn = _duel.Phase != DuelPhase.Defend && _duel.Table.Count > 0;
            if (throwingIn)
            {
                string ranks = string.Join(", ", _duel.ThrowInRanks().Select(Card.FormatRank));
                return player ? $"Можно подкинуть только {ranks}." : $"Соперник может подкинуть только {ranks}.";
            }
            if (!player) return "Ход противника";
            if (_duel.Phase != DuelPhase.Defend) return "Выберите карту для атаки.";
            return canDefend ? "Отбейте атаку светлой картой или возьмите карты." : "Отбить нечем. Можно взять карты.";
        }

        private void Refresh()
        {
            bool player = _duel.Turn == 0 && _duel.Result == RunResult.Playing && !_duel.ResolvingStrike;
            _deck.text = $"Колода\n{_duel.Remaining}";
            _deckBack.gameObject.SetActive(_duel.Remaining > 0);
            _enemyHand.text = $"У соперника · {_duel.EnemyCards}";
            for (int i = 0; i < _enemyBacks.Length; i++)
                _enemyBacks[i].gameObject.SetActive(i < _duel.EnemyCards);
            _arena.Refresh();
            bool canDefend = player && _duel.Phase == DuelPhase.Defend &&
                Enumerable.Range(0, _duel.Hand.Count).Any(_duel.CanPlay);
            _instruction.text = TurnHint(player, canDefend);
            _passText.text = _duel.Phase switch
            {
                DuelPhase.Defend => "Взять", DuelPhase.ThrowAfterTake => "Закончить ход", _ => "Бито"
            };
            _pass.gameObject.SetActive(player && (_duel.CanTake || _duel.CanPass));
            int played = _duel.Table.Count;
            float pairWidth = Mathf.Min(.235f, .81f / Mathf.Max(1, played));
            float start = .58f - played * pairWidth * .5f;
            for (int i = 0; i < _pairs.Length; i++)
            {
                bool onTable = i < played;
                _pairs[i].gameObject.SetActive(onTable);
                if (!onTable) continue;
                float x = start + pairWidth * i;
                Ui.Place(_pairs[i], x, 0, x + pairWidth, 1);
                _attacks[i].SetOnTable(_duel.Table[i].Attack);
                _defenses[i].SetOnTable(_duel.Table[i].Defense);
            }

            int columns = Mathf.Clamp(_duel.Hand.Count, 4, 8);
            int rows = Mathf.Max(1, Mathf.CeilToInt(_duel.Hand.Count / (float)columns));
            for (int i = 0; i < _cards.Length; i++)
            {
                var button = _cards[i];
                bool inHand = i < _duel.Hand.Count;
                var slot = (RectTransform)button.transform.parent;
                slot.gameObject.SetActive(inHand);
                if (!inHand) continue;
                bool valid = player && _duel.CanPlay(i);
                button.interactable = valid;
                _handCards[i].Display(_duel.Hand[i], available: valid, highlight: valid);
                float x = i % columns / (float)columns;
                float y = 1 - (i / columns + 1f) / rows;
                float fan = rows == 1 ? i - (_duel.Hand.Count - 1) * .5f : 0;
                float drop = Mathf.Abs(fan) * .025f;
                Ui.Place(slot, x, y, x + 1f / columns, y + 1f / rows - drop, 3);
                _handCards[i].Rect.localRotation = Quaternion.Euler(0, 0, -fan * 2.4f);
            }
        }
    }

    internal sealed class BladeCardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action Play;
        public void OnBeginDrag(PointerEventData eventData) { }
        public void OnDrag(PointerEventData eventData) { }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.position.y - eventData.pressPosition.y >= Screen.height * .035f) Play?.Invoke();
        }
    }
}

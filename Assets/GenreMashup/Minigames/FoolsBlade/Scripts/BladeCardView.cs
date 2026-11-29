using GenreMashup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GenreMashup.FoolsBlade
{
    internal sealed class BladeCardView
    {
        private static readonly Color Paper = new(.99f, .98f, .94f);
        private static readonly Color RestingPaper = new(.75f, .77f, .75f);
        private static readonly Color BlackInk = new(.13f, .15f, .17f);
        private static readonly Color RedInk = new(.67f, .12f, .18f);
        private const float Aspect = .70f;
        private readonly Image _border;
        private readonly Image _face;
        private readonly TMP_Text _first, _last, _suit;

        public RectTransform Rect => _border.rectTransform;

        public BladeCardView(Image border, TMP_Text mainSuit = null)
        {
            _border = border;
            GameplayViewportController.Fit(Rect, Aspect);
            _face = Ui.Fill(Rect, "Лицевая сторона", Paper);
            _face.transform.SetAsFirstSibling();
            Ui.Place(_face.rectTransform, .045f, .035f, .955f, .965f);

            _first = Ui.Text(_face.transform, "", 30, BlackInk, TextAlignmentOptions.TopLeft);
            _first.name = "Номинал и масть";
            Ui.Place(_first.rectTransform, .07f, .44f, .47f, .96f);
            _last = Ui.Text(_face.transform, "", 30, BlackInk, TextAlignmentOptions.TopLeft);
            _last.name = "Номинал и масть";

            Ui.Place(_last.rectTransform, .53f, .04f, .93f, .56f);
            _last.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);

            _suit = mainSuit != null ? mainSuit : Ui.Text(_face.transform, "", 63, BlackInk);
            _suit.name = "Масть";
            _suit.fontSizeMax = 63;
            Ui.Place(_suit.rectTransform, .25f, .24f, .75f, .76f);
        }

        public void Display(Card card, bool available = true, bool highlight = false)
        {
            Color ink = card.Suit is Suit.Hearts or Suit.Diamonds ? RedInk : BlackInk;
            string rank = card.RankLabel;
            string suit = card.SuitLabel;
            _first.text = _last.text = $"{rank}\n{suit}";
            _suit.text = suit;
            _first.color = _last.color = _suit.color = ink;
            _face.color = available ? Paper : RestingPaper;
            _border.color = highlight ? Ui.Gold : new Color(.17f, .21f, .21f);
        }

        public void SetOnTable(Card? card)
        {
            _border.gameObject.SetActive(card.HasValue);
            if (card.HasValue) Display(card.Value);
        }

        public static RectTransform CreateBack(RectTransform slot)
        {
            var border = Ui.Fill(slot, "Рубашка", new Color(.91f, .88f, .80f)).rectTransform;
            GameplayViewportController.Fit(border, Aspect);
            var inside = Ui.Fill(border, "Синяя рубашка", new Color(.12f, .24f, .38f)).rectTransform;
            Ui.Place(inside, .09f, .07f, .91f, .93f);
            var center = Ui.Fill(inside, "Ромб", new Color(.74f, .81f, .87f));
            Ui.Place(center.rectTransform, .405f, .432f, .595f, .568f);
            center.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            return border;
        }
    }
}

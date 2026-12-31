using System;
using Gamebox.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Merge
{
    // Under the board: what is selected, and one thing to do with it.
    public class InfoBar : MonoBehaviour
    {
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _title, _text, _price;
        [SerializeField] Button _button;
        [SerializeField] TMP_Text _does;
        [SerializeField] GameObject _bubble;

        Action _action;
        (Vector2 Min, Vector2 Max, Vector2 From, Vector2 To, TextAlignmentOptions Align) _titlePlace;

        void Awake()
        {
            _button.Bind(() => _action?.Invoke());
            var t = _title.rectTransform;
            _titlePlace = (t.anchorMin, t.anchorMax, t.offsetMin, t.offsetMax, _title.alignment);
        }

        // Only a sentence, such as a lesson: it gets the whole bar.
        public void Say(string text)
        {
            Show(null, text, "");
            PlaceTitle((Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center));
        }

        void PlaceTitle((Vector2 Min, Vector2 Max, Vector2 From, Vector2 To, TextAlignmentOptions Align) place)
        {
            var t = _title.rectTransform;
            (t.anchorMin, t.anchorMax, t.offsetMin, t.offsetMax, _title.alignment) = place;
        }

        public void Show(Sprite icon, string title, string text, bool inBubble = false)
        {
            (_icon.sprite, _icon.enabled) = (icon, icon != null);
            (_title.text, _text.text) = (title, text);
            PlaceTitle(_titlePlace);
            _bubble.SetActive(inBubble);
            Offer(null, 0, null);
        }

        // price is with its sign: what the player gets or pays.
        public void Offer(string does, int price, Action action)
        {
            _action = action;
            _button.gameObject.SetActive(action != null);
            if (action == null) return;
            _does.text = does;
            _price.text = price > 0 ? $"+{price}" : $"{-price}";
        }

        public void SetText(string text) => _text.text = text;
    }
}

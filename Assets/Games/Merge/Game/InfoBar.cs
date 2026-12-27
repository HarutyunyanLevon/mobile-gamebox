using System;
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

        void Awake() => _button.onClick.AddListener(() => _action?.Invoke());

        public void Show(Sprite icon, string title, string text, bool inBubble = false)
        {
            (_icon.sprite, _icon.enabled) = (icon, icon != null);
            (_title.text, _text.text) = (title, text);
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

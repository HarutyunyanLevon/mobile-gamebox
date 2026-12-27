using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gamebox.Cheats
{
    // The cheats as a list, for a phone: three fingers open it. F1 opens it too where the sides do not fit. Only in the editor and in development builds.
    public class CheatPanel : MonoBehaviour
    {
        [SerializeField] GameObject _panel;
        [SerializeField] Transform _content;
        [SerializeField] TMP_Text _group;
        [SerializeField] Button _button;
        [SerializeField] CheatSides _sides;
        [SerializeField] int _fingers = 3;

        CheatList _cheats;
        bool _held;

        public void Use(CheatList cheats)
        {
            _cheats = cheats;
            if (Debug.isDebugBuild) _sides.Use(cheats);
            else Destroy(gameObject);
        }

        void Update()
        {
            bool f1 = Keyboard.current is { f1Key: { wasPressedThisFrame: true } };
            if (f1 && _sides.Fits) _sides.IsOpen = !_sides.IsOpen;
            else if (f1) Toggle();
            bool held = Touchscreen.current is { } touch && touch.touches.Count(t => t.press.isPressed) >= _fingers;
            if (held && !_held) Toggle();
            _held = held;
        }

        public void Toggle()
        {
            _panel.SetActive(!_panel.activeSelf);
            if (!_panel.activeSelf) return;
            foreach (Transform old in _content)
                if (old != _group.transform && old != _button.transform) Destroy(old.gameObject);
            foreach (var group in _cheats.Groups)
            {
                var title = Instantiate(_group, _content);
                title.text = group.Key;
                title.gameObject.SetActive(true);
                foreach (var cheat in group)
                {
                    var button = Instantiate(_button, _content);
                    button.GetComponentInChildren<TMP_Text>().text = cheat.Name;
                    button.onClick.AddListener(() => cheat.Run());
                    button.gameObject.SetActive(true);
                }
            }
        }
    }
}

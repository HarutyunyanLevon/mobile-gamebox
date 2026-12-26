using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gamebox.Cheats
{
    // F1, or three fingers on a phone, opens it. Only in the editor and in development builds.
    public class CheatPanel : MonoBehaviour
    {
        [SerializeField] GameObject _panel;
        [SerializeField] Transform _content;
        [SerializeField] TMP_Text _group;
        [SerializeField] Button _button;
        [SerializeField] int _fingers = 3;

        CheatList _cheats;
        bool _held;

        public void Use(CheatList cheats)
        {
            _cheats = cheats;
            if (!Debug.isDebugBuild) Destroy(gameObject);
        }

        void Update()
        {
            bool held = Keyboard.current is { f1Key: { isPressed: true } }
                || (Touchscreen.current is { } touch && touch.touches.Count(t => t.press.isPressed) >= _fingers);
            if (held && !_held) Toggle();
            _held = held;
        }

        public void Toggle()
        {
            _panel.SetActive(!_panel.activeSelf);
            if (!_panel.activeSelf) return;
            foreach (Transform old in _content)
                if (old != _group.transform && old != _button.transform) Destroy(old.gameObject);
            foreach (var group in _cheats.All.GroupBy(c => c.Group))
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

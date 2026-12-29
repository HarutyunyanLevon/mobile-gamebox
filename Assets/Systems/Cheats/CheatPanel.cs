using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Gamebox.Plain;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gamebox.Cheats
{
    // The cheats and the log for a phone: three fingers open them. F1 opens them too where the sides do not fit. Only in the editor and in development builds.
    public class CheatPanel : MonoBehaviour
    {
        class Switch { public Func<bool> IsOn; public Image Back; public TMP_Text Text; public string Name; public bool Shown; } // Text = it also says on or off

        [SerializeField] GameObject _panel;
        [SerializeField] ScrollRect _scroll;
        [SerializeField] RectTransform _header; // above the list, does not scroll
        [SerializeField] TMP_Text _group;
        [SerializeField] Button _button;
        [SerializeField] TMP_InputField _seed;
        [SerializeField] TMP_Text _log;
        [SerializeField] Sprite _on; // behind a switch that is on
        [SerializeField] CheatSides _sides;
        [SerializeField] int _fingers = 3;
        [SerializeField] float _gap = 14, _padding = 28, _leastWidth = 96; // units of the canvas
        [SerializeField] float _budget = 0.004f; // seconds of a frame for making buttons
        [SerializeField] float _logEvery = 0.25f; // seconds: a long text costs too much for each frame
        [SerializeField] int _logLetters = 8000; // the end of the log that is shown
        [SerializeField] Color _warning = new(1, 0.78f, 0.38f), _error = new(1, 0.45f, 0.45f);

        readonly List<Switch> _switches = new();
        readonly StringBuilder _text = new();
        CheatList _cheats;
        TMP_Text _again;
        string _lastName;
        Log _shownLog;
        int _version = -1, _logVersion;
        float _logWaits, _x, _y; // _x and _y = where the next button goes
        bool _held, _showsLog;

        public bool IsOpen => _panel.activeSelf;

        public void Use(CheatList cheats)
        {
            _cheats = cheats;
            if (!Debug.isDebugBuild) { Destroy(gameObject); return; }
            _sides.Use(cheats);
            _seed.onValueChanged.AddListener(text => cheats.Seed = text);
            cheats.SeedChanged += () => { if (_seed != null && _seed.isActiveAndEnabled && _seed.text != cheats.Seed) _seed.SetTextWithoutNotify(cheats.Seed); };
        }

        void Update()
        {
            bool f1 = Keyboard.current is { f1Key: { wasPressedThisFrame: true } };
            if (f1 && _sides.Fits) _sides.IsOpen = !_sides.IsOpen;
            else if (f1) Toggle();
            bool held = Fingers() >= _fingers;
            if (held && !_held) Toggle();
            _held = held;

            if (_version >= 0 && _version != _cheats.Version) Clear(); // else the list keeps a closed game alive
            if (!IsOpen) return;
            if (_version < 0) Build();
            foreach (var s in _switches)
            {
                bool on = s.IsOn();
                if (on == s.Shown) continue;
                s.Shown = on;
                s.Back.overrideSprite = on ? _on : null;
                if (s.Text != null) s.Text.text = Say(s.Name, on);
            }
            if (_lastName != _cheats.LastName) _again.text = $"Again: {_lastName = _cheats.LastName}";
            if (_showsLog && (_logWaits -= Time.unscaledDeltaTime) <= 0) ShowLog();
        }

        static int Fingers()
        {
            int count = 0;
            if (Touchscreen.current is { } touch)
                foreach (var finger in touch.touches)
                    if (finger.press.isPressed) count++;
            return count;
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else _panel.SetActive(true);
        }

        public void Close() => _panel.SetActive(false);

        void Show(bool log)
        {
            _showsLog = log;
            Clear();
        }

        void Clear()
        {
            StopAllCoroutines();
            _version = -1;
            _switches.Clear();
            _shownLog = null;
            _seed.gameObject.SetActive(false);
            _log.gameObject.SetActive(false);
            foreach (Transform old in _header) Destroy(old.gameObject);
            foreach (Transform old in _scroll.content)
                if (old != _group.transform && old != _button.transform && old != _seed.transform && old != _log.transform) Destroy(old.gameObject);
        }

        void Build()
        {
            _version = _cheats.Version;
            (_x, _y) = (0, 0);
            Add(_header, "Close", Close);
            Add(_header, "Log", () => Show(!_showsLog), () => _showsLog);
            _lastName = _cheats.LastName;
            _again = Add(_header, _lastName == null ? "Again: nothing yet" : $"Again: {_lastName}", _cheats.RunLast, name: "Again").GetComponentInChildren<TMP_Text>();
            if (_showsLog)
            {
                NewRow();
                var log = _cheats.Log ?? _cheats.AppLog;
                foreach (string flag in _cheats.LogFlags) Add(_header, flag, () => log.Show(flag, !log.Shows(flag)), () => log.Shows(flag));
                foreach (var level in new[] { LogLevel.Info, LogLevel.Warning, LogLevel.Error }) Add(_header, $"{level}", () => log.Show(level, !log.Shows(level)), () => log.Shows(level));
                NewRow();
                foreach (var cheat in _cheats.All)
                    if (cheat.Group == CommonCheat.Log) Add(_header, cheat);
            }
            NewRow();
            var list = (RectTransform)_scroll.transform;
            list.offsetMax = new Vector2(list.offsetMax.x, _header.offsetMax.y - _y);
            (_x, _y) = (0, 0);
            _scroll.StopMovement();
            _scroll.content.anchoredPosition = Vector2.zero;
            _logWaits = 0;
            if (!_showsLog) StartCoroutine(BuildCheats());
        }

        // Over several frames, or 30 levels and 40 pieces would be a pause.
        IEnumerator BuildCheats()
        {
            float from = Time.realtimeSinceStartup;
            foreach (var group in _cheats.Groups.ToArray())
            {
                if (group.Key == CommonCheat.Log) continue; // beside the log
                var title = Instantiate(_group, _scroll.content);
                title.text = group.Key;
                title.gameObject.SetActive(true);
                Place(title.rectTransform, _scroll.content.rect.width);
                NewRow();
                if (group.Key == CommonCheat.Seed)
                {
                    _seed.gameObject.SetActive(true);
                    _seed.SetTextWithoutNotify(_cheats.Seed);
                    Place((RectTransform)_seed.transform, ((RectTransform)_seed.transform).sizeDelta.x);
                }
                foreach (var cheat in group)
                {
                    Add(_scroll.content, cheat);
                    if (Time.realtimeSinceStartup - from < _budget) continue;
                    _scroll.content.sizeDelta = new Vector2(0, _y + _gap + RowHeight);
                    do yield return null; while (!IsOpen); // a text has no size before it was seen
                    from = Time.realtimeSinceStartup;
                }
                NewRow();
                _scroll.content.sizeDelta = new Vector2(0, _y);
            }
        }

        // One that opens a level or a scene closes the list: what it does is behind it.
        void Add(RectTransform to, CheatList.Cheat cheat)
        {
            bool goes = cheat.Group.IndexOf("go to", StringComparison.OrdinalIgnoreCase) >= 0;
            bool says = cheat.IsOn != null && !cheat.IsChip; // else it looks like one that does something once
            var button = Add(to, says ? Say(cheat.Name, false) : cheat.Name, () => { if (goes) Close(); _cheats.Run(cheat); }, cheat.IsOn);
            if (!says) return;
            button.name = cheat.Name;
            (_switches[^1].Text, _switches[^1].Name) = (button.GetComponentInChildren<TMP_Text>(), cheat.Name);
        }

        static string Say(string name, bool on) => $"{name}: {(on ? "on" : "off")}";

        Button Add(RectTransform to, string text, Action run, Func<bool> isOn = null, string name = null)
        {
            var button = Instantiate(_button, to);
            button.name = name ?? text;
            button.gameObject.SetActive(true);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = text;
            button.onClick.AddListener(() => run());
            // The last cheat's name changes, so its button takes the rest of the row.
            float width = name != null ? to.rect.width - _x : Mathf.Clamp(label.GetPreferredValues().x + 2 * _padding, _leastWidth, to.rect.width);
            Place((RectTransform)button.transform, width);
            if (isOn != null) _switches.Add(new Switch { IsOn = isOn, Back = button.image });
            return button;
        }

        float RowHeight => ((RectTransform)_button.transform).sizeDelta.y;

        // Beside the last one, or in a new row.
        void Place(RectTransform item, float width)
        {
            if (_x > 0 && _x + width > ((RectTransform)item.parent).rect.width) NewRow();
            item.anchorMin = item.anchorMax = new Vector2(0, 1);
            item.sizeDelta = new Vector2(width, RowHeight);
            item.anchoredPosition = new Vector2(_x + width / 2, -_y - RowHeight / 2);
            _x += width + _gap;
        }

        void NewRow()
        {
            if (_x == 0) return;
            _x = 0;
            _y += RowHeight + _gap;
        }

        // The newest lines, at the end. Follows them unless scrolled up.
        void ShowLog()
        {
            _logWaits = _logEvery;
            var log = _cheats.Log ?? _cheats.AppLog;
            if (_shownLog == log && _logVersion == log.Version) return;
            var content = _scroll.content;
            float room = _scroll.viewport.rect.height;
            bool follows = _shownLog != log || content.anchoredPosition.y >= content.rect.height - room - RowHeight;
            (_shownLog, _logVersion) = (log, log.Version);

            var entries = log.Visible.ToArray();
            int first = entries.Length;
            for (int letters = 0; first > 0 && (letters += entries[first - 1].Text.Length) <= _logLetters;) first--;
            _text.Clear();
            foreach (var entry in entries.Skip(first))
            {
                if (entry.Level != LogLevel.Info) _text.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(entry.Level == LogLevel.Warning ? _warning : _error)).Append('>');
                if (entry.IsBoard) _text.Append("<mspace=0.8em>");
                else _text.Append(FormattableString.Invariant($"{entry.Time:0.00}  "));
                _text.Append("<noparse>").Append(entry.Text).Append("</noparse>");
                if (entry.IsBoard) _text.Append("</mspace>");
                if (entry.Level != LogLevel.Info) _text.Append("</color>");
                _text.Append('\n');
            }
            _log.gameObject.SetActive(true);
            _log.SetText(_text);
            float height = _log.GetPreferredValues(content.rect.width, float.PositiveInfinity).y;
            content.sizeDelta = new Vector2(0, height);
            if (!follows) return;
            _scroll.StopMovement();
            content.anchoredPosition = new Vector2(0, Mathf.Max(0, height - room));
        }
    }
}

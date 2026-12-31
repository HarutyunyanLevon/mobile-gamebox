using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Gamebox.Core;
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
        [SerializeField] TMP_InputField _seed; // copied for the amounts and the search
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
        Key _open;
        bool _held, _showsLog, _showsFilters;

        public bool IsOpen => _panel.activeSelf;

        public void Use(CheatList cheats)
        {
            _cheats = cheats;
            if (!Debug.isDebugBuild) { Destroy(gameObject); return; }
            _open = cheats.KeyOf(CommonCheat.Open);
            _sides.Use(cheats);
            _seed.onValueChanged.AddListener(text => cheats.Seed = text);
            cheats.SeedChanged += () => { if (_seed != null && _seed.isActiveAndEnabled && _seed.text != cheats.Seed) _seed.SetTextWithoutNotify(cheats.Seed); };
        }

        void Update()
        {
            bool f1 = Keyboard.current is { } keyboard && keyboard[_open].wasPressedThisFrame;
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
            if (_lastName != _cheats.LastName) _again.text = Again(_lastName = _cheats.LastName);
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
            Add(_header, _cheats.NameOf(CommonCheat.Close), Close, name: CommonCheat.Close);
            Add(_header, _cheats.NameOf(CommonCheat.Log), () => Show(!_showsLog), () => _showsLog, CommonCheat.Log);
            _lastName = _cheats.LastName;
            _again = Add(_header, Again(_lastName), _cheats.RunLast, name: CommonCheat.Again, fills: true).GetComponentInChildren<TMP_Text>();
            NewRow();
            if (_showsLog)
            {
                Add(_header, _cheats.NameOf(CommonCheat.Filters), () => { _showsFilters = !_showsFilters; Clear(); }, () => _showsFilters, CommonCheat.Filters);
                var search = AddField(_header, CommonCheat.Search, CommonCheat.Search, _cheats.Search);
                search.contentType = TMP_InputField.ContentType.Standard;
                search.onValueChanged.AddListener(text => _cheats.Search = text);
                NewRow();
                if (_showsFilters) AddFilters();
                foreach (var cheat in _cheats.ForLog) Add(_header, cheat);
            }
            else
                foreach (var tab in _cheats.Tabs) Add(_header, tab.Title, () => _cheats.Choose(tab.Id), () => _cheats.Tab == tab, $"tab {tab.Id}");
            NewRow();
            var list = (RectTransform)_scroll.transform;
            list.offsetMax = new Vector2(list.offsetMax.x, _header.offsetMax.y - _y);
            (_x, _y) = (0, 0);
            _scroll.StopMovement();
            _scroll.content.anchoredPosition = Vector2.zero;
            _logWaits = 0;
            _cheats.Check();
            if (!_showsLog) StartCoroutine(BuildCheats());
        }

        void AddFilters()
        {
            foreach (var f in _cheats.Filters) AddFilter(f);
            NewRow();
            foreach (var f in _cheats.OwnFilters) AddFilter(f);
            Add(_header, _cheats.NameOf(CommonCheat.All), () => _cheats.ShowAll(true), name: CommonCheat.All);
            Add(_header, _cheats.NameOf(CommonCheat.None), () => _cheats.ShowAll(false), name: CommonCheat.None);
            NewRow();
            foreach (var level in new[] { LogLevel.Info, LogLevel.Warning, LogLevel.Error }) Add(_header, $"{level}", () => _cheats.Show(level, !_cheats.Shows(level)), () => _cheats.Shows(level));
            NewRow();
        }

        void AddFilter(CheatSheetAsset.Filter filter) => Add(_header, filter.Title, () => _cheats.Show(filter.Id, !_cheats.Shows(filter.Id)), () => _cheats.Shows(filter.Id), $"filter {filter.Id}");

        string Again(string last) => $"{_cheats.NameOf(CommonCheat.Again)}: {last ?? "-"}";

        // Over several frames, or 30 levels and 40 pieces would be a pause.
        IEnumerator BuildCheats()
        {
            float from = Time.realtimeSinceStartup;
            string group = null;
            if (_cheats.Tab is not { } tab) yield break;
            foreach (var cheat in _cheats.In(tab).ToArray())
            {
                if (cheat.Run == null) AddTitle(group = cheat.Name);
                else if (cheat.Group != group) AddTitle(group = cheat.Group);
                if (cheat.Id == CommonCheat.Restart)
                {
                    _seed.gameObject.SetActive(true);
                    _seed.SetTextWithoutNotify(_cheats.Seed);
                    Place((RectTransform)_seed.transform, ((RectTransform)_seed.transform).sizeDelta.x);
                }
                if (cheat.Run != null) Add(_scroll.content, cheat);
                else if (cheat.Give != null)
                {
                    foreach (int amount in cheat.Amounts) Add(_scroll.content, cheat.TextOf(amount), () => Do(cheat, () => _cheats.Run(cheat, amount)), name: $"{cheat.Id} {amount}");
                    var other = AddField(_scroll.content, $"{cheat.Id} amount", CommonCheat.Other, "");
                    other.onSubmit.AddListener(text =>
                    {
                        other.text = "";
                        if (int.TryParse(text, out int amount)) Do(cheat, () => _cheats.Run(cheat, amount));
                    });
                }
                else
                    foreach (var choice in cheat.Choices())
                    {
                        Add(_scroll.content, choice.Text, () => Do(cheat, () => _cheats.Run(cheat, choice)), choice.IsOn);
                        if (Time.realtimeSinceStartup - from < _budget) continue;
                        yield return Rest();
                        from = Time.realtimeSinceStartup;
                    }
                if (Time.realtimeSinceStartup - from < _budget) continue;
                yield return Rest();
                from = Time.realtimeSinceStartup;
            }
            NewRow();
            _scroll.content.sizeDelta = new Vector2(0, _y);

            IEnumerator Rest()
            {
                _scroll.content.sizeDelta = new Vector2(0, _y + _gap + RowHeight);
                do yield return null; while (!IsOpen); // a text has no size before it was seen
            }
        }

        void AddTitle(string text)
        {
            NewRow();
            if (string.IsNullOrEmpty(text)) return;
            var title = Instantiate(_group, _scroll.content);
            title.text = text;
            title.gameObject.SetActive(true);
            Place(title.rectTransform, _scroll.content.rect.width);
            NewRow();
        }

        TMP_InputField AddField(RectTransform to, string name, string hint, string text)
        {
            var field = Instantiate(_seed, to);
            field.name = name;
            field.gameObject.SetActive(true);
            field.characterLimit = 0; // that of a seed
            field.SetTextWithoutNotify(text);
            if (field.placeholder is TMP_Text empty) empty.text = _cheats.NameOf(hint);
            Place((RectTransform)field.transform, ((RectTransform)field.transform).sizeDelta.x);
            return field;
        }

        void Do(CheatList.Cheat cheat, Action run)
        {
            if (cheat.Closes) Close();
            run();
        }

        void Add(RectTransform to, CheatList.Cheat cheat)
        {
            bool says = cheat.IsOn != null; // else it looks like one that does something once
            var button = Add(to, says ? Say(cheat.Name, false) : cheat.Name, () => Do(cheat, () => _cheats.Run(cheat)), cheat.IsOn, cheat.Name);
            if (says) (_switches[^1].Text, _switches[^1].Name) = (button.GetComponentInChildren<TMP_Text>(), cheat.Name);
        }

        static string Say(string name, bool on) => $"{name}: {(on ? "on" : "off")}";

        Button Add(RectTransform to, string text, Action run, Func<bool> isOn = null, string name = null, bool fills = false)
        {
            var button = Instantiate(_button, to);
            button.name = name ?? text;
            button.gameObject.SetActive(true);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = text;
            button.BindSilently(run);
            // The last cheat's name changes, so its button takes the rest of the row.
            float width = fills ? to.rect.width - _x : Mathf.Clamp(label.GetPreferredValues().x + 2 * _padding, _leastWidth, to.rect.width);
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

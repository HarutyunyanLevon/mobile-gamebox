using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using UnityEngine.UIElements;

namespace Gamebox.Cheats
{
    // The cheats of a wide window: small icons on the right of the game, and room for the game's log on the left.
    // Hotkeys work while it is open and nothing is typed.
    public class CheatSides : MonoBehaviour
    {
        class Entry { public Button Button; public string Name; public Action Run; public Key Key; public Func<bool> IsOn; }

        [SerializeField] UIDocument _document;
        [SerializeField] StyleSheet _style;
        [SerializeField] Texture2D[] _icons;
        [SerializeField] float[] _speeds = { 1, 1 / 2f, 1 / 3f, 1 / 4f, 1.25f, 1.5f, 2, 3 }; // on the keys 1, 2, ...
        [SerializeField] string[] _speedNames = { "1", "1/2", "1/3", "1/4", "1.25", "1.5", "2", "3" };
        [SerializeField] float _frame = 1 / 60f; // seconds: one step while time stands still
        [SerializeField] float _wide = 1.2f; // width / height from which the sides fit beside the game
        [SerializeField] float _meterEvery = 0.5f;

        readonly List<Entry> _entries = new();
        VisualElement _root, _systems, _keyList;
        Label _tip, _meter;
        CheatList _cheats;
        int _version, _frames;
        float _speed = 1, _meterFrom;
        bool _stepping;

        public VisualElement Left { get; private set; } // hidden while it is empty
        public VisualElement Game { get; private set; } // on the right, for more than icons
        public List<(string Keys, string Does)> MoreKeys { get; } = new();

        public bool IsOpen { get; set; } = true;
        public bool Fits => Screen.width >= Screen.height * _wide;
        public bool IsStopped { get; private set; }

        public void Use(CheatList cheats)
        {
            (_cheats, cheats.Sides) = (cheats, this);
            _root = new VisualElement();
            _root.AddToClassList("sides");
            _root.styleSheets.Add(_style);
            _root.pickingMode = PickingMode.Ignore;
            Left = Box(_root, "side");
            Box(_root, "middle").pickingMode = PickingMode.Ignore; // the game
            var right = Box(_root, "side");
            var scroll = new ScrollView();
            right.Add(scroll);

            var time = Section(scroll, "Time");
            Icon(time, "pause", "Stop or go on", () => { if (IsStopped) SetSpeed(_speed); else Stop(); }, Key.Space, () => IsStopped);
            Icon(time, "step", "One frame, while time is stopped", Step, Key.LeftArrow);
            Icon(time, "keys", "Hotkeys", ToggleKeys, Key.F2, () => _keyList.childCount > 0);
            var speeds = Box(scroll, "row");
            for (int i = 0; i < _speeds.Length; i++)
            {
                float speed = _speeds[i];
                var button = Add(speeds, $"Speed {_speedNames[i]}", () => SetSpeed(speed), Key.Digit1 + i, () => !IsStopped && _speed == speed);
                button.text = _speedNames[i];
                button.AddToClassList("chip");
            }
            _keyList = Box(scroll, "keys");
            Game = Box(scroll);
            _systems = Box(scroll);
            _meter = new Label();
            _meter.AddToClassList("meter");
            right.Add(_meter);

            _tip = new Label { pickingMode = PickingMode.Ignore };
            _tip.AddToClassList("tip");
            _root.Add(_tip);
            _root.RegisterCallback<PointerOverEvent>(e => ShowTip(e.target as VisualElement));
        }

        // The document has its root only after every Awake.
        void Start() => _document.rootVisualElement.Add(_root);

        public static VisualElement Box(VisualElement parent, string style = null)
        {
            var box = new VisualElement();
            if (style != null) box.AddToClassList(style);
            parent.Add(box);
            return box;
        }

        // A title and a row of buttons under it.
        public static VisualElement Section(VisualElement parent, string title)
        {
            var label = new Label(title);
            label.AddToClassList("title");
            parent.Add(label);
            return Box(parent, "row");
        }

        public Button Icon(VisualElement parent, string icon, string name, Action run, Key key = Key.None, Func<bool> isOn = null)
        {
            var button = Add(parent, name, run, key, isOn);
            Box(button, "icon").style.backgroundImage = _icons.First(i => i.name == icon);
            button.name = icon;
            return button;
        }

        // Not focusable: Space would press it again.
        public Button Add(VisualElement parent, string name, Action run, Key key = Key.None, Func<bool> isOn = null)
        {
            var button = new Button(run) { tooltip = key == Key.None ? name : $"{name}  [{NameOf(key)}]", focusable = false };
            parent.Add(button);
            _entries.Add(new Entry { Button = button, Name = name, Run = run, Key = key, IsOn = isOn });
            return button;
        }

        public void SetSpeed(float speed)
        {
            (_speed, IsStopped) = (speed, false);
            Time.timeScale = speed;
        }

        public void Stop()
        {
            IsStopped = true;
            Time.timeScale = 0;
        }

        // The next frame lasts _frame, whatever the speed.
        void Step()
        {
            if (!IsStopped) return;
            _stepping = true;
            (Time.timeScale, Time.captureDeltaTime) = (1, _frame);
        }

        void EndStep()
        {
            if (!_stepping) return;
            _stepping = false;
            (Time.timeScale, Time.captureDeltaTime) = (IsStopped ? 0 : _speed, 0);
        }

        public void Press(Key key)
        {
            var entry = _entries.Find(e => e.Key == key && e.Button.panel != null);
            entry?.Run();
        }

        void Update()
        {
            EndStep();
            bool show = IsOpen && Fits;
            _root.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (_version != _cheats.Version) ShowSystems();
            _entries.RemoveAll(e => e.Button.panel == null); // hidden too, or they keep closed screens alive
            if (!show) return;

            foreach (var e in _entries)
                if (e.IsOn != null) e.Button.EnableInClassList("on", e.IsOn());
            Left.style.visibility = Left.childCount > 0 ? Visibility.Visible : Visibility.Hidden;
            ShowMeter();

            if (IsTyping || Keyboard.current is not { } keyboard) return;
            foreach (var e in _entries.ToArray())
                if (e.Key != Key.None && keyboard[e.Key].wasPressedThisFrame) e.Run();
        }

        bool IsTyping => _root.panel?.focusController.focusedElement is VisualElement focused && (focused is TextField || focused.GetFirstAncestorOfType<TextField>() != null);

        void ShowSystems()
        {
            _version = _cheats.Version;
            _systems.Clear();
            foreach (var group in _cheats.Groups)
            {
                var cheats = group.Where(c => c.Icon != null).ToArray();
                if (cheats.Length == 0) continue;
                var row = Section(_systems, group.Key);
                foreach (var c in cheats) Icon(row, c.Icon, c.Name, c.Run, c.Key, c.IsOn);
            }
        }

        void ShowMeter()
        {
            _frames++;
            float time = Time.realtimeSinceStartup - _meterFrom;
            if (time < _meterEvery) return;
            _meter.text = $"{_frames / time:0} frames per second, {Profiler.GetTotalAllocatedMemoryLong() >> 20} MB";
            (_frames, _meterFrom) = (0, Time.realtimeSinceStartup);
        }

        void ToggleKeys()
        {
            if (_keyList.childCount > 0) { _keyList.Clear(); return; }
            var lines = _entries.Where(e => e.Key != Key.None && e.Button.panel != null).Select(e => (NameOf(e.Key), e.Name)).Concat(MoreKeys).Append(("F1", "Show or hide the cheats"));
            foreach (var (keys, does) in lines)
            {
                var row = Box(_keyList, "key");
                var key = new Label(keys);
                key.AddToClassList("key-name");
                row.Add(key);
                row.Add(new Label(does));
            }
        }

        static string NameOf(Key key) => key == Key.LeftArrow ? "Left arrow" : key == Key.Escape ? "Esc" : key.ToString().Replace("Digit", "");

        // Under the button, to its left, so that it stays inside the window.
        void ShowTip(VisualElement over)
        {
            while (over != null && string.IsNullOrEmpty(over.tooltip)) over = over.parent;
            _tip.style.display = over == null ? DisplayStyle.None : DisplayStyle.Flex;
            if (over == null) return;
            _tip.text = over.tooltip;
            var at = _root.WorldToLocal(over.worldBound);
            bool right = at.center.x > _root.layout.width / 2;
            _tip.style.top = at.yMax + 4;
            _tip.style.left = right ? StyleKeyword.Auto : at.xMin;
            _tip.style.right = right ? _root.layout.width - at.xMax : StyleKeyword.Auto;
        }

        void OnDestroy() => (Time.timeScale, Time.captureDeltaTime) = (1, 0);
    }
}

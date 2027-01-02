using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer;
using VContainer.Unity;

namespace Gamebox.UI
{
    // Opens windows over everything else, the newest on top. Queued ones wait until no window is open.
    public class Windows : MonoBehaviour
    {
        [SerializeField] Transform _root;

        readonly InputAction _back = new(binding: "<Keyboard>/escape"); // the key itself misses the first press of a keyboard when it is as short as Android's back gesture
        readonly List<Window> _open = new();
        Task _queue = Task.CompletedTask;
        IObjectResolver _resolver, _samples; // _samples = the systems of a window that a cheat shows
        SoundPlayer _sounds;
        Haptics _haptics;
        CheatList _cheats;
        Themes _themes;
        Settings _settings;
        int _loading, _age; // whoever opened a window at another _age is gone
        bool _jumps;

        // Also while one still loads, so that a double tap opens one window.
        public bool AnyOpen => _open.Count + _loading > 0;

        // Escape, or Android's back button, when no window takes it. The screen in front listens.
        public event Action BackPressed;

        // For buttons that do not use Bind yet.
        public void Click()
        {
            _sounds.Play(_themes.Current.Click);
            _haptics.Play(Haptic.Tick);
        }

        [Inject]
        public void Construct(IObjectResolver resolver, SoundPlayer sounds, Haptics haptics, CheatList cheats, Themes themes, Settings settings)
        {
            (_resolver, _sounds, _haptics, _cheats, _themes, _settings) = (resolver, sounds, haptics, cheats, themes, settings);
            Buttons.Pressed = Press;
        }

        void Press(Button button)
        {
            Click();
            var window = button.GetComponentInParent<Window>(true);
            if (window != null) window.Chosen = button.name;
            _cheats.Note(CheatList.Buttons, $"{button.name} on {(window != null ? window.GetType().Name : SceneManager.GetActiveScene().name)}");
        }

        // Done when the window has closed. setup runs before it is seen.
        public Task<T> Show<T>(Action<T> setup = null) where T : Window => Show(setup, _age);

        async Task<T> Show<T>(Action<T> setup, int age) where T : Window
        {
            var load = Addressables.LoadAssetAsync<GameObject>(typeof(T).Name);
            try
            {
                GameObject prefab;
                _loading++;
                try { prefab = await load.Task; }
                finally { _loading--; }
                if (this == null || age != _age) throw new OperationCanceledException(); // the app closed while it loaded, or a jump left its scene
                var window = (_samples ?? _resolver).Instantiate(prefab, _root).GetComponent<T>();
                setup?.Invoke(window);
                _open.Add(window);
                window.Open(_themes.Current.Motion, _settings.ReduceMotion);
                float since = Time.realtimeSinceStartup;
                _cheats.Note(CheatList.Windows, $"{typeof(T).Name} opened");
                await window.Closed;
                _open.Remove(window);
                _cheats.Note(CheatList.Windows, FormattableString.Invariant($"{typeof(T).Name} closed after {Time.realtimeSinceStartup - since:0.0} s with {window.Chosen ?? "no button"}"));
                if (age != _age) throw new OperationCanceledException();
                return window;
            }
            finally { load.Release(); }
        }

        // For a cheat: a window with systems of its own, so that it pays, costs and saves nothing. Windows that it opens get them too.
        public async Task ShowSample<T>(Action<T, IObjectResolver> setup = null) where T : Window
        {
            if (AnyOpen) return;
            using var samples = MakeSamples();
            _samples = samples;
            try { await Show<T>(w => setup?.Invoke(w, samples)); }
            finally
            {
                _samples = null;
                _themes.Show(); // the window may have shown another
            }
        }

        public Func<IScopedObjectResolver> MakeSamples { get; set; }

        // For popups that can come several at once, as after a level.
        public Task<T> Queue<T>(Action<T> setup = null) where T : Window
        {
            var turn = Next(_queue, setup, _age);
            _queue = turn;
            return turn;
        }

        async Task<T> Next<T>(Task before, Action<T> setup, int age) where T : Window
        {
            try { await before; }
            catch (OperationCanceledException) { } // its scene was closed
            catch (Exception e) { Debug.LogException(e); }
            while (AnyOpen && age == _age) await Awaitable.NextFrameAsync(destroyCancellationToken);
            return await Show(setup, age);
        }

        // For a cheat: to another scene from anywhere. The windows of the old one close once it is gone, so that it decides nothing any more;
        // those that load or wait their turn never open.
        public async Task Jump(Scenes scenes, string scene)
        {
            if (scenes.IsBusy) return;
            var old = _open.ToArray();
            _age++;
            _jumps = true;
            scenes.Opened += CloseOld;
            try { await scenes.Open(scene); }
            finally
            {
                scenes.Opened -= CloseOld;
                _jumps = false;
            }

            void CloseOld(string _)
            {
                foreach (var window in old)
                    if (window != null) window.Close();
            }
        }

        void OnEnable() => _back.Enable();
        void OnDisable()
        {
            _age++; // the app closes, or a cheat starts it again
            _back.Disable();
        }

        void OnDestroy()
        {
            _back.Dispose();
            if (Buttons.Pressed?.Target as Windows == this) Buttons.Pressed = null;
        }

        void Update()
        {
            if (!_back.WasPressedThisFrame() || _loading > 0 || _jumps) return;
            if (_open.Count > 0) _open[^1].Back();
            else BackPressed?.Invoke();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using VContainer;
using VContainer.Unity;

namespace Gamebox.UI
{
    // Opens windows over everything else, the newest on top. Queued ones wait until no window is open.
    public class Windows : MonoBehaviour
    {
        [SerializeField] Transform _root;
        [SerializeField] AudioClip _click;

        readonly InputAction _back = new(binding: "<Keyboard>/escape"); // the key itself misses the first press of a keyboard when it is as short as Android's back gesture
        readonly List<Window> _open = new();
        Task _queue = Task.CompletedTask;
        IObjectResolver _resolver;
        SoundPlayer _sounds;
        Haptics _haptics;
        int _loading;

        // Also while one still loads, so that a double tap opens one window.
        public bool AnyOpen => _open.Count + _loading > 0;

        // Escape, or Android's back button, when no window takes it. The screen in front listens.
        public event Action BackPressed;

        // Buttons outside of windows use it too.
        public void Click()
        {
            _sounds.Play(_click);
            _haptics.Play(Haptic.Tick);
        }

        [Inject]
        public void Construct(IObjectResolver resolver, SoundPlayer sounds, Haptics haptics) => (_resolver, _sounds, _haptics) = (resolver, sounds, haptics);

        // Done when the window has closed. setup runs before it is seen.
        public async Task<T> Show<T>(Action<T> setup = null) where T : Window
        {
            var load = Addressables.LoadAssetAsync<GameObject>(typeof(T).Name);
            try
            {
                GameObject prefab;
                _loading++;
                try { prefab = await load.Task; }
                finally { _loading--; }
                if (this == null) throw new OperationCanceledException(); // the app closed while it loaded
                var window = _resolver.Instantiate(prefab, _root).GetComponent<T>();
                window.Clicked = Click;
                setup?.Invoke(window);
                _open.Add(window);
                window.Open();
                await window.Closed;
                _open.Remove(window);
                return window;
            }
            finally { load.Release(); }
        }

        // For popups that can come several at once, as after a level.
        public Task<T> Queue<T>(Action<T> setup = null) where T : Window
        {
            var turn = Next(_queue, setup);
            _queue = turn;
            return turn;
        }

        async Task<T> Next<T>(Task before, Action<T> setup) where T : Window
        {
            try { await before; }
            catch (Exception e) { Debug.LogException(e); }
            while (AnyOpen) await Awaitable.NextFrameAsync(destroyCancellationToken);
            return await Show(setup);
        }

        public void CloseAll()
        {
            foreach (var window in _open.ToArray()) window.Close();
        }

        void OnEnable() => _back.Enable();
        void OnDisable() => _back.Disable();
        void OnDestroy() => _back.Dispose();

        void Update()
        {
            if (!_back.WasPressedThisFrame() || _loading > 0) return;
            if (_open.Count > 0) _open[^1].Back();
            else BackPressed?.Invoke();
        }
    }
}

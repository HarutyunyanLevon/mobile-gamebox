using System;
using System.Threading.Tasks;
using PrimeTween;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Gamebox.Core
{
    // Changes scenes behind a curtain.
    public class Scenes : MonoBehaviour
    {
        [SerializeField] CanvasGroup _curtain;
        [SerializeField] float _fade = 0.22f; // seconds each way
        [SerializeField] string _hub = "Hub";

        public bool IsBusy { get; private set; }
        public string Hub => _hub;
        public string Current { get; private set; }
        public event Action<string> Opened; // the old scene is gone, the curtain is still closed

        public Task OpenHub() => Open(_hub);

        public async Task Open(string scene)
        {
            if (IsBusy) return;
            IsBusy = true;
            _curtain.blocksRaycasts = true;
            try
            {
                if (_curtain.alpha < 1) await Tween.Alpha(_curtain, 1, _fade, useUnscaledTime: true);
                await Addressables.LoadSceneAsync(scene).Task;
                Current = scene;
                Opened?.Invoke(scene);
            }
            finally
            {
                await Tween.Alpha(_curtain, 0, _fade, useUnscaledTime: true);
                _curtain.blocksRaycasts = false;
                IsBusy = false;
            }
        }
    }
}

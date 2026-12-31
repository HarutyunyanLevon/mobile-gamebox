using System;
using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.UI;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Hub
{
    // The first screen: a tile for each module, and the shared windows.
    public partial class HubScreen : MonoBehaviour
    {
        [SerializeField] ModuleTile _tile; // copied for each module
        [SerializeField] Button _inventory, _settings;
        [SerializeField] Message _quit;
        [SerializeField] RectTransform _between; // all of the screen: goes between the open cheats

        // For HubScreen.Cheats.cs, which a release build has not.
        partial void CheatsFrame();
        partial void RemoveCheats();

        Windows _windows;
        Scenes _scenes;

        [Inject]
        public void Construct(ModuleAsset[] modules, Scenes scenes, Windows windows, Progress progress)
        {
            (_windows, _scenes) = (windows, scenes);
            windows.BackPressed += AskToQuit;
            foreach (var module in modules)
            {
                var tile = Instantiate(_tile, _tile.transform.parent);
                tile.Setup(module, progress.LineOf(module), () => Tap(() => scenes.Open(module.Scene)));
            }
            _inventory.Bind(() => Tap(() => windows.Show<InventoryWindow>()));
            _settings.Bind(() => Tap(() => windows.Show<SettingsWindow>()));
        }

        // A double tap opens only one window or game.
        void Tap(Func<Task> open)
        {
            if (!_windows.AnyOpen && !_scenes.IsBusy) Background.Run(open());
        }

        void AskToQuit()
        {
            if (!_scenes.IsBusy) Background.Run(Quit());
        }

        async Task Quit()
        {
            var ask = await _windows.Show<MessageWindow>(w => w.Setup(_quit));
            if (ask.Confirmed) Application.Quit();
        }

        void Update() => CheatsFrame();

        void OnDestroy()
        {
            if (_windows != null) _windows.BackPressed -= AskToQuit;
            RemoveCheats();
        }
    }
}

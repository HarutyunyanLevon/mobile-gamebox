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
        [SerializeField] Button _quests, _achievements, _inventory, _settings;
        [SerializeField] GameObject _questsDot, _achievementsDot; // something to claim
        [SerializeField] RectTransform _between; // all of the screen: goes between the open cheats

        // For HubScreen.Cheats.cs, which a release build has not.
        partial void CheatsFrame();
        partial void RemoveCheats();

        Tasks _tasks;
        Windows _windows;
        Scenes _scenes;

        [Inject]
        public void Construct(ModuleAsset[] modules, Scenes scenes, Windows windows, Tasks tasks)
        {
            (_tasks, _windows, _scenes) = (tasks, windows, scenes);
            windows.BackPressed += AskToQuit;
            foreach (var module in modules)
            {
                var tile = Instantiate(_tile, _tile.transform.parent);
                tile.Setup(module, () => Tap(() => scenes.Open(module.Scene)));
            }
            Bind(_quests, () => windows.Show<TasksWindow>(w => w.Setup(tasks.Quests)));
            Bind(_achievements, () => windows.Show<TasksWindow>(w => w.Setup(tasks.Achievements)));
            Bind(_inventory, () => windows.Show<InventoryWindow>());
            Bind(_settings, () => windows.Show<SettingsWindow>());

            void Bind(Button button, Func<Task> open) => button.onClick.AddListener(() => Tap(open));
        }

        // A double tap opens only one window or game.
        void Tap(Func<Task> open)
        {
            if (_windows.AnyOpen || _scenes.IsBusy) return;
            _windows.Click();
            Background.Run(open());
        }

        void AskToQuit()
        {
            if (!_scenes.IsBusy) Background.Run(Quit());
        }

        async Task Quit()
        {
            var ask = await _windows.Show<MessageWindow>(w => w.Setup("Quit?", "Your progress is saved.", "Quit", "Stay", mainIsNo: true));
            if (ask.Confirmed) Application.Quit();
        }

        void Update()
        {
            _questsDot.SetActive(_tasks.Quests.AnyToClaim);
            _achievementsDot.SetActive(_tasks.Achievements.AnyToClaim);
            CheatsFrame();
        }

        void OnDestroy()
        {
            if (_windows != null) _windows.BackPressed -= AskToQuit;
            RemoveCheats();
        }
    }
}

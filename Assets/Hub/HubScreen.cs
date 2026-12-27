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
    public class HubScreen : MonoBehaviour
    {
        [SerializeField] ModuleAsset[] _modules;
        [SerializeField] ModuleTile _tile; // copied for each module
        [SerializeField] Button _quests, _achievements, _inventory, _settings;
        [SerializeField] GameObject _questsDot, _achievementsDot; // something to claim
        [SerializeField] DialogAsset _welcome;

        Tasks _tasks;

        [Inject]
        public void Construct(Scenes scenes, Windows windows, Tasks tasks, Story story)
        {
            _tasks = tasks;
            foreach (var module in _modules)
            {
                var tile = Instantiate(_tile, _tile.transform.parent);
                tile.Setup(module, () => { windows.Click(); Background.Run(scenes.Open(module.Scene)); });
            }
            Bind(_quests, () => windows.Show<TasksWindow>(w => w.Setup(tasks.Quests)));
            Bind(_achievements, () => windows.Show<TasksWindow>(w => w.Setup(tasks.Achievements)));
            Bind(_inventory, () => windows.Show<InventoryWindow>());
            Bind(_settings, () => windows.Show<SettingsWindow>());
            Background.Run(story.PlayOnce(_welcome));

            void Bind(Button button, Func<Task> open) => button.onClick.AddListener(() => { windows.Click(); Background.Run(open()); });
        }

        void Update()
        {
            _questsDot.SetActive(_tasks.Quests.AnyToClaim);
            _achievementsDot.SetActive(_tasks.Achievements.AnyToClaim);
        }
    }
}

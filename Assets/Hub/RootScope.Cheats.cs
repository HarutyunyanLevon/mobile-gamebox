#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

namespace Gamebox.Hub
{
    // The cheats that the hub and every game have, and what the shared systems tell the logs.
    public partial class RootScope
    {
        const string BootScene = "Assets/Hub/Boot.unity";

        bool _asks;

        partial void AddCheats(IObjectResolver resolver)
        {
            var cheats = resolver.Resolve<CheatList>();
            var save = resolver.Resolve<SaveFile>();
            var tasks = resolver.Resolve<Tasks>();
            cheats.AddChip(CheatList.Shared, "Go to", "Hub", () => GoTo(_scenes.Hub), () => _scenes.Current == _scenes.Hub);
            foreach (var module in _modules)
                if (module.Scene != "") cheats.AddChip(CheatList.Shared, "Go to", module.Title, () => GoTo(module.Scene), () => _scenes.Current == module.Scene);
            cheats.Add(CheatList.Shared, CommonCheat.Mute, "Mute", () => AudioListener.volume = AudioListener.volume > 0 ? 0 : 1, () => AudioListener.volume == 0);
            cheats.Add(CheatList.Shared, CommonCheat.App, "Delete the save and quit", () => Background.Run(Ask("Delete the save?", "All progress is lost, and the app closes.", "Delete", () => { save.Delete(); Application.Quit(); })), "quit");
            foreach (var state in _states)
                cheats.AddChip(CheatList.Shared, "Ready states", state.name, () => Background.Run(Ask($"{state.name}?", "It replaces your progress, and the app starts again.", "Replace", () => { save.Replace(state.text); Restart(); })));
            MetaCheats.Add(cheats, tasks.Quests, tasks.Achievements, resolver.Resolve<Story>(), _tutorial);
            EconomyCheats.Add(cheats, resolver.Resolve<Inventory>(), resolver.Resolve<Lives>(), _economy, resolver.Resolve<Clock>());

            _windows.Opened += window => cheats.Note(CheatList.Windows, $"Opened {window.GetType().Name}");
            _windows.Closed += window => cheats.Note(CheatList.Windows, $"Closed {window.GetType().Name}");
            _scenes.Opened += scene => cheats.Note(CheatList.Windows, $"Scene {scene}");
        }

        void GoTo(string scene)
        {
            if (_scenes.IsBusy) return;
            _cheatPanel.Close();
            _tutorial.Hide();
            Background.Run(_windows.Jump(_scenes, scene));
        }

        async Task Ask(string title, string text, string yes, Action then)
        {
            if (_asks || _scenes.IsBusy) return;
            _asks = true;
            _cheatPanel.Close();
            try
            {
                var ask = await _windows.Show<MessageWindow>(w => w.Setup(title, text, yes, "Keep it", mainIsNo: true));
                if (ask.Confirmed) then();
            }
            finally { _asks = false; }
        }

        // From the first scene. The old systems go before it makes the new ones, and after the old scene, which still needs them.
        void Restart()
        {
            SceneManager.sceneLoaded += DestroyOld;
            SceneManager.LoadScene(BootScene);

            void DestroyOld(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= DestroyOld;
                DestroyImmediate(gameObject);
            }
        }
    }
}
#endif

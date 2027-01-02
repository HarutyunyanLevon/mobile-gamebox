#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.Plain;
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
        const string WindowTab = "windows", SceneChoice = "scene";
        const string TimeTab = "time", Minutes = "minutes", Days = "days", RealTime = "realtime";
        const string SaveTab = "savefile", State = "state", Write = "write", Delete = "delete";
        const string SettingsTab = "settings", Sound = "sound", Vibration = "haptics", ReduceMotion = "reducemotion";
        const string ThemesTab = "themes", Theme = "theme", NextTheme = "nexttheme";
        const int SampleCoins = 1000;

        bool _asks;

        partial void AddCheats(IObjectResolver resolver)
        {
            var cheats = resolver.Resolve<CheatList>();
            var save = resolver.Resolve<SaveFile>();
            var clock = resolver.Resolve<Clock>();
            var settings = resolver.Resolve<Settings>();
            cheats.Asks = (title, text, then) => Background.Run(Ask(title, text, cheats.NameOf(CommonCheat.No), then));
            _logWriter.Use(cheats);
            _cheatPanel.Light = (back, on) => back.GetComponent<ThemedImage>().Role = on ? PictureRole.TileOn : PictureRole.Tile;
            _cheatPanel.ColorOf = level => resolver.Resolve<Themes>().Current.Find(level == LogLevel.Warning ? TextRole.Warning : TextRole.Error).Color;
            _windows.MakeSamples = () => Samples(resolver);

            EconomyCheats.Add(cheats, resolver.Resolve<Inventory>(), resolver.Resolve<Refills>(), resolver.Resolve<Rewards>(), _economy);
            MetaCheats.Add(cheats, resolver.Resolve<Tasks>(), resolver.Resolve<Story>());

            cheats.Open(WindowTab);
            var scenes = _modules.Where(m => m.Scene != "").Select(m => (m.Title, m.Scene)).Prepend((_scenes.Hub, _scenes.Hub)).ToArray();
            cheats.BindChoices(WindowTab, SceneChoice, () => scenes.Select(s => new CheatList.Choice(s.Item1, () => GoTo(s.Item2), () => _scenes.Current == s.Item2)));
            cheats.BindChoices(WindowTab, CommonCheat.Window, SampleWindows);

            cheats.Open(TimeTab);
            cheats.BindAmount(TimeTab, Minutes, n => Move(TimeSpan.FromMinutes(n)));
            cheats.BindAmount(TimeTab, Days, n => Move(TimeSpan.FromDays(n)));
            cheats.Bind(TimeTab, RealTime, () => Move(-clock.Shift));

            cheats.Open(SaveTab);
            cheats.BindChoices(SaveTab, State, () => _states.Select(s => new CheatList.Choice(s.name, () => { save.Replace(s.text); Restart(); })));
            cheats.Bind(SaveTab, Write, save.Write);
            cheats.Bind(SaveTab, Delete, () => { save.Delete(); Application.Quit(); });

            cheats.Open(SettingsTab);
            cheats.Bind(SettingsTab, CommonCheat.Mute, () => AudioListener.volume = AudioListener.volume > 0 ? 0 : 1, () => AudioListener.volume == 0);
            cheats.Bind(SettingsTab, Sound, () => settings.Sound = !settings.Sound, () => settings.Sound);
            cheats.Bind(SettingsTab, Vibration, () => settings.Haptics = !settings.Haptics, () => settings.Haptics);
            cheats.Bind(SettingsTab, ReduceMotion, () => settings.ReduceMotion = !settings.ReduceMotion, () => settings.ReduceMotion);

            var themes = resolver.Resolve<Themes>();
            cheats.Open(ThemesTab);
            cheats.BindChoices(ThemesTab, Theme, () => _themes.Themes.Select(t => new CheatList.Choice(t.Title, () => themes.Use(t, CheatList.Reason), () => themes.Current == t)));
            cheats.Bind(ThemesTab, NextTheme, () => themes.Next(CheatList.Reason));

            _scenes.Opened += scene => cheats.Note(CheatList.Windows, $"Scene {scene}");
            settings.Changed += (name, on) => cheats.Note(CheatList.App, $"{name} is {(on ? "on" : "off")}");
            save.Written += () => cheats.Note(CheatList.App, "Saved");
            _sounds.Played += clip => cheats.Note(CheatList.Sounds, clip.name);
            resolver.Resolve<Haptics>().Played += haptic => cheats.Note(CheatList.Sounds, $"Vibration {haptic}");

            void Move(TimeSpan by)
            {
                clock.Shift += by;
                cheats.Note(CheatList.App, FormattableString.Invariant($"The clock is moved by {by}, now {clock.UtcNow.ToLocalTime():yyyy-MM-dd HH:mm}"));
            }
        }

        // Every shared window, with the texts and numbers of the real assets.
        IEnumerable<CheatList.Choice> SampleWindows()
        {
            yield return Sample<SettingsWindow>();
            yield return Sample<InventoryWindow>();
            yield return Sample<NoLivesWindow>((_, samples) => samples.Resolve<Refills>().Lives.Set(0, ""));
            yield return Sample<RewardWindow>((w, _) => w.Setup(_meta.Quests.Tasks[0].Title, _economy.Start));
            yield return Sample<TasksWindow>((w, samples) =>
            {
                var book = new TaskBook(_meta.Achievements, samples.Resolve<SaveFile>(), samples.Resolve<Signals>(), samples.Resolve<Clock>(), samples.Resolve<CheatList>());
                book.CompleteAll(); // not those of Tasks, which show toasts
                w.Setup(book);
            });
            yield return Sample<MessageWindow>((w, _) => w.Setup(_meta.Quests.Title, _meta.Quests.Tasks[0].Title));
            yield return Sample<PauseWindow>((w, _) => w.Setup(_meta.Quests.Title, _meta.Quests.Tasks[0].Title));

            CheatList.Choice Sample<T>(Action<T, IObjectResolver> setup = null) where T : Window => new(typeof(T).Name, () => Background.Run(_windows.ShowSample(setup)));
        }

        // The systems of a window that a cheat shows: a player of their own, whose save is never written.
        IScopedObjectResolver Samples(IObjectResolver resolver)
        {
            var scope = resolver.CreateScope(builder =>
            {
                builder.Register(_ => new SaveFile(""), Lifetime.Singleton);
                builder.Register(_ => new CheatList(), Lifetime.Singleton);
                AddSystems(builder);
            });
            scope.Resolve<Settings>().Theme = resolver.Resolve<Themes>().Current.Id;
            scope.Resolve<Inventory>().Add(_economy.Coins, SampleCoins, "");
            return scope;
        }

        void GoTo(string scene)
        {
            if (_scenes.IsBusy) return;
            Background.Run(_windows.Jump(_scenes, scene));
        }

        async Task Ask(string title, string text, string no, Action then)
        {
            if (_asks || _scenes.IsBusy) return;
            _asks = true;
            bool listed = _cheatPanel.IsOpen;
            _cheatPanel.Close(); // it covers the question
            try
            {
                var ask = await _windows.Show<MessageWindow>(w => w.Setup(title, text, null, no, true));
                if (listed && !_cheatPanel.IsOpen) _cheatPanel.Toggle(); // after a yes the cheat itself closes it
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

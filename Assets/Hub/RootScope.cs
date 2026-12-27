using System.IO;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;
using VContainer.Unity;

namespace Gamebox.Hub
{
    // Makes every shared system once for the whole app. The scene scopes find it as their parent.
    public class RootScope : LifetimeScope
    {
        [SerializeField] EconomyAsset _economy;
        [SerializeField] MetaAsset _meta;
        [SerializeField] SoundPlayer _sounds;
        [SerializeField] SaveWriter _saveWriter;
        [SerializeField] Scenes _scenes;
        [SerializeField] Windows _windows;
        [SerializeField] Toasts _toasts;
        [SerializeField] TutorialOverlay _tutorial;
        [SerializeField] CheatPanel _cheatPanel;
        [SerializeField] int _frameRate = 60;

        protected override void Configure(IContainerBuilder builder)
        {
            Application.targetFrameRate = _frameRate;

            builder.Register(_ => new SaveFile(Path.Combine(Application.persistentDataPath, "save.json")), Lifetime.Singleton);
            builder.Register(_ => new Clock(), Lifetime.Singleton);
            builder.Register<Signals>(Lifetime.Singleton);
            builder.Register<Settings>(Lifetime.Singleton);
            builder.Register<Haptics>(Lifetime.Singleton);
            builder.Register<CheatList>(Lifetime.Singleton);
            builder.RegisterComponent(_sounds);
            builder.RegisterComponent(_scenes);
            builder.RegisterComponent(_windows);
            builder.RegisterComponent(_toasts);
            builder.RegisterComponent(_tutorial);

            builder.RegisterInstance(_economy);
            builder.Register<Inventory>(Lifetime.Singleton);
            builder.Register<Lives>(Lifetime.Singleton);
            builder.Register<Rewards>(Lifetime.Singleton);

            builder.RegisterInstance(_meta);
            builder.Register<Tasks>(Lifetime.Singleton);
            builder.Register<Story>(Lifetime.Singleton);

            builder.RegisterBuildCallback(Begin);
        }

        void Begin(IObjectResolver resolver)
        {
            var save = resolver.Resolve<SaveFile>();
            var cheats = resolver.Resolve<CheatList>();
            var tasks = resolver.Resolve<Tasks>(); // counts from the start
            _saveWriter.Use(save);
            _sounds.Use(resolver.Resolve<Settings>());
            _cheatPanel.Use(cheats);
            cheats.Add("App", "Mute", () => AudioListener.volume = AudioListener.volume > 0 ? 0 : 1, "mute", Key.M, () => AudioListener.volume == 0);
            cheats.Add("App", "Delete the save and quit", () => { save.Delete(); Application.Quit(); }, "quit");
            MetaCheats.Add(cheats, tasks.Quests, tasks.Achievements, resolver.Resolve<Story>());
            EconomyCheats.Add(cheats, resolver.Resolve<Inventory>(), resolver.Resolve<Lives>(), _economy, resolver.Resolve<Clock>());
        }
    }
}

using System.IO;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.UI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Gamebox.Hub
{
    // Makes every shared system once for the whole app. The scene scopes find it as their parent.
    public partial class RootScope : LifetimeScope
    {
        [SerializeField] EconomyAsset _economy;
        [SerializeField] MetaAsset _meta;
        [SerializeField] ThemesAsset _themes;
        [SerializeField] SoundPlayer _sounds;
        [SerializeField] SaveWriter _saveWriter;
        [SerializeField] Scenes _scenes;
        [SerializeField] Windows _windows;
        [SerializeField] Toasts _toasts;
        [SerializeField] TutorialOverlay _tutorial;
        [SerializeField] Flights _flights; // over the windows, for rewards
        [SerializeField] CheatPanel _cheatPanel;
        [SerializeField] int _frameRate = 60;
        [SerializeField] ModuleAsset[] _modules; // the games, in the hub's order
        [SerializeField] CheatSheetAsset[] _sheets; // the common one, one for each system and one for each game
        [SerializeField] LogWriter _logWriter;
        [SerializeField] TextAsset[] _states; // saves for the cheats: a line "key json" for each part

        partial void AddCheats(IObjectResolver resolver); // in RootScope.Cheats.cs, which a release build has not

        protected override void Configure(IContainerBuilder builder)
        {
            Application.targetFrameRate = _frameRate;

            builder.Register(_ => new SaveFile(Path.Combine(SaveFile.Folder, "save.json")), Lifetime.Singleton);
            builder.Register(_ => new Clock(), Lifetime.Singleton);
            builder.Register(_ => new CheatList(_sheets), Lifetime.Singleton);
            builder.Register<Counters>(Lifetime.Singleton);
            builder.RegisterComponent(_sounds);
            builder.RegisterComponent(_scenes);
            builder.RegisterComponent(_windows);
            builder.RegisterComponent(_toasts);
            builder.RegisterComponent(_tutorial);
            builder.RegisterComponent(_flights);

            builder.RegisterInstance(_modules);
            builder.RegisterInstance(_economy);
            builder.RegisterInstance(_meta);
            builder.RegisterInstance(_themes);
            AddSystems(builder);
            builder.Register<Themes>(Lifetime.Singleton); // also of the sample windows: there is one look
            builder.RegisterBuildCallback(Begin);
        }

        // What keeps something in the save. The windows that a cheat shows get another set of these.
        static void AddSystems(IContainerBuilder builder)
        {
            builder.Register<Signals>(Lifetime.Singleton);
            builder.Register<Settings>(Lifetime.Singleton);
            builder.Register<Haptics>(Lifetime.Singleton);
            builder.Register<Inventory>(Lifetime.Singleton);
            builder.Register<Refills>(Lifetime.Singleton);
            builder.Register<Boosters>(Lifetime.Singleton);
            builder.Register<Rewards>(Lifetime.Singleton);
            builder.Register<Tasks>(Lifetime.Singleton);
            builder.Register<Story>(Lifetime.Singleton);
            builder.Register<Progress>(Lifetime.Singleton);
        }

        void Begin(IObjectResolver resolver)
        {
            var save = resolver.Resolve<SaveFile>();
            resolver.Resolve<Tasks>(); // counts from the start
            resolver.Resolve<Themes>().Show();
            _saveWriter.Use(save);
            _sounds.Use(resolver.Resolve<Settings>());
            _cheatPanel.Use(resolver.Resolve<CheatList>());
            _scenes.Opened += _ => _flights.LandAll(); // behind the curtain: the counter they fly to is gone
            AddCheats(resolver);
        }
    }
}

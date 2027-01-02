using System;
using Gamebox.Cheats;
using Gamebox.Core;

namespace Gamebox.UI
{
    // The look that the player has chosen.
    public class Themes
    {
        readonly Settings _settings;
        readonly CheatList _cheats;

        public Themes(ThemesAsset asset, Settings settings, CheatList cheats)
        {
            (Asset, _settings, _cheats) = (asset, settings, cheats);
            Current = asset.Find(settings.Theme) ?? asset.Default; // the saved id stays until the player chooses: a later version may know it again
        }

        public ThemesAsset Asset { get; }
        public ThemeAsset Current { get; private set; }
        public event Action Changed;

        // At once for everything in view. What comes later takes it when it is switched on.
        public void Use(ThemeAsset theme, string reason)
        {
            if (_settings.Theme != theme.Id) _settings.Theme = theme.Id;
            if (theme == Current) return;
            Current = theme;
            Show();
            _cheats.Note(CheatList.Themes, $"Theme {theme.Title}, from {reason}");
            Changed?.Invoke();
        }

        public void Next(string reason) => Use(Asset.Themes[(Array.IndexOf(Asset.Themes, Current) + 1) % Asset.Themes.Length], reason);

        // At the start, and after a window with sample data, which has a theme of its own.
        public void Show() => Themed.Theme = Current;
    }
}

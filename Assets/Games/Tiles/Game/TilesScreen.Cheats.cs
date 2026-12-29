#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Gamebox.Tiles.Rules;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gamebox.Tiles
{
    // The tile game's cheats. Undo, take out, shuffle and magnet have no buttons in the game yet.
    public partial class TilesScreen
    {
        const string Cheats = "Tiles";
        const float RobotPause = 0.25f; // seconds of game time between two taps

        readonly System.Random _random = new();
        bool _autoplay;
        float _robotWaits;

        partial void AddCheats()
        {
            _cheats.Add(Cheats, "Win", () => _game.Win(), "win", Key.W);
            _cheats.Add(Cheats, "Lose", () => _game.Lose(), "lose", Key.E);
            _cheats.Add(Cheats, "Next level", () => { if (CanPlay) Begin(_career.Jump(_career.Level % _career.Count + 1)); }, "more", Key.N);
            _cheats.Add(Cheats, "The level again, from its next seed", () => { if (CanPlay) Begin(_career.RestartWithNextSeed()); }, "restart", Key.R);
            _cheats.Add(Cheats, "Undo", () => _game.Undo(), "minus", Key.U);
            _cheats.Add(Cheats, "Take tiles out of the tray", () => _game.TakeOut(), "items", Key.T);
            _cheats.Add(Cheats, "Shuffle", () => _game.Shuffle(), "reshuffle", Key.S);
            _cheats.Add(Cheats, "Magnet", () => _game.Magnet(), "star", Key.B);
            _cheats.Add(Cheats, "Autoplay", () => _autoplay = !_autoplay, "auto", Key.A, () => _autoplay);
        }

        partial void RemoveCheats() => _cheats?.Remove(Cheats);

        partial void CheatsFrame()
        {
            if (!_autoplay || !CanPlay || _game.Result != Result.Playing || (_robotWaits += Time.deltaTime) < RobotPause) return;
            _robotWaits = 0;
            _game.Tap(Robot.Careful.Choose(_game, _random));
        }
    }
}
#endif

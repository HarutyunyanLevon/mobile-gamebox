using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Tiles;
using Gamebox.Tiles.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Gamebox.PlayTests
{
    // The tile game with fingers: faster than the tiles fly, and two at once.
    public partial class WholeAppTest
    {
        const int TilesTile = 3;
        const float TapEvery = 1 / 12f; // seconds

        TilesScreen _tiles;
        PileView _pile;
        int _finger;

        TilesGame Tiles => Get<TilesGame>(_tiles, "_game");

        IEnumerator OpenTiles()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Test"); // without the cheats beside the game
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Talk();
            yield return Open<TilesScreen>(TilesTile, talk: false);
            _tiles = Object.FindAnyObjectByType<TilesScreen>();
            _pile = Object.FindAnyObjectByType<PileView>();
            yield return new WaitForSecondsRealtime(2 * Settle); // the curtain
            Object.FindAnyObjectByType<CheatSides>().IsOpen = false;
        }

        // What was dealt, from its seed: the taps that win.
        int[] Solution()
        {
            var asset = Get<TilesAsset>(_tiles, "_asset");
            uint random = Tiles.Seed;
            return Dealer.Deal(asset.Levels[0].Level, Tiles.Pile, asset.Config.Config.Slots, ref random).Order;
        }

        // Fingers that come down in one frame and leave in a later one.
        IEnumerator Touch(params int[] tiles)
        {
            var at = tiles.Select(t => (Vector2)Camera.main.WorldToScreenPoint(_pile.WorldOf(t))).ToArray();
            int first = _finger + 1;
            _finger += tiles.Length;
            foreach (var phase in new[] { TouchPhase.Began, TouchPhase.Ended })
            {
                for (int i = 0; i < at.Length; i++) InputSystem.QueueStateEvent(Touchscreen.current, new TouchState { touchId = first + i, phase = phase, position = at[i] });
                yield return null;
            }
        }

        // The view runs behind the game, and must end where it is.
        IEnumerator SameTray()
        {
            yield return Until(() => _pile.IsAtRest, "the tiles to land");
            CollectionAssert.AreEqual(Tiles.Tray, Get<List<int>>(_pile, "_tray"), "the shown tray");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PlaysATileLevelWithFastFingers()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Shoot("tiles");
            yield return null; // the window has its size again
            var order = Solution();
            int mostTray = 0;
            bool flew = false;
            float next = Time.realtimeSinceStartup;
            for (int i = 0; i < order.Length; i++)
            {
                while (Time.realtimeSinceStartup < next) yield return null;
                next += TapEvery;
                yield return Touch(order[i]);
                Assert.AreEqual(order.Length - i - 1, Tiles.Left, $"tap {i} counts at once");
                flew |= !_pile.IsAtRest;
                mostTray = Mathf.Max(mostTray, Tiles.Tray.Count);
                if (i != order.Length / 2) continue;
                Screenshots.Take("tiles-playing");
                yield return SameTray();
                next = Time.realtimeSinceStartup;
            }
            Assert.True(flew, "taps came while tiles flew");
            Assert.Less(mostTray, Tiles.Slots);
            Assert.AreEqual(Result.Won, Tiles.Result);
            Assert.False(_pile.IsAtRest, "the last tile still flies");
            Assert.Null(Find("Yes"), "the window waits for it");
            yield return Until(() => Find("Yes"), "the win");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("tiles-won");
            yield return Press("Yes");
            Assert.Greater(Tiles.Left, order.Length, "the next level");
            Shoot("tiles-second");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TwoFingersInOneFrameTakeTwoTiles()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            var order = Solution();
            int done = 0;
            // Until the next two of the order are free at the same time.
            while (!Tiles.IsFree(order[done + 1])) yield return Touch(order[done++]);
            yield return Until(() => _pile.IsAtRest, "the tiles to land");
            int left = Tiles.Left;
            yield return Touch(order[done], order[done + 1]);
            Assert.AreEqual(left - 2, Tiles.Left);

            // A covered tile only shakes.
            int covered = Enumerable.Range(0, Tiles.Pile.Count).First(t => Tiles.PlaceOf(t) == Place.Pile && !Tiles.IsFree(t));
            Tiles.Tap(covered);
            yield return null;
            Assert.AreEqual(left - 2, Tiles.Left);

            yield return SameTray();

            // A lost level: the window comes after the landing, and going on makes room.
            Tiles.Lose();
            Assert.AreEqual(Result.Lost, Tiles.Result);
            yield return Until(() => Find("Yes"), "the loss");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("tiles-lost");
            yield return Press("Yes");
            Assert.AreEqual(Result.Playing, Tiles.Result);
            yield return Until(() => _pile.IsAtRest, "the tiles beside the pile");
            Shoot("tiles-out");
            yield return null;
            left = Tiles.Left;
            yield return Touch(Tiles.Out[0]);
            Assert.AreEqual(left - 1, Tiles.Left, "they can be tapped there");
            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<Gamebox.Hub.HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
        }
    }
}

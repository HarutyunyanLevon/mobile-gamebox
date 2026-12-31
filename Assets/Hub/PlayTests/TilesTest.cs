using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Hub;
using Gamebox.Meta;
using Gamebox.Tiles;
using Gamebox.Tiles.Rules;
using Gamebox.Plain;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using VContainer;
using AllocatesNothing = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Gamebox.PlayTests
{
    // Special Delivery with fingers: faster than the stamps fly, and two at once. Then the route, the windows and what they cost.
    public partial class WholeAppTest
    {
        const int TilesTile = 3, EveryBlocker = 30; // a level
        const float TapEvery = 1 / 12f; // seconds

        TilesScreen _tiles;
        LevelView _level;
        int _finger;

        TilesCareer Career => Get<TilesCareer>(_tiles, "_career");
        TilesGame Tiles => Career.Game;
        static Inventory Owned => Root.Container.Resolve<Inventory>();
        int LivesLeft => Get<IRefill>(_tiles, "_lives").Count;
        ItemAsset TakeOuts => Get<TilesAsset>(_tiles, "_asset").Boosters[(int)Booster.TakeOut];
        RouteView Route => Object.FindAnyObjectByType<RouteView>(); // null while a level is in front

        IEnumerator OpenTiles()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Test"); // without the cheats beside the game
            yield return StartInHub();
            yield return EnterTiles();
        }

        IEnumerator EnterTiles()
        {
            yield return new WaitForSecondsRealtime(Settle);
            yield return Open<TilesScreen>(TilesTile);
            _tiles = Object.FindAnyObjectByType<TilesScreen>();
            _level = Get<LevelView>(_tiles, "_level");
            yield return new WaitForSecondsRealtime(2 * Settle); // the curtain
            Object.FindAnyObjectByType<CheatSides>().IsOpen = false;
        }

        void Enter(int level) => typeof(TilesScreen).GetMethod("Enter", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_tiles, new object[] { Career.Jump(level) });
        void TapHouse(int level) => Route.GetComponentsInChildren<RouteHouse>(true).First(h => h.name == $"House {level}").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

        IEnumerator AtRest() => Until(() => _level.IsAtRest, "the stamps to rest");

        // Fingers that come down in one frame and leave in a later one.
        IEnumerator Touch(params int[] tiles)
        {
            var at = tiles.Select(t => (Vector2)Camera.main.WorldToScreenPoint(_level.WorldOf(t))).ToArray();
            int first = _finger + 1;
            _finger += tiles.Length;
            foreach (var phase in new[] { TouchPhase.Began, TouchPhase.Ended })
            {
                for (int i = 0; i < at.Length; i++) InputSystem.QueueStateEvent(Touchscreen.current, new TouchState { touchId = first + i, phase = phase, position = at[i] });
                yield return null;
            }
        }

        // The winning order as fast as a finger can. A stamp that a courier still carries is tapped again.
        IEnumerator PlayToTheEnd(string shot = null)
        {
            yield return AtRest();
            int half = Tiles.Left / 2, missed = 0;
            float next = Time.realtimeSinceStartup;
            while (Tiles.Result == Result.Playing)
            {
                while (Time.realtimeSinceStartup < next) yield return null;
                next += TapEvery;
                int left = Tiles.Left, tile = Tiles.Hint();
                Assert.GreaterOrEqual(tile, 0, "the winning order goes on");
                yield return Touch(tile);
                missed = Tiles.Left < left ? 0 : missed + 1;
                Assert.Less(missed, 30, $"stamp {tile} cannot be taken");
                if (shot == null || left != half) continue;
                Shoot(shot);
                yield return null; // the window has its size again
                next = Time.realtimeSinceStartup;
            }
            Assert.AreEqual(Result.Won, Tiles.Result);
            Assert.False(_level.IsAtRest, "the last stamp still flies");
        }

        // The renderers can have the right sprites and the screen still another picture, so this reads the screen: free stamps, the shelf and the bag.
        void LooksAsDrawn()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return; // -nographics
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c.enabled).ToArray();
            foreach (var canvas in canvases) canvas.enabled = false; // the hand of the lesson lies over stamps
            var screen = Screenshots.Draw(1080, 1920);
            foreach (var canvas in canvases) canvas.enabled = true;

            var look = Get<TilesAsset>(_tiles, "_asset").Look;
            var free = Enumerable.Range(0, Tiles.Pile.Count).Where(Tiles.IsFree).ToArray();
            Assert.IsNotEmpty(free);
            foreach (int tile in free) Compare(look.Faces[Tiles.PictureOf(tile)], _level.WorldOf(tile));
            Compare(look.Shelf, Vector3.zero);
            Compare(look.BagOpen, Vector3.zero);
            Object.Destroy(screen);

            void Compare(Sprite sprite, Vector3 near)
            {
                const int Points = 16; // each way
                const float Part = 0.7f; // of the sprite, around its middle
                const float MostOff = 0.1f; // right ones are 0.03 off, the two stamps that are most alike 0.18
                var shown = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.sprite == sprite).OrderBy(r => (r.transform.position - near).sqrMagnitude).FirstOrDefault();
                Assert.NotNull(shown, $"{sprite.name} is drawn");
                var file = new Texture2D(2, 2);
                file.LoadImage(File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(sprite)));
                var camera = Camera.main;
                float off = 0, pixels = screen.height / (2 * camera.orthographicSize);
                int count = 0;
                for (int i = 0; i < Points * Points; i++)
                {
                    var at = Vector2.one / 2 + (new Vector2(i % Points + 0.5f, i / Points + 0.5f) / Points - Vector2.one / 2) * Part;
                    var want = file.GetPixel((int)(at.x * file.width), (int)(at.y * file.height));
                    if (want.a < 1) continue;
                    var place = (Vector2)(shown.transform.TransformPoint((at * sprite.rect.size - sprite.pivot) / sprite.pixelsPerUnit) - camera.transform.position) * pixels;
                    var got = screen.GetPixel((int)(screen.width / 2f + place.x), (int)(screen.height / 2f + place.y));
                    off += (Mathf.Abs(want.r - got.r) + Mathf.Abs(want.g - got.g) + Mathf.Abs(want.b - got.b)) / 3;
                    count++;
                }
                Object.Destroy(file);
                Assert.Greater(count, 0, $"{sprite.name} has solid points");
                Assert.Less(off / count, MostOff, $"{sprite.name} at {shown.transform.position} shows another picture");
            }
        }

        IEnumerator TheResult(string shot)
        {
            yield return Until(() => Object.FindAnyObjectByType<TilesResultWindow>(), "the result");
            yield return new WaitForSecondsRealtime(4 * Settle);
            Shoot(shot);
            yield return null;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PlaysFromTheHubAlongTheRoute()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Assert.Null(Route, "a new player sees level 1 at once");
            Assert.AreEqual(1, Career.Level);
            yield return AtRest();
            Shoot("tiles-first");
            yield return null;
            LooksAsDrawn();
            yield return null;

            var sent = new List<Signal>();
            var signals = Get<Signals>(_tiles, "_signals");
            signals.Sent += sent.Add;
            int coins = Owned.Coins, lives = LivesLeft, bundles = Tiles.Left / TilesGame.Triple;
            yield return PlayToTheEnd("tiles-playing");
            yield return TheResult("tiles-won");
            Assert.AreEqual((coins + 30 + 5 * Career[1].Stars, lives), (Owned.Coins, LivesLeft));
            Assert.AreEqual((bundles, 1), (sent.Count(s => s.Kind == SignalKind.BundleTied), sent.Count(s => s.Kind == SignalKind.LevelWon)));
            signals.Sent -= sent.Add;
            Assert.Null(Object.FindAnyObjectByType<RewardWindow>(), "a few coins fly to the counter");
            var row = GameObject.Find("Coin row").transform;
            Assert.AreEqual($"+{Owned.Coins - coins}", TextOf(row.Find("Coins").GetComponent("TextMeshProUGUI")), "what was won, not what there is");
            Assert.AreEqual(Counters.PlaceOf((RectTransform)row), Root.Container.Resolve<Counters>().PlaceOf(Get<TilesAsset>(_tiles, "_asset").Coins), "they fly to it");
            Assert.True(Logged("flies"));
            var progress = Root.Container.Resolve<Progress>();
            Assert.AreEqual((1, Career[1].Stars), (progress.Wins("tiles", "Level 1"), progress.Stars("tiles", "Level 1")));

            yield return Press("Route");
            Assert.NotNull(Route);
            yield return new WaitForSecondsRealtime(4 * Settle); // he walks
            Shoot("tiles-route");
            yield return null;
            var list = Get<ScrollRect>(Route, "_scroll");
            float seen = list.verticalNormalizedPosition;
            yield return hands.Drag(new Vector2(Screen.width, Screen.height) / 2, new Vector2(Screen.width * 0.5f, Screen.height * 0.25f));
            Assert.Greater(list.verticalNormalizedPosition, seen, "a finger scrolls the route");
            yield return Press("Main");
            Assert.AreEqual((2, Result.Playing), (Career.Level, Tiles.Result));

            // Away in the middle, to the hub and back: the pile waits, and nothing is paid for it.
            yield return AtRest();
            for (int i = 0; i < 4; i++) yield return Touch(Tiles.Hint());
            yield return AtRest();
            int left = Tiles.Left;
            yield return Press("Home");
            yield return Press("Pause leave");
            Assert.NotNull(Route, "the pause window goes to the route first");
            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return EnterTiles();
            Assert.NotNull(Route);
            Assert.AreEqual((2, lives), (Career.Waiting, LivesLeft));
            Shoot("tiles-route-waiting");
            yield return null;
            yield return Press("Main");
            Assert.AreEqual((2, left), (Career.Level, Tiles.Left));
            var undo = Get<TilesAsset>(_tiles, "_asset").Boosters[(int)Booster.Undo];
            int undos = Owned.Count(undo);
            yield return PlayToTheEnd();
            yield return TheResult("tiles-won-undo");
            Assert.AreEqual(undos + 3, Owned.Count(undo), "given before it is shown");
            yield return Press("Next");
            Assert.NotNull(Object.FindAnyObjectByType<RewardWindow>(), "a booster is big");
            yield return Press("Collect");
            Assert.AreEqual((3, undos + 3), (Career.Level, Owned.Count(undo)), "straight on, with a gift");

            yield return AtRest();
            Background.Run(Get<Windows>(_tiles, "_windows").Show<InventoryWindow>());
            yield return new WaitForSecondsRealtime(2 * Settle);
            Shoot("tiles-boosters");
            yield return null;
            var boosters = Root.Container.Resolve<Boosters>();
            var locked = Object.FindObjectsByType<InventoryRow>().Single(r => r.Item.Is(TakeOuts));
            var buy = locked.GetComponentInChildren<Button>();
            int opensAfter = boosters.OpensAfter(TakeOuts);
            Assert.Greater(opensAfter, 0);
            Assert.GreaterOrEqual(Owned.Coins, TakeOuts.Price);
            Assert.False(buy.interactable, "locked");
            StringAssert.Contains($"{opensAfter}", TextOf(locked.transform.Find("Text").GetComponent("TextMeshProUGUI")));
            boosters.Lock(TakeOuts, 0);
            Assert.True(buy.interactable, "open");
            yield return Press("Close");
            boosters.Lock(TakeOuts, opensAfter); // the closed window does not listen any more
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TwoFingersInOneFrameTakeTwoTiles()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            yield return AtRest();
            int left = Tiles.Left;
            var free = Enumerable.Range(0, Tiles.Pile.Count).Where(Tiles.IsFree).Take(2).ToArray();
            yield return Touch(free);
            Assert.AreEqual(left - 2, Tiles.Left);
            CollectionAssert.IsSubsetOf(free, Tiles.Tray);

            // A covered one only shakes.
            int covered = Enumerable.Range(0, Tiles.Pile.Count).First(t => Tiles.PlaceOf(t) == Place.Pile && !Tiles.IsFree(t));
            Tiles.Tap(covered);
            yield return null;
            Assert.AreEqual(left - 2, Tiles.Left);

            yield return AtRest();
            var update = (Action)Delegate.CreateDelegate(typeof(Action), _level, typeof(LevelView).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance));
            Tiles.Tap(Tiles.Hint());
            update();
            Assert.IsFalse(_level.IsAtRest);
            Assert.That(() => update(), AllocatesNothing.Not.AllocatingGCMemory(), "a frame of a flight");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator GoesOnOnceAfterALossThenLosesALife()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            yield return AtRest();
            Owned.Add(Get<TilesAsset>(_tiles, "_asset").Coins, 200, "a test");
            while (Owned.TrySpend(TakeOuts, 1, "a test")) { }
            int coins = Owned.Coins, lives = LivesLeft;
            uint seed = Tiles.Seed;

            Tiles.Lose();
            yield return Until(() => Find("Go on"), "the loss");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tiles-lost");
            yield return null;

            // The app closes there: the same window comes back, and nothing is lost.
            Get<SaveFile>(_tiles, "_save").Write();
            Object.DestroyImmediate(_tiles.gameObject); // before the window, whose end would be an answer
            Object.DestroyImmediate(Object.FindAnyObjectByType<RootScope>().gameObject);
            yield return OpenTiles();
            yield return Until(() => Find("Go on"), "the loss again");
            Assert.AreEqual((coins, lives), (Owned.Coins, LivesLeft));

            yield return new WaitForSecondsRealtime(Settle);
            var goOn = Find("Go on");
            goOn.onClick.Invoke();
            goOn.onClick.Invoke();
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual((coins - TakeOuts.Price, 0, Result.Playing), (Owned.Coins, Owned.Count(TakeOuts), Tiles.Result), "paid once");
            yield return AtRest();
            Shoot("tiles-aside");
            yield return null;
            int left = Tiles.Left;
            yield return Touch(Tiles.Out[0]);
            Assert.AreEqual(left - 1, Tiles.Left, "they can be tapped there");

            Tiles.Lose();
            yield return Until(() => Find("Again"), "the second loss");
            Assert.Null(Find("Go on"), "once in each try");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tiles-lost-last");
            yield return null;
            yield return Press("Again");
            Assert.AreEqual((lives - 1, 1, Result.Playing), (LivesLeft, Career[1].Losses, Tiles.Result));
            Assert.AreNotEqual(seed, Tiles.Seed, "another deal");

            // Giving up is free before the first tap, and costs a life after it.
            yield return AtRest();
            yield return Press("Give up");
            Assert.NotNull(Route);
            Assert.AreEqual(lives - 1, LivesLeft);
            yield return Press("Main");
            yield return AtRest();
            yield return Touch(Tiles.Hint());
            yield return Press("Give up");
            Shoot("tiles-give-up");
            yield return null;
            yield return Press("Yes");
            Assert.NotNull(Route);
            Assert.AreEqual((lives - 2, 2), (LivesLeft, Career[1].Losses));

            // Too few coins to go on, and the window says so.
            yield return Press("Main");
            yield return AtRest();
            Assert.True(Owned.TrySpend(Get<TilesAsset>(_tiles, "_asset").Coins, Owned.Coins, "a test"));
            Tiles.Lose();
            yield return Until(() => Find("Again"), "the third loss");
            Assert.Null(Find("Go on"), "it cannot be paid");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tiles-lost-poor");
            yield return null;
        }

        // The quest here counts every signal.
        [UnityTest, Timeout(240000)]
        public IEnumerator ABoosterThatWorksIsSpentAndCountedOnce()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Career.OpenAll();
            Enter(12);
            yield return AtRest();
            var items = Get<TilesAsset>(_tiles, "_asset").Boosters;
            foreach (var item in items) Owned.Add(item, 5, "a test");
            var quest = ScriptableObject.CreateInstance<TaskAsset>();
            (quest.Id, quest.Title, quest.Signal, quest.SignalId, quest.Target) = ("test", "Test", SignalKind.BoosterUsed, "", 99);
            var list = ScriptableObject.CreateInstance<TaskListAsset>();
            (list.Id, list.Title, list.Tasks, list.PerDay) = ("test", "Test", new[] { quest }, 0);
            using var book = new TaskBook(list, new SaveFile(""), Root.Container.Resolve<Signals>(), Root.Container.Resolve<Clock>(), new CheatList());

            yield return Use("Undo", Booster.Undo, 0, 0, "refused: nothing to put back");
            yield return Use("TakeOut", Booster.TakeOut, 0, 0, "refused: the shelf is empty");
            Tiles.Tap(FreeOf(1));
            yield return Use("Undo", Booster.Undo, 1, 1, "undo");
            Tiles.Tap(FreeOf(1));
            yield return Use("TakeOut", Booster.TakeOut, 1, 1, "take out");
            Get<TilesProgress>(Career, "_progress").Route.Game.FreeTakeOuts = 1;
            Tiles.Tap(FreeOf(1));
            yield return Use("TakeOut", Booster.TakeOut, 0, 1, "a free one");
            yield return Use("Shuffle", Booster.Shuffle, 1, 1, "shuffle");
            yield return Use("Magnet", Booster.Magnet, 1, 1, "magnet, which moves many stamps");
            Tiles.Lose();
            yield return Until(() => Find("Go on"), "the full shelf");
            yield return new WaitForSecondsRealtime(Settle);
            yield return Use("Go on", Booster.TakeOut, 1, 1, "going on");
            Assert.AreEqual(Result.Playing, Tiles.Result);

            IEnumerator Use(string button, Booster booster, int spent, int counted, string what)
            {
                yield return Frames();
                yield return AtRest();
                int had = Owned.Count(items[(int)booster]), told = book.Progress(quest), coins = Owned.Coins;
                Find(button).onClick.Invoke();
                yield return Frames();
                Assert.AreEqual((had - spent, told + counted, coins), (Owned.Count(items[(int)booster]), book.Progress(quest), Owned.Coins), what);
            }
        }

        // The rules put it beside the pile at once, the player still sees it in the pile.
        [UnityTest, Timeout(240000)]
        public IEnumerator AStampThatWaitsForItsPigeonCanBeTapped()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Career.OpenAll();
            var pile = Get<PileView>(_level, "_pile");
            int places = 0;
            foreach (int level in new[] { 10, 20, 30 })
            {
                Enter(level);
                yield return AtRest();
                Assert.True(Tiles.ClearGold());
                yield return null;
                int seen = -1;
                foreach (int tile in Tiles.Out)
                    for (int i = 0; i < 9; i++)
                    {
                        pile.Pose(tile, out var at, out float size, out _);
                        at += (new Vector2(i % 3 - 1, i / 3 - 1) * 0.35f + Vector2.one * 0.04f) * size; // never on the edge of a neighbour
                        if (OnTop(at) != tile) continue;
                        Assert.AreEqual(tile, _level.TileAt(Camera.main.WorldToScreenPoint(pile.transform.TransformPoint(pile.Painter.Place(at)))), $"level {level}");
                        (seen, places) = (tile, places + 1);
                    }
                if (seen >= 0) Assert.True(Tiles.Tap(seen));
                yield return AtRest(); // its pigeon leaves without it
            }
            Assert.Greater(places, 0);

            int OnTop(Vector2 at) => Tiles.Pile.DrawOrder.LastOrDefault(t =>
            {
                if (Tiles.PlaceOf(t) is not (Place.Pile or Place.Out)) return false;
                pile.Pose(t, out var middle, out float size, out _);
                return Mathf.Abs(at.x - middle.x) <= size / 2 && Mathf.Abs(at.y - middle.y) <= size / 2;
            });
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheLastLifeIsNotSpentForNothing()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Career.OpenAll();
            Enter(12);
            yield return AtRest();
            Tiles.Tap(Tiles.Hint());
            yield return AtRest();
            int left = Tiles.Left;
            yield return Press("Home");
            yield return Press("Pause leave");
            while (LivesLeft > 1) Get<IRefill>(_tiles, "_lives").TrySpend(1, "a test");
            TapHouse(1);
            yield return Until(() => Object.FindAnyObjectByType<MessageWindow>(), "the question");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tiles-last-life");
            yield return null;
            yield return Press("Yes");
            Assert.AreEqual((12, left, 1), (Career.Level, Tiles.Left, LivesLeft), "on with the one that waits");
        }

        // A label that was never switched on gets no OnDestroy, so it must not listen yet.
        [UnityTest, Timeout(240000)]
        public IEnumerator NothingListensToTheCoinsAfterItIsGone()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            var inventory = Owned;
            var boosters = Root.Container.Resolve<Boosters>();
            var takeOut = TakeOuts;
            Assert.Greater(boosters.OpensAfter(takeOut), 0);
            yield return Press("Home");
            yield return Press("Games"); // the route was never seen
            yield return HubWithoutTheDead();
            yield return EnterTiles();
            Career.OpenAll();
            yield return Press("Home");
            yield return Press("Pause leave");
            yield return Press("Home");
            yield return HubWithoutTheDead();
            yield return EnterTiles(); // no level is seen
            yield return Press("Home");
            yield return HubWithoutTheDead();

            IEnumerator HubWithoutTheDead()
            {
                yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
                yield return new WaitForSecondsRealtime(Settle);
                var dead = Get<System.Delegate>(inventory, "Changed").GetInvocationList().Concat(Get<System.Delegate>(boosters, "Changed")?.GetInvocationList() ?? Array.Empty<System.Delegate>()).Select(d => d.Target as Object).Where(o => o is not null && o == null);
                CollectionAssert.IsEmpty(dead.Select(o => o.GetType().Name));
                Assert.AreEqual(0, boosters.OpensAfter(takeOut), "no lock is left");
                Assert.IsEmpty(Root.Container.Resolve<Story>().Tales);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator WinsALevelWithEveryBlocker()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Enter(EveryBlocker);
            yield return AtRest();
            var blockers = Enumerable.Range(0, Tiles.Pile.Count).Select(Tiles.BlockerOn).Distinct().ToArray();
            CollectionAssert.IsSubsetOf(new[] { Blocker.Seal, Blocker.String, Blocker.Envelope, Blocker.Ink }, blockers);
            Shoot("tiles-blockers");
            yield return null;
            yield return PlayToTheEnd("tiles-blockers-half");
            yield return TheResult("tiles-won-hard");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator DeliversTheLetterAndFillsAPage()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Career.OpenAll();
            yield return Press("Home");
            yield return Press("Pause leave");
            Assert.NotNull(Route);
            Shoot("tiles-route-done");
            yield return null;

            Owned.Add(Get<TilesAsset>(_tiles, "_asset").Coins, 12345, "a test");
            yield return new WaitForSecondsRealtime(2 * Settle); // it counts up
            Shoot("tiles-route-rich");
            yield return null;
            yield return Press("Settings");
            Assert.NotNull(Object.FindAnyObjectByType<SettingsWindow>());
            yield return Press("Close");

            // Without lives the letter is a way on.
            while (Get<IRefill>(_tiles, "_lives").TrySpend(1, "a test")) { }
            TapHouse(29);
            yield return Until(() => Object.FindAnyObjectByType<NoLivesWindow>(), "no lives");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tiles-no-lives");
            yield return null;
            yield return Press("Close");
            yield return Until(() => Object.FindAnyObjectByType<LetterWindow>(), "the letter");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tiles-letter");
            yield return null;
            int coins = Owned.Coins;
            yield return Press("Play");
            Assert.True(Career.IsLetter);
            // One clear of a stamp in this letter fills its page.
            int picture = Tiles.PictureOf(Enumerable.Range(0, Tiles.Pile.Count).First(t => Tiles.KindOf(t) != TileLevel.GoldKind));
            Career.FillPage(picture / Get<TilesAsset>(_tiles, "_asset").Config.Config.PageSize);
            Get<TilesProgress>(Career, "_progress").Clears[picture] = Career.ClearsNeeded(picture) - 1;
            yield return PlayToTheEnd();
            yield return TheResult("tiles-won-letter");
            Assert.AreEqual((coins + 50 + 100, LetterState.Delivered), (Owned.Coins, Career.Letter), "the letter and the page");

            yield return Press("Route");
            yield return Press("Collect");
            yield return Until(() => Object.FindAnyObjectByType<AlbumWindow>(), "the full page");
            yield return new WaitForSecondsRealtime(4 * Settle);
            Shoot("tiles-album");
            yield return null;
            yield return Press("Close");
            yield return Press("Album"); // from its first page
            yield return Press("Next");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tiles-album-second");
            yield return null;
            for (int page = 3; page <= 5; page++)
            {
                yield return Press("Next");
                Shoot($"tiles-album-{page}");
                yield return null;
            }
            yield return Press("Close");
            Assert.NotNull(Route);
            yield return Press("Letter");
            Shoot("tiles-letter-delivered");
            yield return null;
            coins = Owned.Coins;
            yield return Press("Play");
            Assert.AreEqual(coins, Owned.Coins);
            Assert.NotNull(Route, "nothing to play until tomorrow");
        }
    }
}

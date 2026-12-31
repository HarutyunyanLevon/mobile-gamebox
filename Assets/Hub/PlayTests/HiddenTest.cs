using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Gamebox.Cheats;
using Gamebox.Economy;
using Gamebox.Hidden;
using Gamebox.Hidden.Rules;
using Gamebox.Hub;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using VContainer;
using AllocatesNothing = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    public partial class WholeAppTest
    {
        const int OfficeTile = 2;

        HiddenScreen _office;
        HiddenGame _lost;
        VisitView _visit;

        IEnumerator OpenOffice()
        {
            yield return StartInHub();
            yield return Open<HiddenScreen>(OfficeTile);
            _office = Object.FindAnyObjectByType<HiddenScreen>();
            (_lost, _visit) = (Get<HiddenGame>(_office, "_game"), Get<VisitView>(_office, "_view"));
            yield return Until(() => Get<SceneAsset>(_office, "_pictures") != null, "the pictures of the scene");
            yield return new WaitForSecondsRealtime(2 * Settle);
            Object.FindAnyObjectByType<CheatSides>().IsOpen = false; // they lie on the scene in the test's window
        }

        Vector2 ScreenOf(System.Numerics.Vector2 px) => _visit.ScreenOf(px);
        bool Within(System.Numerics.Vector2 px) => _visit.View.ToView(px) is var at && at.X > 20 && at.Y > 20 && at.X < _visit.View.View.X - 20 && at.Y < _visit.View.View.Y - 20;
        LayerData[] Layers => _lost.SceneOf(_lost.Visit.Scene).layers;
        Wish[] Wishes => Enumerable.Range(0, _lost.Config.Slots).Select(_lost.WishAt).Where(w => w != null).ToArray();
        static System.Numerics.Vector2 PlaceOn(LayerData l) => l.Contains(l.Middle) ? l.Middle : new(l.outlines[0].points[0], l.outlines[0].points[1]);

        // Drags the scene until the place can be tapped, then taps it.
        IEnumerator TapScene(Hands hands, System.Numerics.Vector2 px)
        {
            yield return null; // after a picture the scene still has the size of that picture
            Vector2 middle = _visit.Pointer.transform.TransformPoint(_visit.Pointer.rectTransform.rect.center);
            for (int i = 0; i < 12 && !Within(px); i++)
            {
                var way = Vector2.ClampMagnitude(ScreenOf(px) - middle, 0.25f * Screen.height);
                yield return hands.Drag(middle + way / 2, middle - way / 2);
                for (var last = new System.Numerics.Vector2(); last != _visit.View.Middle;) // it glides
                {
                    last = _visit.View.Middle;
                    yield return null;
                }
            }
            Assert.True(Within(px), $"{px} cannot be reached");
            yield return hands.ClickAt(ScreenOf(px));
        }

        // The hand's places are pixels of the window, so the window itself gets each size.
        IEnumerator ShootHand(string name)
        {
            var (w, h) = (Screen.width, Screen.height);
            foreach (var (end, width, height) in new[] { ("", 1080, 1920), ("-tall", 1080, 2400), ("-tablet", 1536, 2048), (null, w, h) })
            {
                UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "Test");
                yield return Until(() => Screen.width == width && Screen.height == height, $"a window of {width} x {height}");
                yield return new WaitForSecondsRealtime(1.1f); // the hand is at its end
                if (end != null) Screenshots.Take(name + end, width, height);
                yield return null;
            }
        }

        IEnumerator FindByHand(Hands hands, Wish wish)
        {
            var layer = _lost.TargetOf(wish);
            if (!_lost.IsShown(layer))
            {
                yield return TapScene(hands, _lost.SceneOf(_lost.Visit.Scene).PartOf(layer.inside).Middle);
                Assert.Contains(layer.inside, _lost.Visit.Open, "a tap opens a part");
                yield return new WaitForSecondsRealtime(Settle);
            }
            yield return TapScene(hands, PlaceOn(layer));
            Assert.True(wish.Found, $"a tap finds {wish.Thing} at {PlaceOn(layer)}, view {_visit.View.Middle} x{_visit.View.Zoom}");
        }

        IEnumerator SkipResult(string shot)
        {
            yield return Until(() => Find("Main"), "the result");
            yield return new WaitForSecondsRealtime(4 * Settle);
            Shoot(shot);
            while (!Get<StationView>(_office, "_station").IsOpen)
            {
                string way = new[] { "To station", "Main", "Collect" }.FirstOrDefault(b => Find(b) != null); // Collect: what a new rank brings
                if (way != null) yield return Press(way);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(Settle);
        }

        // As a new player: the first visit by hand, the repairs, a visit in the evening, one that waits, rush hour, and back.
        [UnityTest, Timeout(400000)]
        public IEnumerator PlaysTheLostPropertyOffice()
        {
            using var hands = new Hands();
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Test"); // a phone: a wide window sees too much for the lesson of dragging
            yield return OpenOffice();
            Shoot("office-station-new");
            yield return Press("Start");
            Assert.True(_lost.Visit.Tutorial);
            yield return ShootHand("office-lesson-first");
            var atRest = (Action)Delegate.CreateDelegate(typeof(Action), _visit, typeof(VisitView).GetMethod("Follow", BindingFlags.NonPublic | BindingFlags.Instance));
            var lessons = Get<Lessons>(_office, "_lessons");
            lessons.Tick(true);
            Assert.That(() => { atRest(); lessons.Tick(true); }, AllocatesNothing.Not.AllocatingGCMemory(), "a frame of a lesson");
            var card = Object.FindObjectsByType<WishCard>().First(c => c.IsShown);
            card.OnPointerDown(new(null));
            yield return new WaitForSecondsRealtime(1);
            Shoot("office-card-held");
            card.OnPointerUp(new(null));
            for (Lesson? shown = Lesson.First; _lost.IsPlaying;)
            {
                yield return Until(() => !_lost.IsPlaying || Wishes.Length > 0, "the next wish");
                if (!_lost.IsPlaying) break;
                yield return new WaitForSecondsRealtime(Settle);
                var wish = Wishes[0];
                if (wish.Lesson != shown)
                {
                    yield return new WaitForSecondsRealtime(3); // the thanks
                    yield return ShootHand($"office-lesson-{wish.Lesson}");
                }
                if (wish.Lesson != shown && wish.Lesson == Lesson.Dog)
                {
                    yield return hands.ClickAt(_visit.Dog);
                    yield return new WaitForSecondsRealtime(Settle);
                    Assert.AreEqual(wish.Thing, Object.FindAnyObjectByType<HintView>().Thing, "Biscuit helps");
                    yield return ShootHand("office-paws");
                }
                shown = wish.Lesson;
                yield return FindByHand(hands, wish);
                if (shown == Lesson.First) Screenshots.Take("office-found");
            }
            yield return SkipResult("office-result-first");
            Assert.AreEqual(2, _lost.RankOf("office"), "three stars bring the second rank");
            Assert.False(_visit.gameObject.activeSelf, "nothing is drawn under the station");

            Get<Inventory>(_office, "_inventory").Add(Get<HiddenAsset>(_office, "_asset").Coins, 2000, "a test");
            yield return new WaitForSecondsRealtime(2 * Settle);
            Shoot("office-station");
            foreach (string repair in new[] { "wardrobe", "lamps", "clock" })
            {
                yield return Press("Repair");
                yield return Until(() => _lost.IsRepaired("office", repair), repair);
                yield return new WaitForSecondsRealtime(0.4f);
                Shoot($"office-repair-{repair}");
                yield return null; // the window has its size again
                yield return Until(() => Get<StationView>(_office, "_station").IsOpen && !Get<bool>(_office, "_busy"), "the station");
            }
            yield return new WaitForSecondsRealtime(4 * Settle); // the toasts
            Shoot("office-station-repaired");

            yield return Press("Start");
            Assert.True(_lost.Visit.Evening, "the lamps bring an evening");
            yield return new WaitForSecondsRealtime(2 * Settle);
            Shoot("office-evening");
            yield return FindByHand(hands, Wishes[0]);
            yield return Press("Pause");
            Screenshots.Take("office-pause");
            yield return Press("Pause leave");
            Assert.True(Get<StationView>(_office, "_station").IsOpen);
            Assert.AreEqual(1, _lost.Saved.Finds);
            Shoot("office-station-go-on");
            yield return Press("Start");
            Assert.AreEqual((1, true), (_lost.Visit.Finds, _lost.Visit.Evening), "it goes on where it was");
            _lost.FinishNow();
            yield return SkipResult("office-result");
            yield return Press("Start");
            var before = _lost.Visit;
            _lost.FinishNow();
            yield return Press("Main");
            yield return Until(() => _lost.IsPlaying && _lost.Visit != before || Find("Collect") != null, "the next visit");
            while (!_lost.IsPlaying) yield return Press("Collect"); // a new rank first
            Assert.False(Get<StationView>(_office, "_station").IsOpen, "Next goes on without the station");
            yield return new WaitForSecondsRealtime(2 * Settle);
            Shoot("office-next");
            yield return Press("Pause");
            yield return Press("Pause leave");

            Assert.False(_lost.CanRush("office"));
            while (!_lost.CanRush("office")) _lost.AddRank("office");
            yield return Press("Rush");
            Assert.True(_lost.Visit.Rush);
            float full = _lost.RushLeft;
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual(full, _lost.RushLeft, "the clock waits for the first touch");
            Shoot("office-rush");
            yield return FindByHand(hands, Wishes[0]);
            yield return new WaitForSecondsRealtime(Settle);
            Assert.Less(_lost.RushLeft, full);
            _lost.FinishNow();
            yield return SkipResult("office-result-rush");
            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("hub-with-office");
        }

        // One dog for the game, the service and the cheats. His time runs only in play.
        [UnityTest, Timeout(240000)]
        public IEnumerator SniffsAreTheSameEverywhere()
        {
            yield return OpenOffice();
            yield return Press("Quests");
            Screenshots.Take("office-quests");
            yield return Press("Close");
            var sniffs = Root.Container.Resolve<Refills>().Of(Get<HiddenAsset>(_office, "_asset").Sniffs);
            Object.FindAnyObjectByType<CheatSides>().Press(Key.G); // no tutorial, where they are free
            yield return Same(2);
            yield return new WaitForSecondsRealtime(Settle);
            Find("Dog").onClick.Invoke();
            yield return Same(1);
            Assert.True(Logged("Sniff -1, now 1, from a sniff"));
            _visit.Read(new CatFound(5));
            Assert.AreEqual(5, Flying, "the cat's coins fly where nothing counts them");
            yield return Until(() => Flying == 0, "the coins");

            var visit = _lost.Visit;
            yield return Press("Pause");
            yield return Press("Pause leave");
            var left = sniffs.Next;
            Assert.Less(left.TotalSeconds, 45);
            yield return new WaitForSecondsRealtime(1);
            Assert.AreEqual(left, sniffs.Next, "nobody plays");
            yield return Press("Start");
            Assert.AreSame(visit, _lost.Visit, "it goes on");
            yield return Same(1);
            Assert.LessOrEqual(sniffs.Next, left, "and so does the wait");

            RunCheat("lives", "sniffs", 1);
            yield return Same(2);
            RunCheat("lives", "sniffs", -2);
            yield return Same(0);
            Assert.False(_lost.Sniff(), "he needs a rest");

            yield return Press("Pause");
            yield return Press("Pause leave");
            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            Assert.AreEqual("Rank 1", Root.Container.Resolve<Meta.Progress>().LineOf(Root.Container.Resolve<Core.ModuleAsset[]>().Single(m => m.Id == "hidden")), "the line on the tile");
            Assert.IsEmpty(Root.Container.Resolve<Meta.Story>().Tales, "the closed game tells nothing");

            IEnumerator Same(int count)
            {
                yield return null; // the button follows
                yield return null;
                Assert.AreEqual((count, count, count), (_lost.Sniffs, sniffs.Count, Get<int>(Object.FindAnyObjectByType<DogButton>(), "_shown")), "game, service, button");
            }
        }

        // A visit with every kind of touch, and the cheats of a wide window.
        [UnityTest, Timeout(400000)]
        public IEnumerator OfficeTakesFingersAndCheats()
        {
            using var hands = new Hands();
            yield return OpenOffice();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            while (_lost.NextRankStars("office") != null) _lost.AddRank("office");
            foreach (var _ in new int[3]) sides.Press(Key.N);
            Assert.True(_lost.IsRepaired("office", "clock"), "on the station screen the next step is a repair");
            var cheats = Get<CheatList>(_office, "_cheats");
            yield return null;
            Click("Pictures");
            Click("A");
            yield return new WaitForSecondsRealtime(2 * Settle);
            uint seed = _lost.Visit.Seed;
            string first = Asked();
            sides.Press(Key.G);
            Assert.AreNotEqual(first, Asked());
            cheats.Seed = $"{seed}";
            sides.Press(Key.R);
            Assert.AreEqual((seed, first), (_lost.Visit.Seed, Asked()), "the same seed asks for the same things");
            yield return new WaitForSecondsRealtime(2 * Settle);
            Shoot("office-pictures");

            var view = _visit.View;
            Vector2 middle = _visit.Pointer.transform.TransformPoint(_visit.Pointer.rectTransform.rect.center);
            yield return hands.Pinch(middle, 0.1f * Screen.height, 0.2f * Screen.height);
            Assert.AreEqual(2, view.Zoom, 0.3f, "two fingers come closer");
            var before = view.Middle;
            yield return hands.Drag(middle, middle + new Vector2(0.15f * Screen.height, 0));
            Assert.Less(view.Middle.X, before.X, "the scene follows the finger");
            Shoot("office-near");
            yield return Press("Zoom");
            Assert.AreEqual(1, view.Zoom, 0.01f, "the button shows all again");
            Assert.AreEqual((0, 0), (_lost.Visit.Finds, _lost.Visit.Calms), "no gesture was a tap");

            var update = (Action)Delegate.CreateDelegate(typeof(Action), _office, typeof(HiddenScreen).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance));
            var console = typeof(HiddenScreen).GetField("_console", BindingFlags.NonPublic | BindingFlags.Instance);
            object shown = console.GetValue(_office);
            console.SetValue(_office, null); // it makes a closure each frame, but no released game has it
            update();
            Assert.That(() => update(), AllocatesNothing.Not.AllocatingGCMemory(), "a frame at rest");
            Assert.That(() => { view.Drag(new(3, 0)); update(); }, AllocatesNothing.Not.AllocatingGCMemory(), "a frame of a drag");
            console.SetValue(_office, shown);

            // One that looks like a wanted thing, but is not.
            LayerData Twin() => Wishes.Select(w => Layers.FirstOrDefault(l => l.HasThing && _lost.IsShown(l) && string.IsNullOrEmpty(l.inside) && Wishes.All(o => o.Thing != l.thing) && Alike(l.thing, w.Thing))).FirstOrDefault(l => l != null);
            for (int i = 0; i < 40 && Twin() == null; i++) { sides.Press(Key.G); yield return null; }
            var twin = Twin();
            int points = _lost.Visit.Points;
            yield return TapScene(hands, PlaceOn(twin));
            Assert.AreEqual(points, _lost.Visit.Points);
            Assert.True(_lost.IsShown(twin), "it stays");
            yield return new WaitForSecondsRealtime(0.2f);
            Shoot("office-close");

            int sniffs = _lost.Sniffs;
            Find("Dog").onClick.Invoke();
            Assert.AreEqual(sniffs - 1, _lost.Sniffs);
            yield return new WaitForSecondsRealtime(1);
            Shoot("office-sniff");
            yield return FindByHand(hands, Wishes[0]);
            yield return new WaitForSecondsRealtime(0.15f);
            Screenshots.Take("office-hop");
            yield return new WaitForSecondsRealtime(0.4f);
            Screenshots.Take("office-stamp");
            for (int i = 0; i < 4; i++) _lost.FindNext();
            yield return new WaitForSecondsRealtime(1.2f);
            Screenshots.Take("office-thanks");

            foreach (string kind in new[] { "Words", "Descriptions", "Outlines" })
            {
                Click(kind);
                yield return new WaitForSecondsRealtime(2 * Settle);
                Shoot($"office-{kind}");
                yield return new WaitForSecondsRealtime(5);
                Screenshots.Take($"office-{kind}-quiet");
            }
            // By name any of a family counts, and the hint goes with whichever is found.
            Click("Words");
            Click("A");
            sides.Press(Key.X);
            LayerData Other(Wish w) => Layers.FirstOrDefault(l => l.HasThing && l != _lost.TargetOf(w) && l.thing != w.Thing && _lost.IsShown(l) && Alike(l.thing, w.Thing));
            for (int i = 0; i < 40 && Wishes.All(w => Other(w) == null); i++) { sides.Press(Key.G); sides.Press(Key.X); yield return null; }
            var asked = Wishes.First(w => Other(w) != null);
            _lost.Choose(asked.Slot);
            _lost.Sniff();
            Assert.True(_lost.Sniff(), "the second one lets it hop");
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual(asked.Slot, Object.FindAnyObjectByType<HintView>().Slot);
            Shoot("office-hinted");
            yield return TapScene(hands, PlaceOn(Other(asked)));
            Assert.True(asked.Found);
            yield return null;
            Assert.Null(Object.FindAnyObjectByType<HintView>(), "the circle is gone with its wish");

            var settings = Get<Gamebox.Core.Settings>(_visit, "_settings");
            settings.ReduceMotion = true;
            _lost.FindNext();
            _lost.Choose(-1);
            _lost.Sniff();
            yield return new WaitForSecondsRealtime(1.5f);
            settings.ReduceMotion = false;

            foreach (string arrangement in new[] { "A", "B", "C" })
            {
                Click(arrangement);
                sides.Press(Key.X);
                yield return new WaitForSecondsRealtime(2 * Settle);
                Screenshots.Take($"office-scene-{arrangement}", 2400, 2400);
            }

            Assert.IsNotEmpty(_lost.Visit.Open, "X opens the parts");
            cheats.Log.Info("old");
            sides.Press(Key.G);
            Assert.False(cheats.Log.Visible.Any(e => e.Text == "old"), "a new visit begins with an empty log");
            Assert.AreEqual($"{_lost.Visit.Seed}", cheats.Seed);
            string State() => JsonUtility.ToJson(Get<HiddenState>(_lost, "_state")) + JsonUtility.ToJson(_lost.Visit);
            string untouched = State();
            foreach (var key in new[] { Key.H, Key.D, Key.B }) sides.Press(key);
            Assert.AreEqual(untouched, State(), "a shown wish, and the keys that mean nothing here");
            int held = _lost.Sniffs, found = _lost.Visit.Finds;
            sides.Press(Key.Q);
            Assert.Greater(_lost.Sniffs, held);
            sides.Press(Key.T);
            Assert.True(_lost.EndlessSniffs);
            sides.Press(Key.T);
            sides.Press(Key.N);
            Assert.AreEqual(found + 1, _lost.Visit.Finds, "in a visit the next step is a wish");
            sides.Press(Key.C);
            Assert.IsEmpty(cheats.Log.Visible);
            sides.Press(Key.P);
            Assert.True(cheats.Log.Visible.Single().IsBoard);
            Get<Inventory>(_office, "_inventory").Add(Get<HiddenAsset>(_office, "_asset").Coins, 7, "a test");
            Assert.True(cheats.Log.Visible.Any(e => e.Flag == CheatList.Wallet), "the log tells about coins");

            sides.Press(Key.S);
            string saved = Asked();
            sides.Press(Key.O);
            Assert.True(Get<bool>(_office, "_outlined"));
            sides.Press(Key.H);
            yield return new WaitForSecondsRealtime(Settle);
            sides.IsOpen = true;
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Test");
            yield return Until(() => sides.Fits, "a wide window");
            yield return new WaitForSecondsRealtime(Settle);
            yield return Wide("office-cheats");
            sides.IsOpen = false;
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Test");
            yield return Until(() => !sides.Fits, "a phone");
            sides.Press(Key.O);
            sides.Press(Key.V);
            Assert.True(_lost.Visit.Evening);
            yield return new WaitForSecondsRealtime(3 * Settle);
            Shoot("office-dark");
            sides.Press(Key.Digit8);
            sides.Press(Key.A);
            int finds = _lost.Visit.Finds;
            yield return Until(() => _lost.Visit.Finds > finds, "autoplay");
            sides.Press(Key.A);
            sides.Press(Key.Digit1);
            sides.Press(Key.L);
            Assert.AreEqual(saved, Asked(), "the saved visit is back");
            sides.Press(Key.W);
            yield return SkipResult("office-result-cheat");
            Assert.AreEqual(_lost.Config.DoubleVisits - 1, _lost.DoublesLeft);
            sides.Press(Key.Y);
            Assert.AreEqual(_lost.Config.DoubleVisits, _lost.DoublesLeft, "a new day");
            sides.Press(Key.G);
            Assert.True(_lost.IsPlaying);
            sides.Press(Key.E);
            Assert.AreEqual((false, true), (_lost.IsPlaying, _lost.Saved == null), "broken off");

            string Asked() => string.Join(' ', _lost.Visit.Wishes.Select(w => w.Thing));
            bool Alike(string a, string b) => _lost.SceneOf("office").ThingOf(a).IsAlike(_lost.SceneOf("office").ThingOf(b));
        }
    }
}

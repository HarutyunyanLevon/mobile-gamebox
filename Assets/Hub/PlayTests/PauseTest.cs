using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Economy;
using Gamebox.Hidden;
using Gamebox.Hub;
using Gamebox.Match3;
using Gamebox.Merge;
using Gamebox.Plain;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // The way out and the settings are the same in every game: back opens the pause window, and leaving costs what it says.
    public partial class WholeAppTest
    {
        const float LeastTap = 44f / 375 * 1080; // 44 pt on a phone, in units of the canvas

        static PauseWindow Paused => Object.FindAnyObjectByType<PauseWindow>();
        static IRefill AllLives => Object.FindAnyObjectByType<RootScope>().Container.Resolve<Refills>().Lives;

        static string Cost // the tests don't reference TextMeshPro
        {
            get
            {
                var text = Get<object>(Paused, "_cost");
                return (string)text.GetType().GetProperty("text").GetValue(text);
            }
        }

        static IEnumerator Twice(string name)
        {
            yield return Until(() => Find(name), name);
            yield return new WaitForSecondsRealtime(Settle);
            var button = Find(name);
            Assert.AreSame(button, Hit(button), $"a finger does not reach {name}");
            button.onClick.Invoke();
            button.onClick.Invoke();
            yield return new WaitForSecondsRealtime(Settle);
        }

        // What a finger in the middle of it taps.
        static Button Hit(Button button)
        {
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var rect = (RectTransform)button.transform;
            var at = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, hits);
            return hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<Button>() : null;
        }

        static IEnumerator Back(Hands hands)
        {
            yield return hands.Press(Key.Escape);
            yield return new WaitForSecondsRealtime(Settle);
        }

        static IEnumerator OpenPause(Hands hands)
        {
            yield return Back(hands);
            yield return Until(() => Paused, "the pause window");
            yield return new WaitForSecondsRealtime(Settle);
        }

        static IEnumerator SettingsOpenOnce(string button)
        {
            yield return Twice(button);
            yield return Until(() => Object.FindAnyObjectByType<SettingsWindow>(), "the settings");
            Assert.AreEqual(1, Object.FindObjectsByType<SettingsWindow>(FindObjectsInactive.Exclude).Length, "two taps, one window");
            yield return Press("Close");
            Assert.Null(Object.FindAnyObjectByType<SettingsWindow>());
        }

        static IEnumerator HubAgain()
        {
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
        }

        // Ends with the window open.
        static IEnumerator TryPause(Hands hands, string shot)
        {
            yield return OpenPause(hands);
            Shoot(shot);
            yield return null; // the window has its size again
            yield return Back(hands);
            Assert.Null(Paused, "a second back goes on");
            yield return OpenPause(hands);
            yield return Twice("Go on");
            Assert.Null(Paused, "it goes on");
            yield return OpenPause(hands);
            yield return SettingsOpenOnce("Pause settings");
            Assert.NotNull(Paused, "back from the settings");
            yield return Press("Pause settings");
            yield return Back(hands);
            Assert.Null(Object.FindAnyObjectByType<SettingsWindow>(), "back closes the settings first");
            Assert.NotNull(Paused);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PausesALevelOfMatch3()
        {
            using var hands = new Hands();
            yield return StartInHub();
            yield return OpenMatch3();
            Shoot("levels-settings-button");
            yield return null;
            yield return SettingsOpenOnce("Settings");

            int lives = AllLives.Count, lost = 0;
            void Count(Core.Signal signal) { if (signal.Kind == Core.SignalKind.LevelLost) lost++; }
            var game = Object.FindAnyObjectByType<Match3Game>();
            var signals = Get<Core.Signals>(game, "_signals");
            signals.Sent += Count;
            yield return OpenMix();
            yield return Press("Play");
            var session = Session(game);
            yield return TryPause(hands, "pause-match3");
            Assert.AreEqual("Leaving costs a life.", Cost);
            Assert.AreEqual((session, lives, 0), (Session(game), AllLives.Count, lost), "nothing is lost yet");
            yield return Twice("Pause leave");
            Assert.Null(Session(game));
            Assert.NotNull(Object.FindAnyObjectByType<LevelTile>(), "the list of levels");
            Assert.AreEqual((lives - 1, 1), (AllLives.Count, lost), "a life, once");

            yield return OpenMix();
            yield return Press("Play");
            yield return Twice("Leave");
            Assert.AreEqual(1, Object.FindObjectsByType<PauseWindow>(FindObjectsInactive.Exclude).Length, "the button opens it too, once");
            yield return Press("Go on");
            Call(game, "OnApplicationPause", true);
            yield return Until(() => Paused, "the pause when the app goes away");
            yield return Twice("Games");
            yield return HubAgain();
            Assert.AreEqual((lives - 2, 2), (AllLives.Count, lost), "a life, once");
            signals.Sent -= Count;

            // Without goals there is only a score.
            yield return OpenMatch3();
            Object.FindObjectsByType<LevelTile>(FindObjectsInactive.Exclude).OrderBy(t => t.transform.GetSiblingIndex()).First().GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return Press("Play");
            yield return OpenPause(hands);
            Assert.AreEqual("Your score will not count.", Cost);
            yield return Press("Pause leave");
            Assert.AreEqual(lives - 2, AllLives.Count);
            yield return Back(hands);
            yield return HubAgain();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PausesAVisitToTheOffice()
        {
            using var hands = new Hands();
            yield return OpenOffice();
            Shoot("station-settings-button");
            yield return null;
            yield return SettingsOpenOnce("Settings");
            int lives = AllLives.Count;

            yield return Press("Start");
            _lost.FindNext();
            yield return new WaitForSecondsRealtime(2 * Settle);
            yield return TryPause(hands, "pause-office");
            Assert.AreEqual("Your list waits here for you. Leaving costs nothing.", Cost);
            yield return Twice("Pause leave");
            Assert.True(Get<StationView>(_office, "_station").IsOpen, "the station");
            Assert.AreEqual(1, _lost.Saved.Finds, "the list waits");

            yield return Press("Start");
            Assert.AreEqual(1, _lost.Visit.Finds);
            yield return Press("Pause");
            yield return Twice("Games");
            yield return HubAgain();
            yield return Open<HiddenScreen>(OfficeTile);
            _office = Object.FindAnyObjectByType<HiddenScreen>();
            _lost = Get<Hidden.Rules.HiddenGame>(_office, "_game");
            yield return Until(() => Get<SceneAsset>(_office, "_pictures") != null, "the pictures of the scene");
            Assert.AreEqual(1, _lost.Saved.Finds, "it still waits");

            while (!_lost.CanRush("office")) _lost.AddRank("office");
            yield return Press("Rush");
            yield return OpenPause(hands);
            Assert.AreEqual("This rush hour will not count.", Cost);
            yield return Press("Pause leave");
            Assert.True(Get<StationView>(_office, "_station").IsOpen);
            Assert.AreEqual((1, lives), (_lost.Saved.Finds, AllLives.Count));
            yield return Back(hands);
            yield return HubAgain();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PausesALevelOfSpecialDelivery()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            yield return AtRest();
            int lives = LivesLeft;
            yield return OpenPause(hands);
            Assert.Null(Find("Pause leave"), "a new player has no route yet");
            Shoot("pause-tiles-new");
            yield return null;
            yield return Twice("Games");
            yield return HubAgain();

            yield return EnterTiles();
            Career.OpenAll();
            Enter(12);
            yield return AtRest();
            yield return Touch(Tiles.Hint());
            yield return AtRest();
            int left = Tiles.Left;
            yield return TryPause(hands, "pause-tiles");
            StringAssert.Contains("costs nothing", Cost);
            yield return Twice("Pause leave");
            Assert.NotNull(Route);
            Assert.AreEqual((12, lives), (Career.Waiting, LivesLeft), "it waits");

            yield return Press("Main");
            Assert.AreEqual((12, left), (Career.Level, Tiles.Left));
            yield return AtRest();
            yield return Twice("Home");
            Assert.AreEqual(1, Object.FindObjectsByType<PauseWindow>(FindObjectsInactive.Exclude).Length, "the home button does the same, once");
            yield return Twice("Games");
            yield return HubAgain();
            Assert.AreEqual(lives, AllLives.Count);

            yield return EnterTiles();
            Assert.AreEqual((12, left), (Career.Waiting, Career.Play(12).Left), "it still waits");
            yield return Back(hands);
            yield return HubAgain();
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator BackAndSettingsInTheFlowerShop()
        {
            using var hands = new Hands();
            var (w, h) = (Screen.width, Screen.height);
            yield return StartInHub();
            yield return Open<MergeScreen>(1, talk: true);
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("shop-settings-button");
            yield return null;
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 2400, "Test");
            yield return Until(() => Screen.width == 1080 && Screen.height == 2400, "a tall window");
            using (new Notch(CameraHole))
            {
                yield return new WaitForSecondsRealtime(Settle);
                var button = (RectTransform)Find("Settings").transform;
                var corners = new Vector3[4]; // from below on the left, clockwise
                button.GetWorldCorners(corners);
                Assert.LessOrEqual(corners[1].y, Screen.safeArea.yMax, "clear of the camera hole");
                Assert.GreaterOrEqual(Mathf.Min(button.rect.width, button.rect.height), LeastTap, "big enough for a finger");
            }
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "Test");
            yield return SettingsOpenOnce("Settings");

            var shop = Get<ShopView>(Object.FindAnyObjectByType<MergeScreen>(), "_shop");
            yield return Press("Shop");
            Assert.True(shop.IsOpen);
            yield return Back(hands);
            Assert.False(shop.IsOpen, "back closes the shop");
            Assert.NotNull(Object.FindAnyObjectByType<MergeScreen>());
            yield return Back(hands);
            yield return HubAgain();
        }
    }
}

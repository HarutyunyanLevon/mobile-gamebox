using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Hidden;
using Gamebox.Hidden.Rules;
using Gamebox.Match3;
using Gamebox.Merge;
using Gamebox.Merge.Rules;
using Gamebox.Meta;
using Gamebox.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VContainer;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // Every window, the hub and the bars of each game in one theme, with a picture of each: Logs/shots/theme-<id>-<screen>.
    // Each is open while the theme changes, and nothing that the code has set may be lost by it. One theme alone: FILTER=TourIn.*garden
    public partial class WholeAppTest
    {
        string _tourTheme;

        [UnityTest, Timeout(600000)]
        public IEnumerator TourIn([Values("candy", "post", "garden", "arcade")] string theme)
        {
            _tourTheme = theme;
            yield return StartInHub();
            RunCheat("story", "skip");
            yield return See("hub-new");
            yield return TourSamples("windows");
            yield return TourRoot();

            // What a new player finds locked
            yield return Jump(SceneOf("hidden"));
            yield return See("station-new");
            yield return Jump(SceneOf("match3"));
            yield return See("levels-new");

            var old = Root;
            RunCheat("savefile", "state", "Everything open");
            yield return Press("Yes");
            yield return Until(() => old == null, "the restart");
            yield return Arrive("the hub");
            RunCheat("story", "skip");
            yield return See("hub");
            Screenshots.Take($"theme-{theme}-hub-tablet", 1536, 2048);
            Screenshots.Take($"theme-{theme}-hub-wide", 1080, 1920);

            yield return TourMatch3();
            yield return TourMerge();
            yield return TourHidden();
            yield return TourTiles();
        }

        static string SceneOf(string module) => Games[System.Array.IndexOf(new[] { "match3", "merge", "hidden", "tiles" }, module)];

        // Through every theme and back to the one of the tour.
        IEnumerator See(string screen)
        {
            yield return new WaitForSecondsRealtime(2 * Settle);
            SeeNow(screen);
            yield return null;
        }

        void SeeNow(string screen)
        {
            var fits = new Dictionary<ThemeAsset, Dictionary<TMP_Text, Fit>>();
            foreach (var theme in Looks.Asset.Themes.Where(t => t.Id != _tourTheme).Append(Looks.Asset.Find(_tourTheme)))
            {
                var before = States();
                Looks.Use(theme, "a test");
                CollectionAssert.AreEqual(before, States(), $"{screen}: {theme.Id} has reset something");
                foreach (var image in Object.FindObjectsByType<ThemedImage>(FindObjectsInactive.Exclude))
                {
                    var style = theme.Find(image.Role);
                    Assert.True(style.Color == image.GetComponent<Image>().color, $"{screen}: {image.transform.parent.name}/{image.name}");
                    if (image.Role is PictureRole.Icon or PictureRole.Unlit) continue;
                    Assert.True(style.Sprite == image.GetComponent<Image>().sprite, $"{screen}: {image.transform.parent.name}/{image.name}");
                    Assert.AreEqual(style.Type, image.GetComponent<Image>().type, $"{screen}: {image.transform.parent.name}/{image.name}");
                }
                foreach (var text in Object.FindObjectsByType<ThemedText>(FindObjectsInactive.Exclude))
                {
                    var (style, label) = (theme.Find(text.Role), text.GetComponent<TMP_Text>());
                    string where = $"{screen}: {text.transform.parent.name}/{text.name}";
                    Assert.True(text.OwnColor || style.Color == label.color, where);
                    Assert.AreSame(style.Font, label.font, where);
                    Assert.AreSame(style.Material, label.fontSharedMaterial, where);
                }
                foreach (var button in Object.FindObjectsByType<ThemeButton>(FindObjectsInactive.Exclude))
                    Assert.AreEqual(button.name == $"Theme {theme.Title}", Get<GameObject[]>(button, "_chosen")[0].activeSelf, $"{screen}: the tick at {button.name}");
                fits[theme] = Fits();
            }
            foreach (var (theme, texts) in fits)
                foreach (var (text, fit) in texts)
                {
                    var first = fits[Looks.Asset.Default][text];
                    string what = $"{screen}: {theme.Id}, {text.transform.parent.name}/{text.name} \"{text.text}\"";
                    Assert.True(first.IsCut || !fit.IsCut, $"{what} is cut off");
                    Assert.LessOrEqual(fit.Over, first.Over + 2, $"{what} is larger than its box");
                    Assert.GreaterOrEqual(fit.Size, 0.9f * first.Size, $"{what} is too small");
                }
            Screenshots.Take($"theme-{_tourTheme}-{screen}", 1080, 2400);
        }

        struct Fit
        {
            public bool IsCut;
            public float Over, Size; // units beyond its box, and of the letters
        }

        // How each text that is there stands in its box. A new font has other widths.
        static Dictionary<TMP_Text, Fit> Fits()
        {
            Canvas.ForceUpdateCanvases();
            return Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude).ToDictionary(t => t, text =>
            {
                text.ForceMeshUpdate();
                string shown = new(text.GetParsedText().Where(c => !char.IsControl(c)).ToArray());
                Assert.True(text.font.HasCharacters(shown, out uint[] _, true), $"{text.font.name} has not all of \"{shown}\"");
                var (box, letters) = (text.rectTransform.rect, text.textBounds);
                float over = shown.Trim() == "" ? 0 : Mathf.Max(0, box.xMin - letters.min.x, letters.max.x - box.xMax, box.yMin - letters.min.y, letters.max.y - box.yMax);
                return new Fit { IsCut = text.isTextTruncated, Over = over, Size = text.fontSize };
            });
        }

        // What is no matter of the theme: what is there, and everything that the code has coloured. The marks of the settings show the theme itself.
        static string[] States() => Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude)
            .Where(g => g.GetComponentInParent<ThemeButton>() == null)
            .Select(g => $"{g.GetEntityId()} {g.transform.parent?.name}/{g.name} {g.enabled} {(g.TryGetComponent(out Themed themed) ? RoleOf(themed) + (themed is ThemedText { OwnColor: true } ? g.color : "") : $"{g.color} {(g as Image)?.overrideSprite}")}")
            .OrderBy(s => s).ToArray();

        static string RoleOf(Themed themed) => themed is ThemedImage image ? $"{image.Role}" : $"{((ThemedText)themed).Role}";

        IEnumerator CloseWindows()
        {
            while (Object.FindAnyObjectByType<UI.Window>() is { } open)
            {
                open.Close();
                yield return new WaitForSecondsRealtime(Settle);
            }
        }

        IEnumerator TourSamples(string tab)
        {
            foreach (string window in Cheat(tab, CommonCheat.Window).Choices().Select(c => c.Text).ToArray())
            {
                RunCheat(tab, CommonCheat.Window, window);
                yield return Until(() => GameObject.Find($"{window}(Clone)"), window);
                yield return new WaitForSecondsRealtime(4 * Settle); // what counts or flies in them
                yield return See(window);
                yield return CloseWindows();
            }
        }

        // Toast, curtain and the phone's cheats.
        IEnumerator TourRoot()
        {
            Object.FindAnyObjectByType<Toasts>().Show("Quest done");
            yield return new WaitForSecondsRealtime(Settle);
            SeeNow("toast");
            var curtain = Get<CanvasGroup>(Root.Container.Resolve<Scenes>(), "_curtain");
            curtain.alpha = 1;
            SeeNow("curtain");
            curtain.alpha = 0;

            var panel = Object.FindAnyObjectByType<CheatPanel>();
            panel.Toggle();
            yield return new WaitForSecondsRealtime(Settle);
            Find("tab settings").onClick.Invoke();
            yield return See("cheats");
            Cheats.Log.Warning("A warning");
            Cheats.Log.Error("An error");
            Find("log").onClick.Invoke();
            yield return See("cheats-log");
            panel.Close();
        }

        IEnumerator TourMatch3()
        {
            yield return Jump(SceneOf("match3"));
            yield return See("levels");
            yield return TourSamples("match3");
            RunCheat("story", "tell", "match3.combo");
            yield return See("tutorial");
            RunCheat("story", "stoptelling");
            yield return OpenMix();
            yield return See("level-start");
            yield return Press("Play");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var session = Session(game);
            session.LimitStopped = true;
            yield return Press("Hammer");
            yield return See("match3");
            session.Extend(4 - session.TimeLeft, 2 - session.MovesLeft);
            yield return null;
            var hud = Object.FindAnyObjectByType<Hud>();
            foreach (var (field, value) in new (string, object)[] { ("_chain", 4), ("_comboAge", 1f), ("_comboQuiet", 0f) })
                typeof(Hud).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(hud, value);
            yield return null;
            SeeNow("match3-hurry");
            session.TryReshuffle();
            yield return Until(() => Get<GameObject>(hud, "_reshuffling").activeSelf, "the reshuffling");
            SeeNow("match3-reshuffling");
        }

        IEnumerator TourMerge()
        {
            yield return Jump(SceneOf("merge"));
            Object.FindAnyObjectByType<CheatSides>().IsOpen = false;
            var screen = Object.FindAnyObjectByType<MergeScreen>();
            var (game, view) = (Get<MergeGame>(screen, "_game"), Object.FindAnyObjectByType<MergeBoardView>());
            foreach (var want in game.Orders[0].Wants) game.Place(game.Cells.First(c => game[c] == null && game.WeedsAt(c) == 0), want.Kind, want.Level);
            var piece = game.Cells.First(c => game[c] is { } p && !game.IsGenerator(p));
            using (var hands = new Hands()) yield return hands.ClickAt(Camera.main.WorldToScreenPoint(view.WorldOf(piece)));
            yield return See("merge");
            yield return Press("Bag");
            yield return See("merge-bag");
            yield return Press("Bag");
            yield return TourSamples("merge");
            RunCheat("story", "tell", Root.Container.Resolve<Story>().Tales.First(t => t.Dialog != null).Id);
            yield return Until(() => Object.FindAnyObjectByType<DialogWindow>(), "the dialog");
            yield return See("DialogWindow");
            yield return CloseWindows();
            Get<MergeState>(screen, "_state").Parts = 3;
            yield return Press("Shop");
            yield return See("merge-shop");
        }

        IEnumerator TourHidden()
        {
            yield return Jump(SceneOf("hidden"));
            Object.FindAnyObjectByType<CheatSides>().IsOpen = false;
            _office = Object.FindAnyObjectByType<HiddenScreen>();
            (_lost, _visit) = (Get<HiddenGame>(_office, "_game"), Get<VisitView>(_office, "_view"));
            yield return Until(() => Get<SceneAsset>(_office, "_pictures") != null, "the pictures of the scene");
            yield return See("station");
            yield return TourSamples("hidden");
            yield return Press("Start");
            RunCheat("hidden", "kind", "Words");
            yield return new WaitForSecondsRealtime(2);
            _lost.FindNext();
            yield return new WaitForSecondsRealtime(0.5f);
            var cards = Object.FindObjectsByType<WishCard>(FindObjectsInactive.Exclude).Where(c => c.IsShown).ToArray();
            Get<GameObject>(cards[0], "_chosen").SetActive(true);
            Get<GameObject>(cards[1], "_found").SetActive(true);
            Get<Transform>(_visit, "_mended").gameObject.SetActive(true);
            SeeNow("visit");
            Get<Transform>(_visit, "_mended").gameObject.SetActive(false);
            RunCheat("hidden", "kind", "Descriptions");
            yield return new WaitForSecondsRealtime(2);
            var card = Object.FindObjectsByType<WishCard>(FindObjectsInactive.Exclude).First(c => c.IsShown);
            card.OnPointerDown(new(null));
            yield return See("visit-card");
            card.OnPointerUp(new(null));
            yield return Press("Pause");
            yield return See("visit-pause");
            yield return Press("Pause leave");
            yield return Press("Rush");
            yield return See("rush");
        }

        IEnumerator TourTiles()
        {
            yield return Jump(SceneOf("tiles"));
            Object.FindAnyObjectByType<CheatSides>().IsOpen = false;
            _tiles = Object.FindAnyObjectByType<Tiles.TilesScreen>();
            _level = Get<Tiles.LevelView>(_tiles, "_level");
            RunCheat("tiles", "forgetletter");
            yield return See("route");
            yield return TourSamples("tiles");
            Enter(EveryBlocker);
            yield return AtRest();
            foreach (var button in Object.FindObjectsByType<BoosterButton>(FindObjectsInactive.Exclude).Take(1)) button.Armed = true;
            RunCheat("tiles", "endless");
            RunCheat("tiles", "express");
            yield return See("tiles");
        }
    }
}

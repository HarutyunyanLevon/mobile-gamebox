using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UI;
using VContainer;
using AllocatesNothing = UnityEngine.TestTools.Constraints.Is;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // Themes: chosen in the settings, shown at once, kept.
    public partial class WholeAppTest
    {
        static Themes Looks => Root.Container.Resolve<Themes>();
        static ThemedImage Panel => Object.FindAnyObjectByType<SettingsWindow>().GetComponentsInChildren<ThemedImage>().First(i => i.Role == PictureRole.Panel);

        static void AssertShown(ThemeAsset theme)
        {
            Assert.AreSame(theme.Find(PictureRole.Panel).Sprite, Panel.GetComponent<Image>().sprite, theme.Id);
            var chosen = Object.FindObjectsByType<ThemeButton>(FindObjectsInactive.Exclude).Where(b => Get<GameObject[]>(b, "_chosen").All(m => m.activeSelf)).Select(b => b.name);
            CollectionAssert.AreEqual(new[] { $"Theme {theme.Title}" }, chosen);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AThemeSwitchesAtOnceAndIsKept()
        {
            yield return StartInHub();
            yield return Press("Settings");
            var clicks = new List<AudioClip>();
            Root.Container.Resolve<SoundPlayer>().Played += clicks.Add;
            AssertShown(Looks.Asset.Default);
            foreach (var theme in Looks.Asset.Themes.Skip(1).Append(Looks.Asset.Default))
            {
                var button = Find($"Theme {theme.Title}");
                Assert.AreSame(button, Hit(button), $"a finger does not reach {button.name}");
                var size = ((RectTransform)button.transform).rect.size;
                Assert.GreaterOrEqual(Mathf.Min(size.x, size.y), 132, button.name);
                var before = Looks.Current;
                clicks.Clear();
                button.onClick.Invoke();
                AssertShown(theme); // in the same frame
                CollectionAssert.AreEqual(new[] { before.Click }, clicks);
                Assert.True(Logged($"Theme {theme.Title}, from settings"));
                var copy = Object.Instantiate(Panel, Panel.transform.parent);
                Assert.AreSame(theme.Find(PictureRole.Panel).Sprite, copy.GetComponent<Image>().sprite, "a copy");
                Object.Destroy(copy.gameObject);
                yield return new WaitForSecondsRealtime(Settle);
                Screenshots.Take($"theme-settings-{theme.Id}");
                Screenshots.Take($"theme-settings-{theme.Id}-tall", 1080, 2400);
                yield return null;
            }

            Find("Theme Arcade").onClick.Invoke();
            Root.Container.Resolve<SaveFile>().Write();
            yield return Press("Close");
            RunCheat("windows", CommonCheat.Window, "SettingsWindow");
            yield return Until(() => Find("Theme Garden"), "the sample");
            AssertShown(Looks.Current);
            yield return Press("Theme Garden");
            AssertShown(Looks.Asset.Find("garden"));
            Assert.AreEqual("garden", Root.Container.Resolve<Settings>().Theme, "there is one look, also for a sample");
            Looks.Next("a cheat");
            AssertShown(Looks.Asset.Find("arcade")); // the tick follows
            yield return Press("Close");

            yield return RestoreAndKeepSave();
            yield return StartInHub();
            Assert.AreEqual("arcade", Looks.Current.Id, "after a restart");
            yield return Press("Settings");
            AssertShown(Looks.Current);
            var motion = Panel.transform.parent;
            Assert.AreEqual((Vector3.one, Quaternion.identity), (motion.localScale, motion.localRotation), "at rest");
        }

        // As when the app is closed and opened again.
        static IEnumerator RestoreAndKeepSave()
        {
            Object.DestroyImmediate(Root.gameObject);
            yield return null;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ThemesHaveCheatsAndTheirOwnMotion()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Test"); // room for the cheats, whose keys these are
            yield return StartInHub();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            sides.IsOpen = true;
            yield return Until(() => sides.Fits, "a wide window");
            sides.Press(Key.K);
            Assert.AreEqual(("post", "Theme Post office, from a cheat"), (Looks.Current.Id, Cheats.Log.Visible.Last().Text));
            foreach (bool calm in new[] { false, true })
            {
                Root.Container.Resolve<Settings>().ReduceMotion = calm;
                float tilt = 0, size = 1;
                foreach (string theme in new[] { "Post office", "Garden" })
                {
                    RunCheat("themes", "theme", theme);
                    Assert.True(Choice("themes", "theme", theme).IsOn());
                    Find("Settings").onClick.Invoke();
                    yield return Until(() => Object.FindAnyObjectByType<SettingsWindow>(), "the window");
                    for (float end = Time.realtimeSinceStartup + Settle; Time.realtimeSinceStartup < end;)
                    {
                        var panel = Panel.transform.parent;
                        tilt = Mathf.Max(tilt, Quaternion.Angle(panel.localRotation, Quaternion.identity));
                        size = Mathf.Min(size, panel.localScale.x);
                        yield return null;
                    }
                    Assert.AreEqual(1, Panel.transform.parent.localScale.x, 0.001f);
                    yield return Press("Close");
                }
                Assert.AreEqual((!calm, !calm), (tilt > 0.5f, size < 0.95f), $"less motion {calm}: {tilt} degrees, size {size}");
            }
        }

        // Counts only this work: a whole frame in the editor makes garbage of its own, some other amount each time.
        [UnityTest, Timeout(240000)]
        public IEnumerator AThemeMakesNoGarbageAfterTheSwitch()
        {
            foreach (var type in new[] { typeof(Themed), typeof(ThemedImage), typeof(ThemedText), typeof(ThemeButton) })
                foreach (string each in new[] { "Update", "LateUpdate", "FixedUpdate" })
                    Assert.IsNull(type.GetMethod(each, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), $"{type.Name}.{each}");
            yield return StartInHub();
            yield return Press("Settings");
            foreach (var theme in Looks.Asset.Themes.Skip(1).Append(Looks.Asset.Default))
            {
                Find($"Theme {theme.Title}").onClick.Invoke();
                yield return new WaitForSecondsRealtime(Settle);
                Assert.That(() => Canvas.ForceUpdateCanvases(), AllocatesNothing.Not.AllocatingGCMemory(), theme.Id);
            }
        }
    }
}

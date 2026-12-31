using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Economy;
using Gamebox.Hidden;
using Gamebox.Hidden.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // Not a check but a tool: the key moments of the lost property office as pictures, one every 2 or 3 frames, to judge how they feel.
    // Logs/shots/strips/<moment>/<milliseconds>.png; Tools/strip.py lays them side by side.
    // After a view was moved, its first picture shows another part: the shot has a play area of its own.
    public partial class WholeAppTest
    {
        const float Between = 0.03f; // seconds

        IEnumerator Strip(string moment, float seconds, Action begin, Action<float> during = null)
        {
            var frames = new List<(int Ms, Texture2D Picture)>();
            yield return null;
            begin();
            float start = Time.unscaledTime, last = -1;
            for (float t = 0; t < seconds; t = Time.unscaledTime - start)
            {
                during?.Invoke(t);
                if (t - last >= Between) { frames.Add((Mathf.RoundToInt(t * 1000), Screenshots.Draw(540, 960))); last = t; }
                yield return null;
            }
            foreach (var (ms, picture) in frames)
            {
                Screenshots.Save($"strips/{moment}/{ms:0000}", picture);
                Object.Destroy(picture);
            }
            yield return null;
        }

        [UnityTest, Explicit, Timeout(900000)]
        public IEnumerator StripsOfTheLostPropertyOffice()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Test");
            yield return OpenOffice();
            var rest = new WaitForSecondsRealtime(2.5f);
            var coins = Get<HiddenAsset>(_office, "_asset").Coins;
            LayerData Target(int slot) => _lost.TargetOf(_lost.WishAt(slot));
            void Tap(System.Numerics.Vector2 px) => _lost.Tap(px, _visit.View.PxPerDp);
            void TapWished(int slot) { if (_lost.WishAt(slot) != null) { if (!_lost.IsShown(Target(slot))) _lost.FindWish(slot); else Tap(PlaceOn(Target(slot))); } }
            IEnumerator Visit(string kind, uint seed, bool evening = false)
            {
                _lost.StartAs("office", Enum.Parse<WishKind>(kind), "A", evening, seed);
                typeof(HiddenScreen).GetMethod("EnterVisit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(_office, null);
                yield return rest;
            }

            Get<Inventory>(_office, "_inventory").Add(coins, 2000, "a test");
            yield return rest;
            foreach (string repair in new[] { "wardrobe", "lamps", "clock" })
            {
                yield return Strip($"repair-{repair}", 3.2f, () => Find("Repair").onClick.Invoke());
                yield return rest;
            }

            yield return Visit("Pictures", 7);
            for (int i = 0; i < 3 && !Within(Target(0).Middle); i++) _visit.View.LookAt(Target(0).Middle, 1);
            yield return null;
            yield return Strip("find", 1.8f, () => TapWished(0));
            yield return Strip("combo-up", 2.4f, () => { }, t => { for (int i = 0; i < 4; i++) if (_lost.Visit.Finds == 1 + i && t > 0.5f * i) { TapWished(i); break; } });
            yield return rest;
            _lost.OpenParts();
            var fall = Until(() => _lost.ComboBar < 0.06f, "the combo to fall");
            yield return fall;
            yield return Strip("combo-down", 1.2f, () => { });
            yield return Strip("miss", 0.8f, () => Tap(_visit.View.Middle + new System.Numerics.Vector2(0, -20)));

            LayerData Twin() => Wishes.Select(w => Layers.FirstOrDefault(l => l.HasThing && _lost.IsShown(l) && string.IsNullOrEmpty(l.inside) && Wishes.All(o => o.Thing != l.thing)
                && _lost.SceneOf("office").ThingOf(l.thing).IsAlike(_lost.SceneOf("office").ThingOf(w.Thing)))).FirstOrDefault(l => l != null);
            for (uint seed = 20; Twin() == null; seed++) yield return Visit("Pictures", seed);
            _visit.View.LookAt(Twin().Middle, 1);
            yield return rest;
            yield return Strip("close", 1.0f, () => Tap(PlaceOn(Twin())));
            yield return rest;

            _visit.View.LookAt(Target(0).Middle, 1);
            yield return Strip("sniff", 2.6f, () => Find("Dog").onClick.Invoke());
            yield return Strip("sniff-hop", 2.4f, () => Find("Dog").onClick.Invoke());
            yield return Strip("sniff-none", 0.8f, () => Find("Dog").onClick.Invoke());
            _visit.View.LookAt(new(Target(0).Middle.X < 2048 ? 4096 : 0, 1500), 2);
            yield return Strip("arrow", 1.2f, () => { });

            yield return Visit("Pictures", 40);
            foreach (string part in new[] { "drawer", "trunk", "curtain" })
            {
                var p = _lost.SceneOf("office").PartOf(part);
                _visit.View.LookAt(p.Middle, 1);
                yield return rest;
                yield return Strip($"open-{part}", 0.8f, () => Tap(p.Middle));
            }
            var cat = _lost.SceneOf("office").PartOf("cat");
            _visit.View.LookAt(cat.Middle, 1);
            yield return rest;
            yield return Strip("cat", 1.6f, () => Tap(cat.Middle));

            yield return Strip("zoom", 0.7f, () => Find("Zoom").onClick.Invoke());
            yield return Strip("zoom-out", 0.7f, () => Find("Zoom").onClick.Invoke());

            var card = Object.FindObjectsByType<WishCard>().First(c => c.IsShown);
            yield return Strip("hold", 0.9f, () => card.OnPointerDown(new(null)));
            yield return Strip("hold-end", 0.4f, () => card.OnPointerUp(new(null)));

            int Left() => _lost.Visit.Wishes.Count(w => !w.Found);
            bool Last() => _lost.Visit.Wishes.First(w => !w.Found).Owner is var owner && _lost.Visit.Wishes.Count(w => !w.Found && w.Owner == owner) == 1; // of the one who is served
            for (int i = 0; i < 12 && !Last(); i++) { _lost.FindNext(); yield return new WaitForSecondsRealtime(0.9f); }
            yield return rest;
            yield return Strip("passenger", 2.2f, () => _lost.FindNext());
            while (Left() > 1) { _lost.FindNext(); yield return new WaitForSecondsRealtime(0.9f); }
            yield return rest;
            yield return Strip("last", 6, () => _lost.FindNext());
            yield return Strip("next", 3.5f, () => Find("Main").onClick.Invoke()); // to a reward or the next visit
            yield return SkipToStation();

            yield return Strip("enter", 1.6f, () => Find("Start").onClick.Invoke());
            yield return rest;
            yield return Visit("Pictures", 7, evening: true);
            var way = new System.Numerics.Vector2(-9, 0);
            yield return Strip("evening-drag", 1.4f, () => { }, t => { if (t < 0.5f) _visit.View.Drag(way); else if (t < 0.55f) _visit.View.Glide(way * 60); });
            _visit.View.LookAt(new(300, 1500), 1);
            yield return Strip("edge", 0.8f, () => { }, t => { if (t < 0.4f) _visit.View.Drag(-way); });
            _lost.FinishNow();
            yield return SkipToStation();

            while (!_lost.CanRush("office")) _lost.AddRank("office");
            yield return Strip("rush-start", 2, () => Find("Rush").onClick.Invoke());
            _lost.Touch();
            yield return Strip("rush-first", 1.2f, () => { });
            _lost.Visit.Seconds = _lost.Config.RushSeconds - 10.4f;
            yield return Strip("rush-end", 14, () => { }, t => { if (_lost.IsPlaying && _lost.Visit.Finds < 4 && t > 1.5f * _lost.Visit.Finds) _lost.FindNext(); });

            IEnumerator SkipToStation()
            {
                while (!Get<StationView>(_office, "_station").IsOpen)
                {
                    string button = new[] { "To station", "Main", "Collect" }.FirstOrDefault(b => Find(b) != null);
                    if (button != null) yield return Press(button);
                    else if (_lost.IsPlaying) _lost.FinishNow();
                    yield return null;
                }
                yield return rest;
            }
        }
    }
}

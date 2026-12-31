using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.Tiles;
using Gamebox.Tiles.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // Not a check but a tool: the moments of Special Delivery as pictures at a fixed time step, however slow the machine is, and which sound starts on which frame.
    // Logs/shots/strips/tiles-<moment>/<milliseconds>.png and tiles-<moment>.txt; Tools/strip.py lays them side by side. STRIPS = a regex of moments, default all.
    public partial class WholeAppTest
    {
        const float FilmStep = 1 / 60f; // seconds

        static bool Wants(string moment) => Regex.IsMatch(moment, $"^({Environment.GetEnvironmentVariable("STRIPS") ?? ".*"})$");

        // The first picture is of the frame in which begin ran.
        IEnumerator Film(string moment, float seconds, Action begin, Action<float> during = null, int every = 2, int height = 960)
        {
            string all = Path.GetFullPath("Logs/shots/strips"), folder = $"tiles-{moment}";
            bool wanted = Wants(moment);
            if (wanted && Directory.Exists($"{all}/{folder}")) Directory.Delete($"{all}/{folder}", true);
            var ready = Get<Dictionary<AudioClip, float>>(Object.FindAnyObjectByType<SoundPlayer>(), "_readyAt");
            var known = new Dictionary<AudioClip, float>(ready);
            var sounds = new List<string>();
            Time.captureDeltaTime = FilmStep;
            yield return null;
            yield return null;
            begin();
            for (int frame = 0; frame * FilmStep <= seconds; frame++)
            {
                during?.Invoke(frame * FilmStep);
                yield return null; // this goes on after the next Update, so the picture has it
                if (!wanted) continue;
                int ms = Mathf.RoundToInt(frame * FilmStep * 1000);
                foreach (var (clip, at) in ready.Where(p => !known.TryGetValue(p.Key, out float old) || old != p.Value).ToArray())
                {
                    sounds.Add($"{ms} {clip.name}");
                    known[clip] = at;
                }
                if (frame % every > 0) continue;
                var picture = Screenshots.Draw(540, height);
                Screenshots.Save($"strips/{folder}/{ms:0000}", picture);
                Object.Destroy(picture);
            }
            if (wanted) File.WriteAllLines($"{all}/{folder}.txt", sounds);
            Time.captureDeltaTime = 0;
            yield return null;
        }

        int HeldOf(int tile) => tile < 0 ? 0 : Tiles.Tray.Count(t => Tiles.KindOf(t) == Tiles.KindOf(tile));
        bool NextClears => HeldOf(Tiles.Hint()) == TilesGame.Triple - 1;
        void TapNext() => Tiles.Tap(Tiles.Hint());
        int[] InPile => Enumerable.Range(0, Tiles.Pile.Count).Where(t => Tiles.PlaceOf(t) == Place.Pile).ToArray();
        int Covered => InPile.First(t => Tiles.BlockerOn(t) == Blocker.None && !Tiles.IsFree(t) && Tiles.IsSeen(t));

        // Free, without a blocker, and the shelf holds so many or fewer of its kind.
        int FreeOf(int held) => InPile.Where(t => Tiles.IsFree(t) && Tiles.BlockerOn(t) == Blocker.None && HeldOf(t) <= held).OrderByDescending(HeldOf).First();

        IEnumerator AtLevel(int level)
        {
            EnterLevel(level);
            yield return AtRest();
        }

        void EnterLevel(int level)
        {
            Get<TilesMarks>(_tiles, "_marks").Game = null; // or the cheats draw the old pile over the new one until the next frame
            typeof(TilesScreen).GetMethod("Enter", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_tiles, new object[] { Career.Jump(level) });
        }

        IEnumerator PlayTo(Func<bool> moment)
        {
            while (!moment())
            {
                Assert.AreEqual(Result.Playing, Tiles.Result, "the moment never came");
                TapNext();
                yield return null;
                yield return AtRest();
            }
        }

        [UnityTest, Explicit, Timeout(1800000)]
        public IEnumerator StripsOfSpecialDelivery()
        {
            yield return OpenTiles();
            yield return AtRest();
            yield return Film("lesson", 1.5f, () => { }, every: 6);
            var story = Get<Story>(_tiles, "_story");
            foreach (string id in new[] { "first", "covered", "seal", "string", "envelope", "ink", "gold", "express", "shelf" }) story.MarkSeen($"tiles.{id}");
            Owned.Add(Get<TilesAsset>(_tiles, "_asset").Coins, 1000, "a test");

            yield return Film("locked", 1, () => GameObject.Find("TakeOut").GetComponentInParent<BoosterButton>().OnPointerClick(null), every: 6);
            yield return Film("fall", 1.4f, () => EnterLevel(12));
            yield return AtRest();
            yield return Film("flight", 0.7f, TapNext, every: 1);
            yield return Film("pair", 0.7f, () => Tiles.Tap(FreeOf(1)));
            yield return Film("refused", 0.6f, () => Tiles.Tap(Covered));
            yield return Film("undo", 0.7f, () => Tiles.Undo());
            yield return Film("shuffle", 1, () => Tiles.Shuffle());

            yield return AtLevel(12);
            yield return PlayTo(() => NextClears);
            yield return Film("clear", 1.1f, TapNext);
            int taps = 0;
            yield return Film("fast", 3, () => { }, t => { if (Tiles.Result == Result.Playing && t * 6 > taps && Tiles.Hint() >= 0) { taps++; TapNext(); } }, every: 3);
            for (int express = 2; express <= 5; express++)
            {
                int before = express - 1;
                yield return AtLevel(12);
                yield return PlayTo(() => NextClears);
                yield return Film($"express{express}", 1.4f, () => { for (int i = Tiles.Express; i < before; i++) Tiles.RaiseExpress(); TapNext(); });
                yield return AtRest();
            }
            yield return Film("magnet", 1.3f, () => Tiles.Magnet());
            yield return AtRest();
            Tiles.Fill(4);
            yield return null;
            yield return AtRest();
            yield return Film("takeout", 0.9f, () => Tiles.TakeOut());

            yield return AtLevel(9);
            yield return PlayTo(() => NextClears && Tiles.KindOf(Tiles.Hint()) == TileLevel.GoldKind);
            yield return Film("gold", 2.2f, TapNext);

            yield return AtLevel(6);
            yield return PlayTo(() => InPile.Any(t => Tiles.BlockerOn(t) == Blocker.Seal && Tiles.Pile.CoveredBy(t) is var over && !InPile.Any(over.Has)));
            yield return Film("refused-seal", 0.6f, () => Tiles.Tap(InPile.First(t => Tiles.BlockerOn(t) == Blocker.Seal && Tiles.Pile.CoveredBy(t) is var over && !InPile.Any(over.Has))));
            yield return PlayTo(() => NextClears && Tiles.Hint() is var next && InPile.Any(s => Tiles.BlockerOn(s) == Blocker.Seal && Tiles.Tray.Append(next).Any(t => Tiles.KindOf(t) == Tiles.KindOf(next) && Tiles.Pile.Beside(s).Has(t))));
            yield return Film("seal", 1.4f, TapNext);

            yield return AtLevel(11);
            yield return PlayTo(() => Tiles.BlockerOn(Tiles.Hint()) == Blocker.String);
            yield return Film("string", 1, TapNext);

            yield return AtLevel(16);
            yield return PlayTo(() => Tiles.Hint() is var next && InPile.Any(e => Tiles.IsClosed(e) && Tiles.Pile.CoveredBy(e) is var over && InPile.Where(over.Has).All(t => t == next)));
            yield return Film("envelope", 0.9f, TapNext);

            yield return AtLevel(21);
            yield return PlayTo(() => InPile.Any(t => Tiles.BlockerOn(t) == Blocker.Ink && Tiles.IsSeen(t)));
            yield return Film("ink", 0.7f, TapNext);

            yield return AtLevel(12);
            Tiles.Fill(4);
            yield return null;
            yield return AtRest();
            yield return Film("shelf5", 1.2f, () => Tiles.Tap(FreeOf(1)));
            yield return Film("shelf6", 2.4f, () => Tiles.Tap(FreeOf(1)), every: 4);
            yield return Film("loss", 2.4f, () => Tiles.Tap(FreeOf(1)), every: 3);
            yield return Until(() => Find("Go on"), "the loss");
            yield return new WaitForSecondsRealtime(Settle);
            yield return Film("goon", 1.6f, () => Find("Go on").onClick.Invoke(), every: 3);

            story.Forget();
            foreach (string id in new[] { "covered", "gold" }) story.MarkSeen($"tiles.{id}");
            yield return AtLevel(4);
            Tiles.Fill(5);
            yield return Film("lesson-shelf", 1.5f, () => { }, every: 6);
            Tiles.TakeOut();
            yield return Film("lesson-hidden", 1, () => { }, every: 6);
            yield return AtLevel(12);
            yield return PlayTo(() => NextClears);
            yield return Film("lesson-express", 2.4f, () => { Tiles.RaiseExpress(); TapNext(); }, every: 6);
            story.MarkSeen("tiles.express");

            yield return AtLevel(2);
            yield return PlayTo(() => Tiles.Left == TilesGame.Triple);
            int last = 0;
            yield return Film("last", 4.4f, () => { }, t => { if (last < TilesGame.Triple && t >= 0.4f * last) { last++; TapNext(); } }, every: 3);
            yield return Until(() => Object.FindAnyObjectByType<TilesResultWindow>(), "the result");
            yield return Film("result", 3.4f, () => { }, every: 4);
            yield return Press("Route");
            yield return Press("Collect"); // the undos
            yield return AtLevel(1); // the second one is won: from here he walks to the third
            Tiles.Win();
            yield return Until(() => Find("Route"), "the way to the route");
            yield return Film("walk", 3, () => Find("Route").onClick.Invoke(), every: 5);
            Career.FillPage(0);
            yield return Film("page", 2.4f, () => Find("Album").onClick.Invoke(), every: 4);
            yield return Press("Close");
            Career.OpenAll();
            yield return AtLevel(12);
            yield return Film("nothing", 1, () => Find("Undo").onClick.Invoke(), every: 6);

            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 2400, "Test");
            yield return Until(() => Screen.height == 2400, "a tall window");
            yield return AtLevel(25);
            yield return PlayTo(() => NextClears);
            yield return Film("tall", 1.1f, TapNext, height: 1200);
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 1920, "Test");
            yield return null;
        }
    }
}

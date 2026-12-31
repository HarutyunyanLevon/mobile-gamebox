using System.Linq;
using Gamebox.Meta;
using Gamebox.Tiles.Rules;
using UnityEngine;

namespace Gamebox.Tiles
{
    // One line and a hand for everything that is new, each once. Nothing is blocked and nothing waits for them.
    public class LevelLessons
    {
        enum Lesson { None, First, Covered, Seal, String, Envelope, Ink, Gold, Express, Shelf }

        const int CoveredLevel = 2; // here a player who only looks is told too

        // In saves: never change them.
        static readonly string[] _ids = { "", "tiles.first", "tiles.covered", "tiles.seal", "tiles.string", "tiles.envelope", "tiles.ink", "tiles.gold", "tiles.express", "tiles.shelf" };

        readonly HintsAsset _look;
        readonly PileView _pile;
        readonly LevelHud _hud;
        readonly Story _story;
        TilesGame _game;
        int _level; // 0 = a letter
        Lesson _now;
        int _from, _to, _kind, _covered; // stamps the hand goes between; the kind of the first bundle; a covered one that was tapped, or -1
        float _age;
        bool _moved, _looked, _shown, _express;

        public LevelLessons(HintsAsset look, PileView pile, LevelHud hud, Story story) =>
            (_look, _pile, _hud, _story) = (look, pile, hud, story);

        // All of them, for the cheats.
        public static Story.Tale[] Tales(HintsAsset look) => Enumerable.Range((int)Lesson.First, _ids.Length - 1).Select(i => new Story.Tale(_ids[i], TextOf(look, (Lesson)i))).ToArray();

        public bool IsOn => _shown;
        bool IsNew(Lesson lesson) => _story.IsNew(_ids[(int)lesson]);

        public void Start(TilesGame game, int level)
        {
            Stop();
            (_game, _level, _now, _covered, _looked, _express) = (game, level, Lesson.None, -1, false, false);
        }

        // Also when a window opens: the line comes back after it.
        public void Stop()
        {
            if (_shown) _story.StopTeaching();
            _shown = false;
        }

        public void Read(TilesEvent e)
        {
            switch (e.Kind)
            {
                case TilesEventKind.Took: _moved = true; break;
                case TilesEventKind.Refused when e.Value == (int)Blocker.None && _now == Lesson.None: _covered = e.Tile; break;
                case TilesEventKind.Cleared:
                    if (_now == Lesson.First) End();
                    else if (_level == 1) _story.MarkSeen(_ids[(int)Lesson.First]); // under the warning
                    if (e.Value > 1) _express = IsNew(Lesson.Express);
                    break;
            }
            _looked = false;
        }

        public void Step(float dt, bool canPlay, bool atRest, float idleFor)
        {
            _age += dt;
            if (!canPlay || _game.Result != Result.Playing || _game.Out.Count > 0 || _hud.Speaks) { Stop(); return; } // the line lies where stamps are set aside and where the level speaks
            if ((_now is Lesson.None or Lesson.First) && _game.Tray.Count >= _look.ShelfFrom && IsNew(Lesson.Shelf))
            {
                Stop();
                Begin(Lesson.Shelf, -1, -1);
            }
            if (_now == Lesson.First)
            {
                if (!_looked) Aim();
                _looked = true;
            }
            else if (_now != Lesson.None && _moved && _age >= _look.LeastTime) End();
            if (_now == Lesson.None && _express && atRest)
            {
                _express = false;
                if (_game.Express > 1) Begin(Lesson.Express, -1, -1);
            }
            if (_now == Lesson.None && (atRest || _covered >= 0) && (!_looked || WaitsTooLong(idleFor)))
            {
                Look(idleFor);
                _looked = true;
            }
            if (_now != Lesson.None && !_shown) Show();
        }

        bool WaitsTooLong(float idleFor) => _level == CoveredLevel && idleFor >= _look.HintAfter && IsNew(Lesson.Covered);

        void Begin(Lesson lesson, int from, int to) => (_now, _from, _to, _age, _moved, _covered) = (lesson, from, to, 0, false, -1);

        void End()
        {
            Stop();
            _story.MarkSeen(_ids[(int)_now]);
            (_now, _looked) = (Lesson.None, false);
        }

        void Look(float idleFor)
        {
            if (_level == 1 && IsNew(Lesson.First) && (_kind = LevelHints.KindThatFits(_game)) >= 0)
            {
                Begin(Lesson.First, -1, -1);
                Aim();
                return;
            }
            bool covered = IsNew(Lesson.Covered), waits = WaitsTooLong(idleFor);
            if (covered && _covered >= 0) { Begin(Lesson.Covered, _covered, OnTopOf(_covered)); return; }
            _covered = -1;
            for (int i = 0; i < _game.Pile.Count; i++)
            {
                if (_game.PlaceOf(i) != Place.Pile || !_game.Pile.IsSeen(i, Gone)) continue;
                bool open = _game.Pile.IsUncovered(i, Gone);
                switch (_game.BlockerOn(i))
                {
                    case Blocker.Seal when open && IsNew(Lesson.Seal): Begin(Lesson.Seal, i, BesideSeal(i)); return;
                    case Blocker.String when _game.IsFree(i) && IsNew(Lesson.String): Begin(Lesson.String, i, _game.Pile.Partner(i)); return;
                    case Blocker.Envelope when _game.IsClosed(i) && IsNew(Lesson.Envelope): Begin(Lesson.Envelope, i, OnTopOf(i)); return;
                    case Blocker.Ink when open && _game.IsWet(i) && IsNew(Lesson.Ink): Begin(Lesson.Ink, i, i); return;
                }
                if (_game.KindOf(i) == TileLevel.GoldKind && _game.IsSeen(i) && IsNew(Lesson.Gold))
                {
                    int gold = FreeOf(TileLevel.GoldKind, i);
                    Begin(Lesson.Gold, gold, gold);
                    return;
                }
                if (waits && !open) { Begin(Lesson.Covered, i, OnTopOf(i)); return; }
            }
        }

        // What is not in the pile any more.
        Bits Gone
        {
            get
            {
                Bits gone = default;
                for (int i = 0; i < _game.Pile.Count; i++) if (_game.PlaceOf(i) != Place.Pile) gone = gone.With(i);
                return gone;
            }
        }

        int OnTopOf(int tile) => FirstFree(_game.Pile.CoveredBy(tile), tile);
        int BesideSeal(int tile) => FirstFree(_game.Pile.Beside(tile), tile);

        int FirstFree(Bits tiles, int otherwise)
        {
            for (int i = 0; i < _game.Pile.Count; i++) if (tiles.Has(i) && _game.PlaceOf(i) == Place.Pile && _game.IsFree(i)) return i;
            return otherwise;
        }

        int FreeOf(int kind, int otherwise)
        {
            for (int i = 0; i < _game.Pile.Count; i++) if (_game.KindOf(i) == kind && _game.IsFree(i)) return i;
            return otherwise;
        }

        // At the next stamp of the first bundle.
        void Aim()
        {
            int next = FreeOf(_kind, -1);
            if (next == _to && next >= 0) return;
            (_from, _to) = (next, next);
            Stop();
        }

        // The tip of the hand comes to the lower edge of what it shows, so that it hides nothing of it.
        void Show()
        {
            if (_now is not (Lesson.Express or Lesson.Shelf) && _to < 0) return;
            _shown = true;
            Vector2 to, from, below = Point(_look.HandFrom) - Point(Vector2.zero);
            if (_now == Lesson.Express) to = from = _hud.UnderExpress;
            else if (_now == Lesson.Shelf) to = from = Camera.main.WorldToScreenPoint(_pile.UnderSlot(_game.Slots - 1));
            else (from, to) = (Camera.main.WorldToScreenPoint(_pile.Under(_from)), Camera.main.WorldToScreenPoint(_pile.Under(_to)));
            if (_from == _to) from += below;
            _story.Teach(_ids[(int)_now], TextOf(_look, _now), from, to, Point(_look.TextAt));
        }

        // On the screen. at = units from its middle, y down
        Vector2 Point(Vector2 at) => Camera.main.WorldToScreenPoint(_pile.transform.TransformPoint(new Vector3(at.x, -at.y)));

        static string TextOf(HintsAsset look, Lesson lesson) => lesson switch
        {
            Lesson.First => look.First,
            Lesson.Covered => look.Covered,
            Lesson.Seal => look.Seal,
            Lesson.String => look.String,
            Lesson.Envelope => look.Envelope,
            Lesson.Ink => look.Ink,
            Lesson.Gold => look.Gold,
            Lesson.Shelf => look.Shelf,
            _ => look.Express,
        };
    }
}

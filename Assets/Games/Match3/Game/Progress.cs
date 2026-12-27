using System;
using System.Collections.Generic;
using Gamebox.Core;
using Gamebox.Match3.Rules;

namespace Gamebox.Match3
{
    // What the player did in each level, and the last limit they picked.
    public class Progress
    {
        [Serializable] class Entry { public string Level; public int Best; public bool Won; }
        [Serializable] class Data { public bool ByMoves, Playing; public int Seconds, Moves; public List<Entry> Levels = new(); }

        readonly SaveFile _save;
        readonly Data _data;

        public Progress(SaveFile save, Match3Asset game)
        {
            (_save, _data) = (save, save.Part<Data>("match3"));
            if (_data.Seconds == 0) _data.Seconds = (int)game.Config.Config.Duration;
            if (_data.Moves == 0) _data.Moves = game.Config.Config.Moves;
        }

        public Limit Limit { get => _data.ByMoves ? Limit.Moves : Limit.Time; set { _data.ByMoves = value == Limit.Moves; _save.Changed(); } }
        public int Seconds { get => _data.Seconds; set { _data.Seconds = value; _save.Changed(); } }
        public int Moves { get => _data.Moves; set { _data.Moves = value; _save.Changed(); } }

        // A level that costs a life if it is not won, also if the app is closed in it.
        public bool Playing { get => _data.Playing; set { _data.Playing = value; _save.ChangedUrgently(); } }

        public int Best(LevelAsset level) => Find(level)?.Best ?? 0;
        public bool IsWon(LevelAsset level) => Find(level)?.Won ?? false;

        // True if the score is a new best.
        public bool Record(LevelAsset level, int score, bool won)
        {
            var entry = Find(level);
            if (entry == null) _data.Levels.Add(entry = new Entry { Level = level.name });
            bool best = score > entry.Best;
            (entry.Best, entry.Won) = (Math.Max(score, entry.Best), entry.Won || won);
            _save.Changed();
            return best;
        }

        Entry Find(LevelAsset level) => _data.Levels.Find(e => e.Level == level.name);
    }
}

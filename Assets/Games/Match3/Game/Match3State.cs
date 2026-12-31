using System;
using Gamebox.Core;
using Gamebox.Match3.Rules;

namespace Gamebox.Match3
{
    // What match-3 keeps for itself: the last limit the player picked, and whether a level runs. The records are in Meta.Progress.
    public class Match3State
    {
        [Serializable] class Data { public bool ByMoves, Playing; public int Seconds, Moves; }

        readonly SaveFile _save;
        readonly Data _data;

        public Match3State(SaveFile save, Match3Asset game)
        {
            (_save, _data) = (save, save.Part<Data>("match3"));
            if (_data.Seconds == 0) _data.Seconds = (int)game.Game.Rules.Duration;
            if (_data.Moves == 0) _data.Moves = game.Game.Rules.Moves;
        }

        public Limit Limit { get => _data.ByMoves ? Limit.Moves : Limit.Time; set { _data.ByMoves = value == Limit.Moves; _save.Changed(); } }
        public int Seconds { get => _data.Seconds; set { _data.Seconds = value; _save.Changed(); } }
        public int Moves { get => _data.Moves; set { _data.Moves = value; _save.Changed(); } }

        // A level that costs a life if it is not won, also if the app is closed in it.
        public bool Playing { get => _data.Playing; set { _data.Playing = value; _save.ChangedUrgently(); } }
    }
}

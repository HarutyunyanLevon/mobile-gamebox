using System;
using Gamebox.Tiles.Rules;

namespace Gamebox.Tiles
{
    // After a while without a tap a stamp that fits hops: one whose kind is on the shelf, else three free ones of a kind.
    public class LevelHints
    {
        static readonly int[] _held = new int[TileLevel.MostKinds], _free = new int[TileLevel.MostKinds];

        readonly HintsAsset _look;
        readonly PileView _pile;
        float _next;

        public LevelHints(HintsAsset look, PileView pile) => (_look, _pile) = (look, pile);

        public void Step(TilesGame game, float idleFor)
        {
            if (idleFor < _look.HintAfter || _look.HintAfter <= 0) { _next = _look.HintAfter; return; }
            if (idleFor < _next || game.Tray.Count >= _look.QuietFrom) return;
            _next = idleFor + _look.HintEvery;
            int kind = KindThatFits(game), left = kind >= 0 && _held[kind] > 0 ? 1 : TilesGame.Triple;
            for (int i = 0; kind >= 0 && i < game.Pile.Count && left > 0; i++)
            {
                if (game.KindOf(i) != kind || !game.IsFree(i)) continue;
                _pile.Hop(i);
                left--;
            }
        }

        // The kind that the shelf holds most of and that has a free one, else one with three free ones, else -1.
        public static int KindThatFits(TilesGame game)
        {
            Array.Clear(_held, 0, _held.Length);
            Array.Clear(_free, 0, _free.Length);
            for (int i = 0; i < game.Tray.Count; i++) _held[game.KindOf(game.Tray[i])]++;
            for (int i = 0; i < game.Pile.Count; i++) if (game.IsFree(i)) _free[game.KindOf(i)]++;
            int best = -1;
            for (int kind = 0; kind < _held.Length; kind++)
                if (_free[kind] > 0 && (_held[kind] > 0 || _free[kind] >= TilesGame.Triple) && (best < 0 || _held[kind] > _held[best])) best = kind;
            return best;
        }
    }
}

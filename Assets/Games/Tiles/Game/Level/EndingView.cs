using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The show after the last stamp: the bag, the postmark and the stars, or the shelf that tips.
    public class EndingView
    {
        readonly LevelFx _fx;
        readonly PileView _pile;
        bool _shows, _won, _tipped, _marked;
        int _stars, _starsShown;
        float _age;

        public EndingView(LevelFx fx, PileView pile) => (_fx, _pile) = (fx, pile);

        EndingAsset Look => _fx.Look.Ending;
        float Length => _won ? Look.StarsAt + (_stars - 1) * Look.StarGap + Look.StarTime + Look.WonRest : Look.Silence + Look.LostTime;
        public bool IsOver => _shows && _age >= Length;
        public bool CanSkip => _shows && _won && _age >= Look.SkipAfter;

        public void Clear() => (_shows, _tipped, _marked, _starsShown, _age) = (false, false, false, 0, 0);

        public void Start(bool won, int stars)
        {
            Clear();
            (_shows, _won, _stars) = (true, won, stars);
            if (won) _pile.Clears.CloseBag();
        }

        public void Skip() => _age = Length;

        public void Step(float dt)
        {
            if (!_shows || IsOver) return;
            _age += dt;
            if (_won) StepWon();
            else if (!_tipped && _age >= Look.Silence)
            {
                _tipped = true;
                _pile.Shelf.Tip();
                _fx.Play(_fx.Look.Sounds.Lost);
            }
            if (!_won && !_marked && _age >= Look.Silence + Look.TipTime)
            {
                _marked = true;
                _fx.Hit(_fx.Look.Screen.Lost, _fx.Look.ShelfAt);
            }
        }

        void StepWon()
        {
            if (!_marked && _age >= Look.PostmarkAt + Look.PostmarkTime / 2)
            {
                _marked = true;
                _fx.Play(_fx.Look.Sounds.Won);
                _fx.Hit(_fx.Look.Screen.Won, Look.PostmarkPlace);
                _fx.Flash(_fx.Look.Glow, Look.PostmarkPlace, Look.GlowColor, Look.Glow);
                _fx.Shatter(_fx.Look.Paper, Look.PostmarkPlace, Look.Confetti, _fx.Look.Express.ConfettiColors, _fx.Screen.Light);
            }
            while (_starsShown < _stars && _age >= Look.StarsAt + _starsShown * Look.StarGap)
            {
                _fx.Play(_fx.Look.Sounds.Stars, _starsShown);
                _fx.Flash(_fx.Look.Glow, StarAt(_starsShown++), Look.GlowColor, Look.StarFlash);
            }
        }

        Vector2 StarAt(int star) => Look.StarPlace + new Vector2((star - (_stars - 1) / 2f) * Look.StarStep, 0);

        public void Draw()
        {
            if (!_shows || !_won) return;
            float mark = (_age - Look.PostmarkAt) / Look.PostmarkTime;
            if (mark > 0) _fx.Draw(_fx.Look.Postmark, Look.PostmarkPlace, Vector2.one * (Look.PostmarkScale * Look.PostmarkSize.Evaluate(mark)), Look.PostmarkColor.Faded(Mathf.Clamp01(2 * mark)));
            for (int i = 0; i < _starsShown; i++)
                _fx.Draw(_fx.Look.Star, StarAt(i), Vector2.one * (Look.StarScale * Look.StarSize.Evaluate((_age - Look.StarsAt - i * Look.StarGap) / Look.StarTime)), Color.white);
        }
    }
}

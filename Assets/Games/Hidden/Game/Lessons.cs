using Gamebox.Hidden.Rules;
using Gamebox.Meta;
using UnityEngine;

namespace Gamebox.Hidden
{
    // The first visit: a line for each lesson, and a hand that shows it until it is done. Nothing is blocked and nothing hurries.
    public class Lessons
    {
        const float HandBelow = 0.03f, HandWay = 0.2f; // of the screen's height, of its width
        const float Moved = 60; // dp that count as a drag
        const float Closer = 1.2f; // zoom that counts as one

        readonly HiddenGame _game;
        readonly HiddenWordsAsset _words;
        readonly VisitView _view;
        readonly Story _story;
        Lesson _lesson;
        System.Numerics.Vector2 _startMiddle;
        (Vector2 From, Vector2 To)? _shown;
        bool _done;

        public Lessons(HiddenGame game, HiddenWordsAsset words, VisitView view, Story story) => (_game, _words, _view, _story) = (game, words, view, story);

        public static string IdOf(Lesson lesson) => $"hidden.{lesson}"; // in the story

        public void Read(HiddenEvent e)
        {
            switch (e)
            {
                case LessonStarted l:
                    (_lesson, _done, _startMiddle) = (l.Lesson, false, _view.View.Middle);
                    _view.Say(_game.Visit.Passengers[Wanted()?.Owner ?? 0], _words.Of(l.Lesson), 0);
                    break;
                case Hinted when _lesson == Lesson.Dog: _done = true; break;
                case VisitFinished: _view.StopKeeping(); break;
            }
        }

        public void Tick(bool canPlay)
        {
            var next = canPlay && !_done && _game is { IsPlaying: true, Visit: { Tutorial: true } } && !_view.Pointer.IsDragging ? Place() : null;
            if (next is null && _shown is null) return;
            if (next is { } n && _shown is { } s && (n.From - s.From).sqrMagnitude < 4 && (n.To - s.To).sqrMagnitude < 4) return;
            _shown = next;
            if (next is { } hand) _story.Teach(IdOf(_lesson), null, hand.From, hand.To);
            else _story.StopTeaching();
        }

        public void Stop()
        {
            if (_shown != null) _story.StopTeaching();
            _shown = null;
        }

        (Vector2 From, Vector2 To)? Place()
        {
            var view = _view.View;
            if (Wanted() is not { } wish || _game.TargetOf(wish) is not { } layer) return null;
            switch (_lesson)
            {
                case Lesson.First: return view.Sees(layer.Middle) ? Tap(_view.ScreenOf(layer.Middle)) : Drag(layer.Middle);
                case Lesson.Drag:
                    if (view.Sees(layer.Middle) || System.Numerics.Vector2.Distance(view.Middle, _startMiddle) > Moved * view.PxPerDp) { _done = true; return null; }
                    return Drag(layer.Middle);
                case Lesson.Zoom:
                    if (view.Zoom > Closer) { _done = true; return null; }
                    return Tap(_view.ZoomButton);
                case Lesson.Part:
                    if (_game.SceneOf(_game.Visit.Scene).PartOf(layer.inside) is not { } part || _game.Visit.Open.Contains(part.name)) return null;
                    return view.Sees(part.Middle) ? Tap(_view.ScreenOf(part.Middle)) : Drag(part.Middle);
                case Lesson.Dog: return Tap(_view.Dog);
                default: return null;
            }
        }

        Wish Wanted()
        {
            foreach (var w in _game.Visit.Wishes)
                if (w.Slot >= 0 && !w.Found && w.Lesson == _lesson) return w;
            return null;
        }

        // The hand comes from below.
        static (Vector2, Vector2) Tap(Vector2 at) => (at - new Vector2(0, HandBelow * Screen.height), at);

        // The picture follows the finger, so it moves away from what is wanted.
        (Vector2, Vector2) Drag(System.Numerics.Vector2 wanted)
        {
            Vector2 middle = _view.Pointer.transform.TransformPoint(_view.Pointer.rectTransform.rect.center);
            var way = (_view.ScreenOf(wanted) - middle).normalized * (HandWay * Screen.width);
            return (middle + way, middle - way);
        }
    }
}

using System.Collections.Generic;
using Gamebox.Tiles.Rules;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The pigeons of a gold clear: each lifts a covered stamp out and puts it beside the pile.
    public class CourierView
    {
        enum Way { Waits, Comes, Carries, Leaves }

        struct Courier { public int Tile, Key, Turn; public Way Way; public float Age; public Vector2 From, At; }

        readonly LevelFx _fx;
        readonly PileView _pile;
        readonly List<Courier> _all = new();

        public CourierView(LevelFx fx, PileView pile) => (_fx, _pile) = (fx, pile);

        GoldAsset Look => _fx.Look.Gold;
        public bool IsAtRest => _all.Count == 0;
        public void Clear() => _all.Clear();

        // key = the clear it waits for, turn = 0, 1, 2
        public void Add(int tile, int key, int turn) => _all.Add(new Courier { Tile = tile, Key = key, Turn = turn, Age = float.NegativeInfinity });

        public void Send(int key)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                var c = _all[i];
                if (c.Key != key || c.Way != Way.Waits) continue;
                c.Age = -Look.FirstAfter - c.Turn * Look.Gap;
                _all[i] = c;
            }
        }

        public void Step(float dt)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                var c = _all[i];
                c.Age += dt;
                bool gone = false;
                switch (c.Way)
                {
                    case Way.Waits when c.Age >= 0:
                        (c.Way, c.Age) = (Way.Comes, 0);
                        c.At = c.From = Over(c.Tile) + Look.ComeFrom;
                        _fx.Play(_fx.Look.Sounds.Wings);
                        break;
                    case Way.Comes:
                        c.At = Vector2.LerpUnclamped(c.From, Over(c.Tile), Look.Come.Evaluate(c.Age / Look.ComeTime));
                        if (c.Age < Look.ComeTime) break;
                        c.Way = _pile.Lift(c.Tile, Look.CarryTime) ? Way.Carries : Way.Leaves; // a magnet may have been faster
                        (c.From, c.Age) = (c.At, 0);
                        break;
                    case Way.Carries:
                        c.At = Over(c.Tile);
                        if (_pile.IsCarried(c.Tile) && c.Age < Look.CarryTime) break;
                        if (c.Age >= Look.CarryTime)
                        {
                            _fx.Play(_fx.Look.Sounds.CourierDrop);
                            _fx.Hit(_fx.Look.Screen.Courier, c.At);
                        }
                        (c.Way, c.From, c.Age) = (Way.Leaves, c.At, 0);
                        break;
                    case Way.Leaves:
                        c.At = Vector2.LerpUnclamped(c.From, c.From + Look.LeaveTo, Look.Leave.Evaluate(c.Age / Look.LeaveTime));
                        gone = c.Age >= Look.LeaveTime;
                        break;
                }
                if (gone) _all.RemoveAt(i--);
                else _all[i] = c;
            }
        }

        Vector2 Over(int tile)
        {
            _pile.Pose(tile, out var at, out _, out _);
            return at - new Vector2(0, Look.Above);
        }

        public void Draw()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                var c = _all[i];
                if (c.Way == Way.Waits) continue;
                float beat = Mathf.PingPong(c.Age / Look.FlapTime * 2, 1); // up and down
                var wings = _fx.Look.Pigeon[Mathf.Min((int)(beat * _fx.Look.Pigeon.Length), _fx.Look.Pigeon.Length - 1)];
                _fx.Draw(wings, c.At, Vector2.one * Look.Size, Color.white);
            }
        }
    }
}

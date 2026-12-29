using System;
using System.Collections.Generic;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // Three stamps that have landed: tied up, stamped and dropped in the mail bag. Their slots are free from the start.
    public class ClearView
    {
        // Key = one of the three, for what waits for its rubber stamp. Express 0 = by a magnet.
        public struct Bundle
        {
            public int Key, Express;
            public Sprite Face;
            public Vector2 A, B, C; // where they lay
            public float Size, Age;
            public bool IsGold, IsStamped;
            public Vector2 Middle; // where the stack lies
        }

        const float LongAgo = 1000; // seconds

        readonly LevelFx _fx;
        readonly List<Bundle> _all = new();
        float _sinceDrop, _sinceJump, _sinceStreak;

        public ClearView(LevelFx fx) => _fx = fx;

        ClearAsset Look => _fx.Look.Clear;
        public bool IsAtRest => _all.Count == 0;
        public bool BagIsClosed { get; set; }

        public event Action<Bundle> Stamped; // the rubber stamp hits

        public void Clear()
        {
            _all.Clear();
            BagIsClosed = false;
            _sinceDrop = _sinceJump = _sinceStreak = LongAgo;
        }

        public void Add(Bundle bundle)
        {
            bundle.Middle = (bundle.A + bundle.B + bundle.C) / 3 - new Vector2(0, Look.Lift * bundle.Size);
            _all.Add(bundle);
            _fx.Play(_fx.Look.Sounds.Clear);
        }

        public void CloseBag()
        {
            BagIsClosed = true;
            _sinceDrop = 0;
            if (!_fx.Screen.IsReduced) _sinceJump = 0;
        }

        public void Step(float dt)
        {
            (_sinceDrop, _sinceJump, _sinceStreak) = (_sinceDrop + dt, _sinceJump + dt, _sinceStreak + dt);
            for (int i = 0; i < _all.Count; i++)
            {
                var b = _all[i];
                b.Age += dt;
                bool hits = !b.IsStamped && b.Age >= Look.StampAt;
                b.IsStamped |= hits;
                _all[i] = b;
                if (hits) Stamp(b);
                if (b.Age < Look.BagAt) continue;
                _sinceDrop = 0;
                _all.RemoveAt(i--);
            }
        }

        void Stamp(in Bundle b)
        {
            var (express, gold, middle) = (_fx.Look.Express, _fx.Look.Gold, b.Middle);
            _fx.Under.Add(_fx.Look.Smoke, middle, Look.DustColor, Look.Dust, light: false);
            if (b.Express > 1) _fx.Play(_fx.Look.Sounds.Express, b.Express - 2);
            if (b.Express >= express.StreakFrom) _sinceStreak = 0;
            if (b.Express >= express.ConfettiFrom) _fx.Shatter(_fx.Look.Paper, middle, express.Confetti, express.ConfettiColors, _fx.Screen.Light);
            if (b.Express >= express.JumpFrom && !_fx.Screen.IsReduced) _sinceJump = 0;
            if (b.IsGold)
            {
                _fx.Play(_fx.Look.Sounds.Gold);
                _fx.Flash(_fx.Look.Glow, middle, gold.Color, gold.Glow);
                _fx.Flash(_fx.Look.Rays, middle, gold.Color, gold.Rays);
                _fx.Flash(_fx.Look.Ring, middle, gold.Color, gold.Ring);
            }
            int strength = _fx.Look.Screen.OfClear(b.Express);
            _fx.Hit(b.IsGold ? Mathf.Max(strength, _fx.Look.Screen.GoldClear) : strength, middle);
            Stamped?.Invoke(b);
        }

        public void DrawBag()
        {
            float squash = Look.BagDepth * Juice.Wobble(_sinceDrop / Look.BagTime);
            var express = _fx.Look.Express;
            float jump = _sinceJump < express.JumpTime ? express.Jump.Evaluate(_sinceJump / express.JumpTime) : 0;
            _fx.Draw(BagIsClosed ? _fx.Look.BagClosed : _fx.Look.BagOpen, _fx.Bag - new Vector2(0, jump), Juice.Stretched(squash) * _fx.BagSize, Color.white);
            if (_sinceStreak >= express.StreakTime) return;
            float t = _sinceStreak / express.StreakTime, half = _fx.Look.Shelf.rect.width / _fx.Look.PxPerUnit / 2;
            _fx.Draw(_fx.Look.Streak, _fx.Look.ShelfAt + new Vector2(Mathf.Lerp(-half, half, t), 0), express.StreakSize / _fx.Look.Streak.rect.size * _fx.Look.PxPerUnit,
                _fx.Look.Gold.Color.Faded(express.StreakFade.Evaluate(t) * _fx.Screen.Light), light: true);
        }

        public void Draw()
        {
            for (int i = 0; i < _all.Count; i++) Draw(_all[i]);
        }

        void Draw(in Bundle b)
        {
            float way = Look.Together.Evaluate(b.Age / Look.TogetherTime), fall = Mathf.InverseLerp(Look.StampAt, Look.BagAt, b.Age);
            var middle = Vector2.LerpUnclamped(b.Middle, _fx.BagMouth, Look.Drop.Evaluate(fall)) - new Vector2(0, Look.DropRise.Evaluate(fall) * b.Size);
            float size = b.Size * Look.DropSize.Evaluate(fall), turn = Look.DropTurn * Mathf.Deg2Rad * fall;
            var pressed = Juice.Stretched(Look.PressDepth * Juice.Wobble((b.Age - Look.StampAt) / Look.PressTime)) * size;
            if (b.Age < Look.StampAt) pressed = Vector2.one * size;
            for (int i = 0; i < 3; i++)
            {
                var from = (i == 0 ? b.A : i == 1 ? b.C : b.B) - b.Middle; // the middle one on top
                var stacked = new Vector2(i - 1, 1 - i) * (Look.Stack * size);
                _fx.DrawOnStamp(b.Face, middle + (way < 1 ? Vector2.LerpUnclamped(from, stacked, way) : stacked), pressed, Color.white, turn);
            }
            var top = middle + new Vector2(1, -1) * (Look.Stack * size);
            if (b.Age >= Look.TieAt) _fx.DrawOnStamp(_fx.Look.Bundle, top, pressed * Look.Tie.Evaluate((b.Age - Look.TieAt) / Look.TieTime), Color.white, turn);
            if (b.IsStamped) _fx.DrawOnStamp(_fx.Look.Mark, top, pressed * Look.MarkSize, Look.MarkColor, turn);
            float t = 0.5f + (b.Age - Look.StampAt) / (2 * Look.RubberTime);
            if (t is > 0 and < 1) _fx.DrawOnStamp(_fx.Look.Rubber, b.Middle - new Vector2(0, Look.RubberHeight.Evaluate(t) * b.Size), Vector2.one * (Look.RubberSize * b.Size), Color.white.Faded(Look.RubberFade.Evaluate(t)));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // The points of each match, blast and destroyer flight, as numbers that rise from the killed candies. Together they are the score.
    public class FloatingPoints
    {
        public class Label
        {
            public Vector2 At; // in cells
            public int Points;
            public Color Color;
            public float Age, Quiet; // Quiet = since the last points were added
        }

        readonly LookAsset _look;
        readonly ScoreAsset _score;
        readonly int _size; // of the board
        readonly List<Label> _labels = new(); // oldest first
        int _held; // points of bonuses at work: a number on top of them would hide them, so what they hit shows them
        Label _flight; // destroyers kill a candy at a time: their points go into one number

        public FloatingPoints(LookAsset look, ScoreAsset score, int size) => (_look, _score, _size) = (look, score, size);

        public IReadOnlyList<Label> Labels => _labels;

        public void Step(float dt)
        {
            for (int i = _labels.Count - 1; i >= 0; i--)
            {
                var l = _labels[i];
                (l.Age, l.Quiet) = (l.Age + dt, l.Quiet + dt);
                if (l.Quiet >= _score.PointsLife) _labels.RemoveAt(i);
            }
        }

        // Call once for each simulation step's events.
        public void Read(List<SimEvent> events)
        {
            if (!events.Exists(e => e is Killed)) return;
            var kills = events.OfType<Killed>().ToList();
            var groups = events.OfType<Matched>().SelectMany(m => m.Groups).ToList();
            int matched = kills.Count - groups.Sum(g => g.Kills); // the matches' kills are a step's last ones, group by group
            var hits = kills.GetRange(0, matched);
            if (hits.TrueForAll(k => k.Type.IsBonus))
            {
                _held += hits.Sum(_score.Rules.PointsOf);
                hits.Clear();
            }
            foreach (var x in events.OfType<Exploded>())
            {
                bool InBlast(Killed k) => k.Type.CellsFrom(k.Cell).Any(c => Math.Abs(c.Row - x.Cell.Row) <= x.Radius && Math.Abs(c.Col - x.Cell.Col) <= x.Radius);
                Add(hits.FindAll(InBlast), _look.Core);
                hits.RemoveAll(InBlast);
            }
            if (_flight != null && _flight.Quiet < _score.PointsMergeTime && _labels.Contains(_flight))
            {
                if (hits.Count > 0) (_flight.Points, _flight.Quiet, _held) = (_flight.Points + hits.Sum(_score.Rules.PointsOf) + _held, 0, 0);
            }
            else if (hits.Count > 0) _flight = Add(hits, _look.Core);
            foreach (var (color, _, count) in groups)
            {
                Add(kills.GetRange(matched, count), Color.Lerp(_look.ColorOf(color), Color.white, _score.PointsWhiteness));
                matched += count;
            }
        }

        Label Add(List<Killed> kills, Color color)
        {
            if (kills.Count == 0) return null;
            // Kills above the board score too, so they are shown at its top.
            var at = new Vector2(kills.Average(k => k.Type.Middle(k.Cell).X), Mathf.Max(0, kills.Average(k => k.Type.Middle(k.Cell).Y)));
            // Numbers rise, so a number that would start on another one goes below it, or well above it at the bottom of the board.
            foreach (int way in new[] { 0, 1, 2, -2, -3 })
            {
                var free = at + new Vector2(0, way * _score.PointsGap.y);
                if (free.y < 0 || free.y > _size - 1 || _labels.Exists(l => Overlap(l.At, free))) continue;
                at = free;
                break;
            }
            if (_labels.Count == _score.MaxPoints) _labels.RemoveAt(0);
            var label = new Label { At = at, Points = kills.Sum(_score.Rules.PointsOf) + _held, Color = color };
            _held = 0;
            _labels.Add(label);
            return label;
        }

        bool Overlap(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) < _score.PointsGap.x && Mathf.Abs(a.y - b.y) < _score.PointsGap.y - 0.01f;
    }
}

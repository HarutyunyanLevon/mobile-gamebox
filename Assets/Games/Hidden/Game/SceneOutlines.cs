#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using Gamebox.Hidden.Rules;
using UnityEngine;

namespace Gamebox.Hidden
{
    // A cheat: draws around everything that a finger can hit, coloured by how hard it is, with its number and seconds.
    public class SceneOutlines : MonoBehaviour
    {
        const int Order = 2300;
        const float LineDp = 1.5f, LetterDp = 11;
        const int LetterPixels = 64;
        static readonly Color[] Colors = { Color.green, Color.yellow, new(1, 0.5f, 0), Color.red };

        readonly List<LineRenderer> _lines = new();
        readonly List<TextMesh> _labels = new();
        Material _material;
        int _usedLines, _usedLabels;

        void Awake() => _material = new Material(Shader.Find("Sprites/Default"));
        void OnDestroy() => Destroy(_material);

        // framed = a layer to show in white, or -1; all = the others too.
        public void Show(HiddenGame game, SceneData scene, bool all, int framed, PanZoom view)
        {
            (_usedLines, _usedLabels) = (0, 0);
            float dp = view.DpInWorld();
            for (int i = 0; i < scene.layers.Length; i++)
            {
                var layer = scene.layers[i];
                if (!layer.HasThing || (i != framed && !(all && game.IsShown(layer)))) continue;
                var color = i == framed ? Color.white : scene.ThingOf(layer.thing).oddity ? Color.magenta : Colors[(int)game.Config.DifficultyOf(layer)];
                foreach (var polygon in layer.outlines) Line(polygon.points, color, dp);
                Label(layer.Middle, $"{i} {layer.thing}\n{game.Config.SecondsFor(layer):0.#} s", color, dp);
            }
            if (all && game.Visit is { } visit)
                foreach (var p in scene.parts)
                {
                    if (visit.Open.Contains(p.name)) continue;
                    var place = Array.Find(p.at ?? Array.Empty<PartPlace>(), a => a.arrangement == visit.Arrangement);
                    var (x, y, w, h) = place != null ? (place.x, place.y, place.w, place.h) : (p.x, p.y, p.w, p.h);
                    Line(new[] { x, y, x + w, y, x + w, y + h, x, y + h }, Color.cyan, dp);
                }
            for (int i = 0; i < _lines.Count; i++) _lines[i].enabled = i < _usedLines;
            for (int i = 0; i < _labels.Count; i++) _labels[i].gameObject.SetActive(i < _usedLabels);
        }

        void Line(float[] points, Color color, float dp)
        {
            if (_usedLines == _lines.Count)
            {
                var made = new GameObject("Line").AddComponent<LineRenderer>();
                made.transform.SetParent(transform, false);
                (made.sharedMaterial, made.loop, made.sortingOrder) = (_material, true, Order);
                _lines.Add(made);
            }
            var line = _lines[_usedLines++];
            line.startColor = line.endColor = color;
            line.widthMultiplier = LineDp * dp;
            line.positionCount = points.Length / 2;
            for (int i = 0; i < line.positionCount; i++) line.SetPosition(i, new System.Numerics.Vector2(points[2 * i], points[2 * i + 1]).ToWorld());
        }

        void Label(System.Numerics.Vector2 at, string text, Color color, float dp)
        {
            if (_usedLabels == _labels.Count)
            {
                var made = new GameObject("Label").AddComponent<TextMesh>(); // the engine's own font, so nothing for it is in the scene
                made.transform.SetParent(transform, false);
                (made.font, made.fontSize, made.anchor) = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), LetterPixels, TextAnchor.MiddleCenter);
                var drawn = made.GetComponent<MeshRenderer>();
                (drawn.sharedMaterial, drawn.sortingOrder) = (made.font.material, Order + 1);
                _labels.Add(made);
            }
            var label = _labels[_usedLabels++];
            (label.text, label.color, label.characterSize) = (text, color, 10 * LetterDp * dp / LetterPixels);
            label.transform.position = at.ToWorld();
        }
    }
}
#endif

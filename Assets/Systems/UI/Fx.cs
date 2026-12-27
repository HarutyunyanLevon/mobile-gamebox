using UnityEngine;

namespace Gamebox.UI
{
    // For the shaders in UI/Effects: their clock, and what the colour of a sprite means to each. All values are 0 to 1.
    // Draw with Painter.DrawFx(material, sprite, at, size, Fx.Dissolve(0.4f, seed)).
    public static class Fx
    {
        static readonly int Clock = Shader.PropertyToID("_FxTime");
        static float _time;

        // Once per frame, with the game's own time: a freeze then holds the effects too.
        public static void Step(float dt) => Shader.SetGlobalFloat(Clock, _time += dt);

        // seed = which crystals go first.
        public static Color Dissolve(float gone, float seed = 0, float alpha = 1) => new(gone, seed, 0, alpha);

        // later = part of the time between two sweeps; from the cell, the light runs over the board.
        public static Color Shine(float later = 0, float strength = 1, float alpha = 1) => new(Mathf.Repeat(later, 1), strength, 0, alpha);

        public static Color Outline(float width = 1, float alpha = 1) => new(0, width, 0, alpha);

        // turns = any number, 1 is once around; charge = white hot before it fires.
        public static Color Swirl(float turns, float charge = 0, float alpha = 1) => new(Mathf.Repeat(turns, 1), charge, 0, alpha);

        public static Color Jelly(float phase, float amount = 0.35f, float alpha = 1) => new(Mathf.Repeat(phase, 1), amount, 0, alpha);

        // Lightning and trails: any sprite, stretched between two places on the board. The head of a trail is at "to".
        public static void DrawBetween(this Painter painter, Material material, Sprite sprite, Vector2 from, Vector2 to, float width, Color color)
        {
            var way = to - from;
            float seed = 0.05f + 0.9f * Mathf.Repeat(to.x * 0.37f + to.y * 0.73f, 1); // each target its own shape
            painter.DrawFx(material, sprite, (from + to) / 2, new Vector2(way.magnitude, width), color, Mathf.Atan2(way.y, way.x), Mathf.Floor(way.magnitude * 10) + seed);
        }
    }
}

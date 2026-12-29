#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using Gamebox.Plain;
using Gamebox.Tiles.Rules;
using UnityEngine;

namespace Gamebox.Tiles
{
    // A cheat: writes over the pile what a player cannot see. Hidden faces, how many stamps lie on each, what is beside a seal, and frames.
    public class TilesMarks : MonoBehaviour
    {
        const float Face = 0.5f, Letters = 0.26f, Line = 0.05f; // of a stamp
        static readonly Color Framed = Color.white, Beside = new(1, 0.35f, 0.3f);

        public bool Faces, Counts, Seals;
        public IReadOnlyList<Cell> Frames = Array.Empty<Cell>(); // whose row is the number of a stamp
        public TilesGame Game; // null = nothing is shown

        LevelView _level;
        Sprite[] _pictures;
        Camera _camera;
        GUIStyle _style;

        public void Use(LevelView level, Sprite[] pictures) => (_level, _pictures, _camera) = (level, pictures, Camera.main);

        void OnGUI()
        {
            if (Game == null || Event.current.type != EventType.Repaint) return;
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Bold };
            float size = SizeOfStamps();
            var gone = new Bits();
            for (int i = 0; i < Game.Pile.Count; i++) if (Game.PlaceOf(i) != Place.Pile) gone = gone.With(i);
            foreach (int tile in Game.Pile.DrawOrder)
            {
                if (Game.PlaceOf(tile) != Place.Pile) continue;
                var place = At(tile, size);
                if (Faces && !Game.IsSeen(tile)) DrawFace(place, _pictures[Game.PictureOf(tile)]);
                if (Seals && Game.OpensSeal(tile)) Frame(place, Beside);
                int above = Game.Pile.CoveredBy(tile).Except(gone).Count;
                if (!Counts || above == 0) continue;
                _style.fontSize = Mathf.RoundToInt(place.height * Letters);
                GUI.Label(new Rect(place.x + 1, place.y + 1, place.width, place.height), $"<color=black>{above}</color>", _style);
                GUI.Label(place, $"{above}", _style);
            }
            foreach (var cell in Frames) if (cell.Row < Game.Pile.Count && Game.PlaceOf(cell.Row) != Place.Gone) Frame(At(cell.Row, size), Framed);
        }

        // In pixels, measured between the first stamp and one that lies in another row: the view tells only where they are.
        float SizeOfStamps()
        {
            var spots = Game.Pile.Spots;
            int first = 0;
            while (first < spots.Length && Game.PlaceOf(first) != Place.Pile) first++;
            for (int other = first + 1; other < spots.Length; other++)
                if (Game.PlaceOf(other) == Place.Pile && spots[other].Y != spots[first].Y)
                    return Mathf.Abs(ScreenOf(other).y - ScreenOf(first).y) * Pile.TileSize / Mathf.Abs(spots[other].Y - spots[first].Y);
            return 0;
        }

        Vector2 ScreenOf(int tile) => _camera.WorldToScreenPoint(_level.WorldOf(tile));

        // y down
        Rect At(int tile, float size)
        {
            var middle = ScreenOf(tile);
            return new Rect(middle.x - size / 2, Screen.height - middle.y - size / 2, size, size);
        }

        static void DrawFace(Rect place, Sprite picture)
        {
            Vector2 low = Vector2.one, high = Vector2.zero;
            foreach (var uv in picture.uv) (low, high) = (Vector2.Min(low, uv), Vector2.Max(high, uv));
            var small = new Rect(place.center - place.size * (Face / 2), place.size * Face);
            GUI.DrawTextureWithTexCoords(small, picture.texture, new Rect(low, high - low));
        }

        static void Frame(Rect place, Color color)
        {
            float line = Mathf.Max(2, place.width * Line);
            GUI.DrawTexture(place, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, color, line, 0);
        }
    }
}
#endif

using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace Gamebox.UI
{
    // Draws sprites anew each frame, later ones on top, with renderers that it keeps.
    // Places are in board cells: x = column, y = row, down; (0, 0) is the middle of the top left cell.
    public class Painter : MonoBehaviour
    {
        [SerializeField] Material _normal, _additive;
        [SerializeField] int _firstOrder;
        // Sprites that obey a mask are put together into one draw call, others get one each (SRP Batcher).
        [SerializeField, Tooltip("Fewer draw calls. Only for a scene without a sprite mask")] bool _noMask;

        readonly List<SpriteRenderer> _renderers = new();
        readonly HashSet<Sprite> _known = new(); // drawn with an effect before
        int _used, _shown;
        Vector2 _middle;

        public bool Clipped { get; set; } // to the board, by its sprite mask

        public void Begin(int columns, int rows) => (_used, _middle, Clipped) = (0, new Vector2(columns - 1, rows - 1) / 2, false);

        public Vector3 Place(Vector2 cell) => new(cell.x - _middle.x, _middle.y - cell.y);

        // size = width and height on the board, angle in radians, clockwise.
        public void Draw(Sprite sprite, Vector2 at, Vector2 size, Color color, float angle = 0, bool light = false) =>
            Draw(light ? _additive : _normal, sprite, at, size, color, angle, 0);

        // With an effect's material, whose values are in the color: see Fx. The sprite's mesh must be its full rect.
        public void DrawFx(Material material, Sprite sprite, Vector2 at, Vector2 size, Color values, float angle = 0, float depth = 0)
        {
            if (_known.Add(sprite)) TellCorners(sprite);
            Draw(material, sprite, at, size, values, angle, depth);
        }

        // The effects need to know where in the sprite they are. The mesh of a batched sprite no longer tells, so it gets a second uv.
        static void TellCorners(Sprite sprite)
        {
            var (places, uvs) = (sprite.vertices, sprite.uv);
            Vector2 low = uvs[0], high = uvs[0];
            foreach (var uv in uvs) (low, high) = (Vector2.Min(low, uv), Vector2.Max(high, uv));
            var half = (high - low) / 2;
            using var corners = new NativeArray<Vector2>(places.Length, Allocator.Temp);
            for (int i = 0; i < places.Length; i++) corners.AsSpan()[i] = new Vector2(Mathf.Sign(places[i].x), Mathf.Sign(places[i].y)) * half;
            sprite.SetVertexAttribute(VertexAttribute.TexCoord1, corners);
        }

        void Draw(Material material, Sprite sprite, Vector2 at, Vector2 size, Color color, float angle, float depth)
        {
            if (_used == _renderers.Count)
            {
                var made = new GameObject("Sprite").AddComponent<SpriteRenderer>();
                made.transform.SetParent(transform, false);
                made.sortingOrder = _firstOrder + _used;
                _renderers.Add(made);
            }
            var r = _renderers[_used++];
            if (!r.enabled) r.enabled = true;
            r.sprite = sprite;
            r.color = color;
            r.sharedMaterial = material;
            r.maskInteraction = Clipped ? SpriteMaskInteraction.VisibleInsideMask : _noMask ? SpriteMaskInteraction.VisibleOutsideMask : SpriteMaskInteraction.None;
            var natural = sprite.bounds.size;
            r.transform.SetLocalPositionAndRotation(Place(at) + new Vector3(0, 0, depth), angle == 0 ? Quaternion.identity : Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg));
            r.transform.localScale = new Vector3(size.x / natural.x, size.y / natural.y, 1);
        }

        public void End()
        {
            for (int i = _used; i < _shown; i++) _renderers[i].enabled = false;
            _shown = _used;
        }
    }
}

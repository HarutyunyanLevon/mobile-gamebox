using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.UI
{
    // Draws sprites anew each frame, later ones on top, with renderers that it keeps.
    // Places are in board cells: x = column, y = row, down; (0, 0) is the middle of the top left cell.
    public class Painter : MonoBehaviour
    {
        [SerializeField] Material _normal, _additive;
        [SerializeField] int _firstOrder;

        readonly List<SpriteRenderer> _renderers = new();
        int _used, _shown;
        Vector2 _middle;

        public bool Clipped { get; set; } // to the board, by its sprite mask

        public void Begin(int columns, int rows) => (_used, _middle, Clipped) = (0, new Vector2(columns - 1, rows - 1) / 2, false);

        public Vector3 Place(Vector2 cell) => new(cell.x - _middle.x, _middle.y - cell.y);

        // size = width and height on the board, angle in radians, clockwise.
        public void Draw(Sprite sprite, Vector2 at, Vector2 size, Color color, float angle = 0, bool light = false)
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
            r.sharedMaterial = light ? _additive : _normal;
            r.maskInteraction = Clipped ? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
            var natural = sprite.bounds.size;
            r.transform.SetLocalPositionAndRotation(Place(at), angle == 0 ? Quaternion.identity : Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg));
            r.transform.localScale = new Vector3(size.x / natural.x, size.y / natural.y, 1);
        }

        public void End()
        {
            for (int i = _used; i < _shown; i++) _renderers[i].enabled = false;
            _shown = _used;
        }
    }
}

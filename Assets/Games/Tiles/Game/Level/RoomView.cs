using UnityEngine;

namespace Gamebox.Tiles
{
    // The wall and the counter behind a level. Where a screen is larger than they are, they grow from the edge between them.
    public class RoomView : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _wall, _counter;
        [SerializeField, Tooltip("Units from the middle of the screen, y up: lower edge of the wall, upper edge of the counter")] float _wallFrom = -3.78f, _counterFrom = -3.02f;
        [SerializeField, Tooltip("Of the pictures")] float _pxPerUnit = 127;

        // Units that the camera shows.
        public void Fit(Vector2 screen)
        {
            Fit(_wall, _wallFrom, screen.y / 2 - _wallFrom, screen.x, 1);
            Fit(_counter, _counterFrom, _counterFrom + screen.y / 2, screen.x, -1);
        }

        void Fit(SpriteRenderer part, float edge, float height, float width, int way)
        {
            var natural = part.sprite.bounds.size;
            float usual = part.sprite.pixelsPerUnit / _pxPerUnit, scale = Mathf.Max(usual, height / natural.y, width / natural.x);
            part.transform.localPosition = new Vector3(0, edge + way * natural.y * scale / 2, 0);
            part.transform.localScale = Vector3.one * scale;
        }
    }
}

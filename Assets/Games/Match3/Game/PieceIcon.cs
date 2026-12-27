using Gamebox.Match3.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Match3
{
    // A piece in menus and goals.
    public class PieceIcon : MonoBehaviour
    {
        [SerializeField] Image _back, _front;

        // With a gem, a piece from another layer comes with that candy, as on the board.
        public void Show(LookAsset look, PieceType type, PieceColor color, PieceType gem = null)
        {
            var (back, front) = (gem == null ? Layer.Main : type.Layer) switch
            {
                Layer.Cover => (look.SpriteOf(gem, color), look.SpriteOf(type, color)),
                Layer.Bottom => (look.SpriteOf(type, color), look.SpriteOf(gem, color)),
                _ => (null, look.SpriteOf(type, color)),
            };
            (_back.sprite, _back.enabled, _front.sprite) = (back, back != null, front);
            gameObject.SetActive(true);
        }
    }
}

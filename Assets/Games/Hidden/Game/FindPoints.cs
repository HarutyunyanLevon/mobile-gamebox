using System.Collections.Generic;
using Gamebox.UI;
using PrimeTween;
using TMPro;
using UnityEngine;

namespace Gamebox.Hidden
{
    // "+300" where a thing was found, warmer and larger with the combo. The eyes are there and not at the bar.
    public class FindPoints : MonoBehaviour
    {
        [SerializeField] TMP_Text _text; // copied for each

        readonly Stack<TMP_Text> _free = new();

        // at = pixels of the screen
        public void Show(HiddenLookAsset look, Vector2 at, int points, float heat, Color color, bool calm)
        {
            if (!_free.TryPop(out var text)) text = Instantiate(_text, transform);
            text.SetText("+{0}", points);
            var place = text.rectTransform;
            place.position = at;
            var from = place.anchoredPosition + new Vector2(0, look.PointsAbove);
            var half = (((RectTransform)transform).rect.size - place.rect.size) / 2; // at the edge it stays on the screen
            from = new Vector2(Mathf.Clamp(from.x, -half.x, half.x), Mathf.Clamp(from.y, -half.y, half.y));
            float size = Mathf.Lerp(1, look.PointsMostSize, heat);
            Move(0);
            text.gameObject.SetActive(true);
            Tween.Custom(this, 0f, 1f, look.PointsTime, (_, t) => Move(t), Ease.Linear).OnComplete(() =>
            {
                text.gameObject.SetActive(false);
                _free.Push(text);
            }, warnIfTargetDestroyed: false);

            void Move(float t)
            {
                float rest = 1 - t;
                place.anchoredPosition = from + new Vector2(0, calm ? 0 : look.PointsRise * (1 - rest * rest));
                place.localScale = Vector3.one * (size * (calm ? 1 : look.PointsPop.Evaluate(t)));
                text.color = color.Faded(look.PointsFade.Evaluate(t));
            }
        }
    }
}

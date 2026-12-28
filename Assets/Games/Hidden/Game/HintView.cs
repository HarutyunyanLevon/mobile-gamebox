using Gamebox.Hidden.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Hidden
{
    // Where the dog has smelled something: paw prints run there, a circle turns around the place,
    // and while it is outside the view an arrow at the edge points to it. The view never moves by itself.
    public class HintView : MonoBehaviour
    {
        [SerializeField] HiddenLookAsset _look;
        [SerializeField] SpriteRenderer _circle, _arrow;
        [SerializeField] SpriteRenderer[] _paws;

        Hint _hint;
        System.Numerics.Vector2 _from; // where the prints begin
        float _age;

        public string Thing => _hint?.Thing;
        public int Slot => _hint?.Slot ?? -1;

        // from = in pixels of the scene.
        public void Show(Hint hint, System.Numerics.Vector2 from)
        {
            (_hint, _from, _age) = (hint, from, 0);
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            _hint = null;
            gameObject.SetActive(false);
        }

        public void Tick(PanZoom view)
        {
            if (_hint == null) return;
            _age += Time.deltaTime;
            float dp = view.DpInWorld();
            float arrives = ShowPaws(view, dp), shown = Mathf.Clamp01((_age - arrives) / _look.CircleGrow);

            float grown = shown > 0 ? Juice.PopIn(shown, 1) : 0, beat = 1 + _look.CirclePulse * Mathf.Sin(_age * 2 * Mathf.PI / _look.CircleBeat);
            Place(_circle, _hint.Middle.ToWorld(), 2 * _hint.Radius / SceneAsset.PixelsPerUnit / _look.RingRadius * grown * beat, -_age * _look.CircleTurn, shown);

            bool away = !view.Sees(_hint.Middle);
            _arrow.enabled = away;
            if (!away) return;
            var at = view.ToView(_hint.Middle);
            var inside = new System.Numerics.Vector2(Mathf.Clamp(at.X, _look.ArrowEdge, view.View.X - _look.ArrowEdge), Mathf.Clamp(at.Y, _look.ArrowEdge, view.View.Y - _look.ArrowEdge));
            var way = (at - inside).ToUnity().normalized;
            inside -= (way * (_look.ArrowBob * (1 + Mathf.Sin(_age * 2 * Mathf.PI)))).ToRules();
            Place(_arrow, view.ToScene(inside).ToWorld(), _look.ArrowSize * dp * grown, Mathf.Atan2(-way.y, way.x) * Mathf.Rad2Deg, 1); // the picture points right
        }

        // One after another, left and right of the way, up to the circle. They fade while the circle stays. Returns when the last one is there.
        float ShowPaws(PanZoom view, float dp)
        {
            var way = (_hint.Middle - _from).ToUnity();
            float length = Mathf.Max(0, way.magnitude - _hint.Radius), gap = Mathf.Max(_look.PawGap * view.PxPerDp, length / _paws.Length);
            var along = way.normalized;
            var side = new Vector2(-along.y, along.x);
            float gone = _paws.Length * _look.PawEvery + _look.PawStay;
            for (int i = 0; i < _paws.Length; i++)
            {
                float stepped = Mathf.Clamp01((_age - i * _look.PawEvery) / _look.PawEvery), shown = stepped * Mathf.Clamp01((gone - _age) / _look.PawFade);
                _paws[i].enabled = shown > 0 && (i + 0.5f) * gap < length;
                if (!_paws[i].enabled) continue;
                var at = _from + (along * ((i + 0.5f) * gap) + side * (_look.PawSide * view.PxPerDp * (i % 2 == 0 ? 1 : -1))).ToRules();
                Place(_paws[i], at.ToWorld(), _look.PawSize * dp * Juice.PopIn(stepped, 2), Mathf.Atan2(-along.y, along.x) * Mathf.Rad2Deg - 90, shown);
            }
            return Mathf.Min(_paws.Length, length / gap) * _look.PawEvery;
        }

        void Place(SpriteRenderer r, Vector3 at, float width, float degrees, float alpha)
        {
            r.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, degrees));
            r.transform.localScale = Vector3.one * (width / r.sprite.bounds.size.x);
            r.color = _look.HintColor.Faded(alpha);
        }
    }
}

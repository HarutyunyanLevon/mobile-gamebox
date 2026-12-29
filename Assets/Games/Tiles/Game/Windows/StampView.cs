using PrimeTween;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gamebox.Tiles
{
    // A stamp of the album. One that is not full gets its colour from below, bundle by bundle.
    public class StampView : MonoBehaviour
    {
        [SerializeField] Image _place, _grey, _stamp;
        [SerializeField] TMP_Text _count;
        [SerializeField] Sprite _open, _full; // places
        [SerializeField] Color _openCount = new(0.29f, 0.165f, 0.102f), _fullCount = new(1, 1, 1); // on paper, on dark red
        [SerializeField, Tooltip("The stamp's lower and upper edge in its picture, 0 to 1")] float _low = 0.13f, _high = 0.89f;
        [SerializeField] float _punch = 0.2f, _punchTime = 0.4f;

        int _need;

        public void Show(Sprite picture, int have, int need)
        {
            _need = need;
            _grey.sprite = _stamp.sprite = picture;
            Show(have);
        }

        void Show(float have)
        {
            bool full = have >= _need;
            _place.sprite = full ? _full : _open;
            _grey.enabled = !full;
            _stamp.fillAmount = full ? 1 : have <= 0 ? 0 : Mathf.Lerp(_low, _high, have / _need);
            _count.color = full ? _fullCount : _openCount;
            _count.SetText("{0} / {1}", (float)Mathf.Min(Mathf.FloorToInt(have), _need), _need);
        }

        public Tween Fill(int from, int to, float time) => Tween.Custom(this, from, Mathf.Min(to, _need), time, (view, have) => view.Show(have), useUnscaledTime: true);
        public void Punch() => _ = Tween.PunchScale(transform, transform.localScale * _punch, _punchTime, 3, useUnscaledTime: true);
    }
}

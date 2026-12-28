using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // Somebody who has lost things: a face, and a dot for each thing that fills when it is there.
    public class PassengerView : MonoBehaviour
    {
        [SerializeField] Image _portrait;
        [SerializeField] Image[] _dots;
        [SerializeField] GameObject _done;
        [SerializeField] Color _missing = new(1, 1, 1, 0.25f), _here = new Color32(255, 226, 120, 255);
        [SerializeField] float _small = 0.7f, _bump = 0.25f, _jump = 46, _time = 0.35f; // _small = the dot of a missing thing; canvas units
        [SerializeField] float _dotPop = 0.7f, _dotEvery = 0.06f; // the dots, one after another when all are there

        int _wants, _has;
        Vector3 _rest;

        void Awake() => _rest = _portrait.transform.localPosition;

        public Vector2 Middle => _portrait.transform.position;
        public bool IsDone => _has >= _wants;

        public void Show(Sprite portrait, int wants, int has)
        {
            (_portrait.sprite, _wants, _has) = (portrait, wants, has);
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i].gameObject.SetActive(i < wants);
                Fill(i, i < has);
            }
            _done.SetActive(IsDone);
            gameObject.SetActive(true);
        }

        void Fill(int dot, bool here)
        {
            _dots[dot].color = here ? _here : _missing;
            _dots[dot].transform.localScale = Vector3.one * (here ? 1 : _small);
        }

        // Never CompleteAll: called from the end of a tween it would end the new ones too.
        Transform Still()
        {
            var t = _portrait.transform;
            Tween.StopAll(t);
            (t.localPosition, t.localRotation, t.localScale) = (_rest, Quaternion.identity, Vector3.one);
            return t;
        }

        public int Has => _has;

        void PopDot(int dot, float after) => Tween.PunchScale(_dots[dot].transform, Vector3.one * _dotPop, _time, 5, startDelay: after);

        // A thing has arrived.
        public void Take(bool calm)
        {
            if (IsDone) return;
            Fill(_has++, true);
            if (IsDone) _done.SetActive(true);
            if (calm) return;
            var t = Still();
            Tween.PunchScale(t, Vector3.one * _bump, _time, 6);
            PopDot(_has - 1, 0);
            if (!IsDone) return;
            for (int i = 0; i < _wants - 1; i++) PopDot(i, (i + 1) * _dotEvery);
            _done.transform.localScale = Vector3.zero;
            Tween.Scale(_done.transform, 1, _time, Ease.OutBack);
            Jump(0);
        }

        void Jump(float after) => Tween.PunchLocalPosition(_portrait.transform, new Vector3(0, _jump, 0), 2 * _time, 3, startDelay: after);

        // Everybody has everything.
        public void Cheer(float after)
        {
            Still();
            Jump(after);
        }

        // Says something.
        public void Nod() => Tween.PunchLocalRotation(Still(), new Vector3(0, 0, 10), _time, 6);
    }
}

using System;
using Gamebox.Hidden.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // What one wish looks like, by the kind of the list.
    public struct WishLook
    {
        public WishKind Kind;
        public Sprite Picture; // descriptions: of the family
        public string Text;
        public Sprite Owner;
        public AssetReferenceSprite Large; // of Picture, or null
    }

    // A place on the list. A tap chooses the wish for the dog, holding it shows it large.
    public class WishCard : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] RectTransform _body;
        [SerializeField] CanvasGroup _group;
        [SerializeField] Image _picture, _small, _face, _ground; // the ground is light, so that a shadow is seen on it
        [SerializeField] TMP_Text _word, _clue;
        [SerializeField] GameObject _found, _chosen, _hinted; // _hinted = the dog has shown where it is
        [SerializeField] Transform _check; // in _found
        [SerializeField] Color _shadow = new(0.05f, 0.02f, 0.14f, 0.85f);

        const float Ground = 1.2f; // sizes of the shadow on it

        HiddenLookAsset _look;

        public WishLook Look { get; private set; }
        public bool IsShown { get; private set; }
        public Vector2 Middle => transform.position;

        public event Action<bool> Held; // true = the finger is down
        public event Action<PointerEventData.InputButton> Tapped;

        public void Setup(HiddenLookAsset look) => _look = look;

        public void Show(WishLook wish)
        {
            (Look, IsShown) = (wish, true);
            Fill(wish, _picture, _small, _ground, _word, _clue, _shadow);
            _face.sprite = wish.Owner;
            _found.SetActive(false);
            _body.gameObject.SetActive(true);
            Tween.StopAll(_body);
            Tween.StopAll(_group);
            Tween.StopAll(_check);
            // Tweens set their first value only in the next frame, and until then the card would be seen in its place.
            (_body.localScale, _body.anchoredPosition, _group.alpha) = (Vector3.one, new Vector2(0, _look.CardDrop), 0);
            Tween.Alpha(_group, 0, 1, _look.CardIn);
            Tween.UIAnchoredPosition(_body, new Vector2(0, _look.CardDrop), Vector2.zero, _look.CardIn, Ease.OutBack);
        }

        // Pictures and shadows in the middle, words alone, a description beside the shadow of its family.
        public static void Fill(WishLook wish, Image picture, Image small, Image ground, TMP_Text word, TMP_Text clue, Color shadow)
        {
            picture.gameObject.SetActive(wish.Kind is WishKind.Pictures or WishKind.Outlines);
            picture.sprite = wish.Picture;
            picture.color = wish.Kind == WishKind.Outlines ? shadow : Color.white;
            word.gameObject.SetActive(wish.Kind == WishKind.Words);
            small.gameObject.SetActive(wish.Kind == WishKind.Descriptions);
            (small.sprite, small.color) = (wish.Picture, shadow);
            clue.gameObject.SetActive(wish.Kind == WishKind.Descriptions);
            var shade = wish.Kind == WishKind.Outlines ? picture : small;
            ground.gameObject.SetActive(wish.Kind is WishKind.Outlines or WishKind.Descriptions);
            (ground.transform.position, ground.rectTransform.sizeDelta) = (shade.transform.position, shade.rectTransform.sizeDelta * Ground);
            (word.text, clue.text) = (wish.Text, wish.Text);
        }

        // "Found": the card stays with a check mark until the next wish slides in.
        public void Stamp(Action hits)
        {
            IsShown = false;
            Mark(false, false);
            _found.SetActive(true);
            Tween.StopAll(_group);
            _group.alpha = 1;
            Tween.StopAll(_check);
            Tween.StopAll(_body);
            (_body.anchoredPosition, _check.localScale) = (Vector2.zero, Vector3.one * _look.StampSize);
            Tween.Scale(_check, _look.StampSize, 1, _look.StampTime, Ease.InQuad).OnComplete(() =>
            {
                hits();
                Tween.Scale(_body, _look.StampPress, 1, _look.StampRest, Ease.OutBack);
            });
        }

        // Shakes its head with a thing that only looks like it.
        public void Nod()
        {
            Tween.StopAll(_body);
            (_body.anchoredPosition, _body.localRotation, _body.localScale, _group.alpha) = (Vector2.zero, Quaternion.identity, Vector3.one, 1);
            Tween.PunchLocalRotation(_body, new Vector3(0, 0, _look.ShakeAngle / 2), _look.ShakeTime, _look.ShakeTimes / _look.ShakeTime);
        }

        public void Empty()
        {
            IsShown = false;
            _body.gameObject.SetActive(false);
        }

        public void Mark(bool chosen, bool hinted)
        {
            if (_chosen.activeSelf != chosen) _chosen.SetActive(chosen);
            if (_hinted.activeSelf != hinted) _hinted.SetActive(hinted);
        }

        public void OnPointerDown(PointerEventData e) { if (IsShown && e.button == PointerEventData.InputButton.Left) Held?.Invoke(true); }

        public void OnPointerUp(PointerEventData e)
        {
            if (IsShown && !e.dragging) Tapped?.Invoke(e.button);
            Held?.Invoke(false);
        }
    }
}

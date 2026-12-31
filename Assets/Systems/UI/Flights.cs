using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    // Pictures that fly over the screen, as coins to their label. Places are in screen pixels, sizes in canvas units.
    public class Flights : MonoBehaviour
    {
        [SerializeField] Image _image; // copied for each picture
        [SerializeField] float _time = 0.55f, _pop = 0.15f, _bend = 0.25f, _endSize = 0.5f; // bend = to the side, as part of the way
        [SerializeField, Tooltip("Of several: seconds between two, and pixels around their start")] float _gap = 0.06f, _spread = 40;

        readonly Stack<Image> _free = new();
        readonly List<Sequence> _flying = new();

        // begin = the size it is seen in already, as part of size: it takes off from there at once. 0 = it pops up first.
        public void Fly(Sprite sprite, Vector2 from, Vector2 to, float size, float delay = 0, Action landed = null, float begin = 0)
        {
            if (!_free.TryPop(out var image)) image = Instantiate(_image, transform);
            image.sprite = sprite;
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.transform.position = from;
            image.transform.localScale = Vector3.one * begin;
            image.gameObject.SetActive(true);
            var way = to - from;
            var middle = from + way / 2 + new Vector2(-way.y, way.x) * (_bend * (UnityEngine.Random.value < 0.5f ? 1 : -1));
            _flying.RemoveAll(s => !s.isAlive);
            _flying.Add(Sequence.Create(useUnscaledTime: true)
                .ChainDelay(delay)
                .Chain(Tween.Scale(image.transform, begin > 0 ? begin : 1, begin > 0 ? 0 : _pop, Ease.OutBack, useUnscaledTime: true))
                .Chain(Tween.Custom(0f, 1f, _time, t => image.transform.position = Vector2.Lerp(Vector2.Lerp(from, middle, t), Vector2.Lerp(middle, to, t), t), Ease.InQuad, useUnscaledTime: true))
                .Group(Tween.Scale(image.transform, _endSize, _time, Ease.InQuad, useUnscaledTime: true))
                .ChainCallback(() =>
                {
                    image.gameObject.SetActive(false);
                    _free.Push(image);
                    landed?.Invoke();
                }));
        }

        // Several of one picture, one after another. landed = for each of them.
        public void Shower(Sprite sprite, int count, Vector2 from, Vector2 to, float size, Action landed = null)
        {
            for (int i = 0; i < count; i++) Fly(sprite, from + UnityEngine.Random.insideUnitCircle * _spread, to, size, i * _gap, landed);
        }

        // At once, where they were going to.
        public void LandAll()
        {
            foreach (var flight in _flying) flight.Complete();
            _flying.Clear();
        }
    }
}

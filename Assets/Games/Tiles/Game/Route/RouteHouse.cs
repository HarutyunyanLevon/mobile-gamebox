using System;
using Gamebox.Core;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Tiles
{
    // A house of the route with its stop on the road. Its place is the stop's.
    public class RouteHouse : MonoBehaviour
    {
        [SerializeField] Image _house, _stop;
        [SerializeField] TMP_Text _number;
        [SerializeField] GameObject _starRow;
        [SerializeField] Image[] _stars;
        [SerializeField] Button _button;
        [SerializeField] Sprite _full, _empty;
        [SerializeField] Color _later = new(0.5f, 0.46f, 0.66f);
        [SerializeField] float _pop = 0.12f, _popTime = 0.5f;

        // foot = where the house stands, from the stop.
        public void Setup(int level, Sprite house, float scale, Vector2 foot, Sprite stop, Action<int> tapped)
        {
            _house.sprite = house;
            _house.SetNativeSize();
            _house.rectTransform.pivot = house.pivot / house.rect.size;
            _house.rectTransform.anchoredPosition = foot;
            _house.transform.localScale = Vector3.one * scale;
            _stop.sprite = stop;
            _number.SetText("{0}", level);
            _button.Bind(() => tapped(level));
        }

        public void Show(bool open, bool won, int stars)
        {
            _house.color = _stop.color = open ? Color.white : _later;
            _starRow.SetActive(won);
            for (int i = 0; i < _stars.Length; i++) _stars[i].sprite = i < stars ? _full : _empty;
        }

        public void Pop() => Tween.PunchScale(_house.transform, _house.transform.localScale * _pop, _popTime, 3, useUnscaledTime: true);
    }
}

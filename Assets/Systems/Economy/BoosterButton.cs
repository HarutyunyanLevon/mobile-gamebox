using System;
using Gamebox.Core;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Economy
{
    // A booster to use in a level: how many the player owns, or the level that opens it.
    public class BoosterButton : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] Button _button;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _count;
        [SerializeField] GameObject _armed; // waits for a tap on the board
        [SerializeField] GameObject _lock; // these two only where something can be locked
        [SerializeField] TMP_Text _lockLevel;
        [SerializeField, Tooltip("Canvas units and seconds, when it does nothing")] float _shake = 14, _shakeTime = 0.35f;

        ItemAsset _item;
        Boosters _boosters;
        Counters _counters;
        Tween _shaking;
        int _shown;

        public event Action<int> LockPressed; // the level that opens it

        public bool Armed { get => _armed.activeSelf; set => _armed.SetActive(value); }

        public void Setup(ItemAsset item, Boosters boosters, Action use)
        {
            (_item, _boosters) = (item, boosters);
            _icon.sprite = item.Icon;
            _button.Bind(use);
            Armed = false;
            if (isActiveAndEnabled) OnEnable();
        }

        [Inject]
        public void Construct(Counters counters)
        {
            _counters = counters;
            if (isActiveAndEnabled) OnEnable();
        }

        // Not until OnDestroy: a button that was never switched on does not get that one.
        void OnEnable()
        {
            if (_boosters == null) return;
            _boosters.Changed -= Refresh;
            _boosters.Changed += Refresh;
            if (_counters != null)
            {
                _counters.Changed -= Refresh;
                _counters.Changed += Refresh;
                _counters.Add(_item, this);
            }
            _shown = int.MaxValue; // nothing yet
            Refresh(null);
        }

        public void Shake()
        {
            if (!_shaking.isAlive) _shaking = Tween.PunchLocalPosition(transform, new Vector3(_shake, 0), _shakeTime, 8, useUnscaledTime: true);
        }

        // The button itself is off while it is locked.
        public void OnPointerClick(PointerEventData _)
        {
            if (_boosters.OpensAfter(_item) is not (> 0 and var level)) return;
            Shake();
            LockPressed?.Invoke(level);
        }

        void Refresh(ItemAsset _)
        {
            int count = _boosters.Count(_item), opensAfter = _boosters.OpensAfter(_item);
            bool open = opensAfter == 0;
            if (_lock != null)
            {
                _lock.SetActive(!open);
                _lockLevel.SetText("{0}", opensAfter);
            }
            _count.enabled = _button.interactable = open;
            if (_counters != null) count = _counters.Shown(_item, count, _shown);
            _shown = count;
            if (count > 0) _count.SetText("{0}", count);
            else _count.SetText("+");
        }

        void OnDisable()
        {
            if (_boosters == null) return;
            _boosters.Changed -= Refresh;
            if (_counters == null) return;
            _counters.Changed -= Refresh;
            _counters.Remove(this);
        }
    }
}

using System;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gamebox.Economy
{
    // A booster to use in a level: how many the player owns, or the level that opens it.
    public class BoosterButton : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] Button _button;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _count;
        [SerializeField] GameObject _armed; // waits for a tap on the board
        [SerializeField] GameObject _lock; // these two only where Lock is used
        [SerializeField] TMP_Text _lockLevel;
        [SerializeField, Tooltip("Canvas units and seconds, when it does nothing")] float _shake = 14, _shakeTime = 0.35f;

        ItemAsset _item;
        Inventory _inventory;
        int _opensAfter; // a level, 0 = open
        Tween _shaking;

        public event Action<int> LockPressed; // the level that opens it

        public bool Armed { get => _armed.activeSelf; set => _armed.SetActive(value); }

        public void Setup(ItemAsset item, Inventory inventory, Action use)
        {
            (_item, _inventory) = (item, inventory);
            _icon.sprite = item.Icon;
            _button.onClick.AddListener(() => use());
            Armed = false;
            if (isActiveAndEnabled) OnEnable();
        }

        // Not until OnDestroy: a button that was never switched on does not get that one.
        void OnEnable()
        {
            if (_inventory == null) return;
            _inventory.Changed -= Refresh;
            _inventory.Changed += Refresh;
            Refresh(null);
        }

        // Shows a lock with the level that opens it, instead of the count. 0 = open.
        public void Lock(int level)
        {
            _opensAfter = level;
            _lock.SetActive(level > 0);
            _lockLevel.SetText("{0}", level);
            _count.enabled = _button.interactable = level <= 0;
        }

        public void Shake()
        {
            if (!_shaking.isAlive) _shaking = Tween.PunchLocalPosition(transform, new Vector3(_shake, 0), _shakeTime, 8, useUnscaledTime: true);
        }

        // The button itself is off while it is locked.
        public void OnPointerClick(PointerEventData _)
        {
            if (_opensAfter <= 0) return;
            Shake();
            LockPressed?.Invoke(_opensAfter);
        }

        void Refresh(ItemAsset _)
        {
            int count = _inventory.Count(_item);
            if (count > 0) _count.SetText("{0}", count);
            else _count.SetText("+");
        }

        void OnDisable()
        {
            if (_inventory != null) _inventory.Changed -= Refresh;
        }
    }
}

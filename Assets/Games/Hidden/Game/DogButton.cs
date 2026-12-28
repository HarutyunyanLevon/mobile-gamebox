using System;
using Gamebox.Core;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // Biscuit, the station dog. He holds a few sniffs and wags when the player is long without a find.
    public class DogButton : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _dog;
        [SerializeField] Sprite _sits, _sniffs, _wags;
        [SerializeField] TMP_Text _count;
        [SerializeField] float _sniffTime = 1.6f, _wagTime = 0.3f, _wagAngle = 7, _shake = 14, _nose = 9, _breath = 0.02f, _breathTime = 3.4f;

        int _shown = -1;
        float _busy;
        bool _wagging;
        Vector3 _rest;
        Tween _shaking;
        Settings _settings;

        public Vector2 Middle => _dog.transform.position;

        public void Setup(Action tapped, Settings settings)
        {
            (_settings, _rest) = (settings, _dog.transform.localPosition);
            _button.onClick.AddListener(() => tapped());
        }

        public void Sniff()
        {
            Wag(false);
            _dog.sprite = _sniffs;
            _busy = _sniffTime;
            if (_settings.ReduceMotion) return;
            _shaking.Stop();
            _dog.transform.localPosition = _rest;
            _shaking = Tween.PunchLocalPosition(_dog.transform, new Vector3(0, -_nose, 0), _sniffTime, 5);
        }

        public void Wag(bool on)
        {
            if (_wagging == on) return;
            _wagging = on;
            _dog.sprite = on ? _wags : _sits;
            Tween.StopAll(_dog.transform);
            (_dog.transform.localPosition, _dog.transform.localRotation) = (_rest, Quaternion.identity);
            if (on && !_settings.ReduceMotion) Tween.LocalRotation(_dog.transform, new Vector3(0, 0, -_wagAngle), new Vector3(0, 0, _wagAngle), _wagTime, Ease.InOutSine, -1, CycleMode.Yoyo);
        }

        public void Refuse()
        {
            if (_settings.ReduceMotion) return;
            _shaking.Stop(); // only this one: he may be wagging
            _dog.transform.localPosition = _rest;
            _shaking = Tween.PunchLocalPosition(_dog.transform, new Vector3(_shake, 0, 0), _wagTime, 10);
        }

        public void Tick(int sniffs)
        {
            if (sniffs != _shown) _count.SetText("{0}", _shown = sniffs);
            _dog.transform.localScale = _settings.ReduceMotion ? Vector3.one : new Vector3(1, 1 + _breath * Mathf.Sin(Time.time * 2 * Mathf.PI / _breathTime), 1);
            if (_busy <= 0 || (_busy -= Time.deltaTime) > 0) return;
            _dog.sprite = _wagging ? _wags : _sits;
        }
    }
}

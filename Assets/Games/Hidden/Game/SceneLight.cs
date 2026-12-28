using System.Collections.Generic;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Hidden
{
    // The evening: all is dark but a round light in the middle of the play area, and the lamps glow.
    public class SceneLight : MonoBehaviour
    {
        [SerializeField] HiddenLookAsset _look;
        [SerializeField] SpriteRenderer _dark; // a picture with a round hole
        [SerializeField] SpriteRenderer _lamp; // copied for each

        [SerializeField] Camera _camera; // the light also falls beside the scene, where only its color is

        readonly List<SpriteRenderer> _lamps = new();
        float _holeDp, _shown;
        Color _day;
        System.Numerics.Vector2 _at; // pixels of the scene
        Settings _settings;
        bool _evening;

        public void Use(Settings settings) => (_settings, _day) = (settings, _camera.backgroundColor);

        public void Show(SceneData scene, HiddenGame game, bool evening)
        {
            if (!evening) _shown = 0;
            _camera.backgroundColor = evening ? _look.Night.Faded(1) : _day;
            (_evening, _holeDp) = (evening, game.Config.LightDp);
            _dark.gameObject.SetActive(evening);
            foreach (var lamp in _lamps) lamp.gameObject.SetActive(false);
            for (int i = 0; evening && i < scene.lights.Length; i++)
            {
                var light = scene.lights[i];
                if (light.repair != "" && !game.IsRepaired(scene.name, light.repair)) continue;
                if (i >= _lamps.Count) _lamps.Add(Instantiate(_lamp, transform));
                _lamps[i].transform.localPosition = new System.Numerics.Vector2(light.x, light.y).ToWorld();
                _lamps[i].transform.localScale = Vector3.one * (2 * light.r / SceneAsset.PixelsPerUnit / _lamp.sprite.bounds.size.x);
                _lamps[i].gameObject.SetActive(true);
            }
        }

        public void Tick(PanZoom view)
        {
            if (!_evening) return;
            // Carried by hand: it comes a little behind, and swings in.
            var behind = _shown == 0 || _settings.ReduceMotion ? System.Numerics.Vector2.Zero : (_at - view.Middle) * Mathf.Exp(-Time.deltaTime / _look.LightLag);
            float most = _look.LightMostLag * view.PxPerDp, far = behind.Length();
            _at = view.Middle + (far > most ? behind * (most / far) : behind);
            _shown = Mathf.MoveTowards(_shown, 1, Time.deltaTime / _look.NightFade);
            _dark.color = _look.Night.Faded(_shown);
            _dark.transform.position = _at.ToWorld();
            float width = 2 * _holeDp / _look.DarknessHole * view.DpInWorld() * (_settings.ReduceMotion ? 1 : 1 + _look.LightBreath * Mathf.Sin(Time.time * _look.LampSpeed));
            _dark.transform.localScale = Vector3.one * (width / _dark.sprite.bounds.size.x);
            for (int i = 0; i < _lamps.Count; i++)
                _lamps[i].color = _look.Lamp.Faded(_shown * (1 + _look.LampFlicker * Mathf.Sin(Time.time * _look.LampSpeed + i * 2)));
        }
    }
}

using System.Collections.Generic;
using Gamebox.Core;
using PrimeTween;
using TMPro;
using UnityEngine;
using VContainer;

namespace Gamebox.Economy
{
    // What the player has just got; the items pop up one after another.
    public class RewardWindow : UI.Window
    {
        [SerializeField] TMP_Text _title;
        [SerializeField] ItemView _item; // copied for each
        [SerializeField] float _delay = 0.3f, _step = 0.12f, _pop = 0.4f;
        [SerializeField] AudioClip _sound;

        SoundPlayer _sounds;
        Haptics _haptics;

        [Inject] public void Construct(SoundPlayer sounds, Haptics haptics) => (_sounds, _haptics) = (sounds, haptics);

        public void Setup(string title, IReadOnlyList<ItemAmount> items)
        {
            _title.text = title;
            for (int i = 0; i < items.Count; i++)
            {
                var view = Instantiate(_item, _item.transform.parent);
                view.Show(items[i]);
                view.transform.localScale = Vector3.zero;
                Tween.Scale(view.transform, 1, _pop, Ease.OutBack, startDelay: _delay + i * _step, useUnscaledTime: true);
            }
            _sounds.Play(_sound);
            _haptics.Play(Haptic.Click);
        }
    }
}

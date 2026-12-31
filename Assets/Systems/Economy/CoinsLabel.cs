using PrimeTween;
using TMPro;
using UnityEngine;
using VContainer;

namespace Gamebox.Economy
{
    // Counts up or down to the coins the player has.
    public class CoinsLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text _count;
        [SerializeField] float _time = 0.5f;

        Inventory _inventory;
        EconomyAsset _config;
        Counters _counters;
        int _shown;
        Tween _tween;

        [Inject]
        public void Construct(Inventory inventory, EconomyAsset config, Counters counters)
        {
            (_inventory, _config, _counters) = (inventory, config, counters);
            if (isActiveAndEnabled) OnEnable();
        }

        // Not until OnDestroy: a label that was never switched on does not get that one.
        void OnEnable()
        {
            if (_inventory == null) return;
            _inventory.Changed -= Refresh;
            _inventory.Changed += Refresh;
            _counters.Add(_config.Coins, this);
            Show(_inventory.Coins);
        }

        void Refresh(ItemAsset _)
        {
            if (_inventory.Coins == _shown) return;
            _tween.Stop();
            _tween = Tween.Custom(this, _shown, _inventory.Coins, _time, (label, value) => label.Show(Mathf.RoundToInt(value)), useUnscaledTime: true);
        }

        void Show(int coins)
        {
            _shown = coins;
            _count.SetText("{0}", coins);
        }

        void OnDisable()
        {
            _tween.Stop();
            if (_inventory == null) return;
            _inventory.Changed -= Refresh;
            _counters.Remove(this);
        }
    }
}

using PrimeTween;
using TMPro;
using UnityEngine;
using VContainer;

namespace Gamebox.Economy
{
    // Counts up or down to the coins the player has. Those that fly are counted as they land.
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
            _counters.TookOff -= Aim;
            _counters.TookOff += Aim;
            _counters.Landed -= Count;
            _counters.Landed += Count;
            _counters.Add(_config.Coins, this);
            Show(_inventory.Coins);
        }

        void Refresh(ItemAsset _)
        {
            _tween.Stop();
            int coins = Coins;
            if (coins == _shown) return;
            _tween = Tween.Custom(this, _shown, coins, _time, (label, value) => label.Show(Mathf.RoundToInt(value)), useUnscaledTime: true);
        }

        // The giving has just begun a count: it goes only to what does not fly. Nothing is shown at once, because more may take off in the same frame.
        void Aim(ItemAsset item)
        {
            if (item.Is(_config.Coins)) Refresh(item);
        }

        // At once: the pictures that land one after another are the counting.
        void Count(ItemAsset item)
        {
            if (!item.Is(_config.Coins)) return;
            _tween.Stop();
            Show(Coins);
        }

        int Coins => _counters.Shown(_config.Coins, _inventory.Coins, _shown);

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
            _counters.TookOff -= Aim;
            _counters.Landed -= Count;
            _counters.Remove(this);
        }
    }
}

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
        int _shown;
        Tween _tween;

        [Inject]
        public void Construct(Inventory inventory)
        {
            _inventory = inventory;
            inventory.Changed += Refresh;
            Show(inventory.Coins);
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

        void OnDestroy()
        {
            _tween.Stop();
            if (_inventory != null) _inventory.Changed -= Refresh;
        }
    }
}

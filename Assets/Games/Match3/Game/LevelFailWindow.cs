using Gamebox.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Match3
{
    // A lost level: go on with an extra, try again or leave.
    public class LevelFailWindow : UI.Window
    {
        [SerializeField] TMP_Text _title, _score, _extra, _price;
        [SerializeField] Button _continue, _again;
        [SerializeField] GameObject _coins; // beside the price

        public bool Continue { get; private set; }
        public bool Again { get; private set; }

        // Without an extra left the player can buy one on the spot.
        public void Setup(string title, int score, bool canContinue, string extra, ItemAsset item, Inventory inventory)
        {
            _title.text = title;
            _score.text = $"Score: {score}";
            _extra.text = $"Continue with {extra}";
            int owned = inventory.Count(item);
            _price.text = owned > 0 ? $"You have {owned}" : $"{item.Price}";
            _coins.SetActive(owned == 0);
            _continue.gameObject.SetActive(canContinue);
            _continue.interactable = owned > 0 || inventory.Coins >= item.Price;
            _continue.onClick.AddListener(() =>
            {
                Continue = (inventory.Count(item) > 0 || inventory.TryBuy(item)) && inventory.TrySpend(item);
                Close();
            });
            _again.onClick.AddListener(() => { Again = true; Close(); });
        }
    }
}

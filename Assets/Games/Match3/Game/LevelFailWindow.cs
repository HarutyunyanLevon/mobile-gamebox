using Gamebox.Core;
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
        [SerializeField] GameObject _purse; // what the player has, while going on costs coins

        public bool Continue { get; private set; }
        public bool Again { get; private set; }

        // Without an extra left the player can buy one on the spot. reason = for the log
        public void Setup(string title, int score, bool canContinue, string extra, ItemAsset item, Inventory inventory, Boosters boosters, Match3WordsAsset words, string reason)
        {
            _title.text = title;
            _score.text = string.Format(words.Score, score);
            _extra.text = string.Format(words.Continue, extra);
            int owned = inventory.Count(item);
            _price.text = owned > 0 ? string.Format(words.Owned, owned) : $"{item.Price}";
            _coins.SetActive(owned == 0);
            _purse.SetActive(canContinue && owned == 0);
            _continue.gameObject.SetActive(canContinue);
            _continue.interactable = owned > 0 || inventory.Coins >= item.Price;
            _continue.Bind(() =>
            {
                Continue = boosters.TryUseOrBuy(item, reason);
                Close();
            });
            _again.Bind(() => { Again = true; Close(); });
        }
    }
}

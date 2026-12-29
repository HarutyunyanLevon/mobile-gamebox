using Gamebox.Economy;
using Gamebox.Tiles.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Tiles
{
    // The tray is full: go on, try again or leave. Going on is paid and done here at once; the rest is up to whoever opened it.
    public class ShelfFullWindow : UI.Window
    {
        [SerializeField] TMP_Text _left, _text, _price;
        [SerializeField] GameObject _coin; // beside the price
        [SerializeField] Button _goOn, _again, _leave;

        public bool WentOn { get; private set; }
        public bool Again { get; private set; }

        public void Setup(TilesGame game, TilesWordsAsset words, ItemAsset takeOut, Inventory inventory)
        {
            bool free = game.FreeTakeOuts > 0;
            int owned = inventory.Count(takeOut);
            _left.SetText(words.ShelfLeft, game.Left);
            _text.text = game.CanContinue ? words.ShelfText : words.ShelfTextLast;
            _goOn.gameObject.SetActive(game.CanContinue);
            _goOn.interactable = free || owned > 0 || inventory.Coins >= takeOut.Price;
            _coin.SetActive(!free && owned == 0);
            if (free) _price.text = words.ShelfFree;
            else if (owned > 0) _price.SetText(words.ShelfOwned, owned);
            else _price.SetText("{0}", takeOut.Price);
            _goOn.onClick.AddListener(() =>
            {
                if (!game.CanContinue) return;
                WentOn = (game.FreeTakeOuts > 0 || ((inventory.Count(takeOut) > 0 || inventory.TryBuy(takeOut)) && inventory.TrySpend(takeOut))) && game.Continue();
                if (WentOn) Close();
            });
            _again.onClick.AddListener(() => { Again = true; Close(); });
            _leave.onClick.AddListener(Close);
        }

        // It needs an answer: a wrong touch of the back button would give the level up.
        public override void Back() { }
    }
}

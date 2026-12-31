using Gamebox.Core;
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
        [SerializeField] GameObject[] _costs; // the life on the other two buttons
        [SerializeField] Button _goOn, _again, _leave;

        public bool WentOn { get; private set; }
        public bool Again { get; private set; }

        public void Setup(TilesGame game, TilesWordsAsset words, ItemAsset takeOut, Inventory inventory, bool isLetter)
        {
            bool free = game.FreeTakeOuts > 0;
            int owned = inventory.Count(takeOut);
            _left.SetText(words.ShelfLeft, game.ToDeliver);
            int missing = free || owned > 0 ? 0 : takeOut.Price - inventory.Coins;
            if (!game.CanContinue) _text.text = isLetter ? words.ShelfTextLetter : words.ShelfTextLast;
            else if (missing > 0) _text.SetText(words.ShelfShort, missing);
            else _text.text = words.ShelfText;
            foreach (var cost in _costs) cost.SetActive(!isLetter);
            _goOn.gameObject.SetActive(game.CanContinue);
            _goOn.interactable = missing <= 0;
            _coin.SetActive(!free && owned == 0);
            if (free) _price.text = words.ShelfFree;
            else if (owned > 0) _price.SetText(words.ShelfOwned, owned);
            else _price.SetText("{0}", takeOut.Price);
            _goOn.Bind(() =>
            {
                if (!game.CanContinue) return;
                WentOn = (game.FreeTakeOuts > 0 || ((inventory.Count(takeOut) > 0 || inventory.TryBuy(takeOut, "a full shelf")) && inventory.TrySpend(takeOut, 1, "a full shelf"))) && game.Continue();
                if (WentOn) Close();
            });
            _again.Bind(() => { Again = true; Close(); });
            _leave.Bind(Close);
        }

        // It needs an answer: a wrong touch of the back button would give the level up.
        public override void Back() { }
    }
}

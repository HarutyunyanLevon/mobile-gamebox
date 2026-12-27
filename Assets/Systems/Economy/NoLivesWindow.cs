using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Economy
{
    // Out of lives: wait for the next one or buy one. Closes by itself once there is a life.
    public class NoLivesWindow : UI.Window
    {
        [SerializeField] TMP_Text _next, _price;
        [SerializeField] Button _buy;

        Lives _lives;
        int _shown = -1;

        [Inject]
        public void Construct(Lives lives, Inventory inventory, EconomyAsset config)
        {
            _lives = lives;
            _price.SetText("{0}", config.Life.Price);
            _buy.interactable = inventory.Coins >= config.Life.Price;
            _buy.onClick.AddListener(() => { if (inventory.TrySpend(config.Coins, config.Life.Price)) lives.Add(1); });
        }

        void Update()
        {
            if (_lives.Count > 0) Close();
            else LivesLabel.SetTime(_next, _lives.Next, ref _shown);
        }
    }
}

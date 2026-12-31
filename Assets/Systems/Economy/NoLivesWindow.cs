using Gamebox.Core;
using Gamebox.Plain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Economy
{
    // Out of lives: wait for the next one or buy one. Closes by itself once there is a life.
    public class NoLivesWindow : UI.Window
    {
        const string Reason = "buying";

        [SerializeField] TMP_Text _next, _price;
        [SerializeField] Button _buy;

        IRefill _lives;
        int _shown = -1;

        [Inject]
        public void Construct(Refills refills, EconomyAsset config)
        {
            _lives = refills.Lives;
            _price.SetText("{0}", config.Lives.Price);
            _buy.interactable = refills.CanBuy(config.Lives);
            _buy.Bind(() => refills.TryBuy(config.Lives, Reason));
        }

        void Update()
        {
            if (_lives.Count > 0) Close();
            else LivesLabel.SetTime(_next, _lives.Next, ref _shown);
        }
    }
}

using System;
using Gamebox.Economy;
using Gamebox.Merge.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Merge
{
    // A customer and what they want. A tap serves it once everything is on the board, or shows what is still missing.
    public class OrderCard : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] GameObject _order, _pause, _ready, _gift;
        [SerializeField] Image _portrait, _giftIcon;
        [SerializeField] WantView[] _wants;
        [SerializeField] TMP_Text _coins, _time;
        [SerializeField] float _pop = 0.35f, _beat = 0.05f, _beatTime = 0.5f;

        Order _shown;
        int _shownTime = -1; // seconds
        Tween _beating;

        public bool IsReady { get; private set; }
        public Vector2 Middle => transform.position;
        public Vector2 Coins => _coins.transform.position;

        public void Setup(Action tap) => _button.onClick.AddListener(() => tap());
        public Vector2 PlaceOf(int want) => _wants[Mathf.Min(want, _wants.Length - 1)].Middle;

        public void Show(Order order, Cell?[] found, MergeAsset asset)
        {
            bool here = order.ComesAt == 0;
            _order.SetActive(here);
            _pause.SetActive(!here);
            bool ready = here && Array.TrueForAll(found, c => c != null);
            if (ready != IsReady) Beat(ready);
            _ready.SetActive(ready);
            if (here)
            {
                _portrait.sprite = asset.CustomerOf(order.Customer).Portrait;
                for (int i = 0; i < _wants.Length; i++)
                {
                    if (i >= order.Wants.Count) { _wants[i].gameObject.SetActive(false); continue; }
                    var want = order.Wants[i];
                    _wants[i].Show(asset.Look.SpriteOf(want.Kind, want.Level), found[i] != null, want.Daily);
                }
                _coins.SetText("{0}", order.Coins);
                _gift.SetActive(order.Gift != "");
                if (order.Gift != "") _giftIcon.sprite = asset.Look.SpriteOf(order.Gift, 1);
                if (_shown != null && _shown != order) Tween.Scale(_order.transform, 0.6f, 1, _pop, Ease.OutBack);
            }
            _shown = order;
        }

        void Beat(bool ready)
        {
            IsReady = ready;
            _beating.Stop();
            transform.localScale = Vector3.one;
            if (ready) _beating = Tween.Scale(transform, 1, 1 + _beat, _beatTime, Ease.InOutSine, -1, CycleMode.Yoyo, useUnscaledTime: true);
        }

        public void Tick(TimeSpan comesIn) { if (_pause.activeSelf) LivesLabel.SetTime(_time, comesIn, ref _shownTime); }

        // The things that are still missing nod.
        public void Refuse(Cell?[] found)
        {
            for (int i = 0; i < found.Length && i < _wants.Length; i++)
                if (found[i] == null) Tween.PunchScale(_wants[i].transform, Vector3.one * 0.25f, _pop, 5);
        }

        void OnDestroy() => _beating.Stop();
    }
}

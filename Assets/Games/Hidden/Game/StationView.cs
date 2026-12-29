using System;
using Gamebox.Hidden.Rules;
using Gamebox.UI;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // The office between two visits: the scenes, what the next visit is, the next repair, the shelf and rush hour.
    public class StationView : MonoBehaviour
    {
        [SerializeField] CanvasGroup _group;
        [SerializeField] PlaceCard[] _places;
        [SerializeField] TMP_Text _plan, _news, _playText;
        [SerializeField] Color _plain = new Color32(220, 201, 247, 255), _gold = new Color32(255, 226, 120, 255); // of _news
        [SerializeField] GameObject _new;
        [SerializeField] Button _play, _home, _settings, _repair, _rush;
        [SerializeField] GameObject _offer, _allDone;
        [SerializeField] TMP_Text _repairName, _price, _rushText;
        [SerializeField] Image[] _shelf;
        [SerializeField] GameObject _rushLock;
        [SerializeField] Color _notFound = new(0.05f, 0.02f, 0.14f, 0.85f);
        [SerializeField] float _fade = 0.25f;

        HiddenAsset _asset;
        HiddenGame _game;

        public bool IsOpen { get; private set; } = true;
        public event Action Covers; // nothing behind it is seen any more

        public void Setup(HiddenAsset asset, HiddenGame game, Action play, Action rush, Action repair, Action home, Action settings, Action<HiddenAsset.Place> picked, Action click)
        {
            (_asset, _game) = (asset, game);
            Bind(_play, play);
            Bind(_rush, rush);
            Bind(_repair, repair);
            Bind(_home, home);
            Bind(_settings, settings);
            for (int i = 0; i < _places.Length; i++)
            {
                var place = asset.Places[i];
                _places[i].Setup(place, () => { click(); picked(place); });
            }

            void Bind(Button button, Action run) => button.onClick.AddListener(() => { click(); run(); });
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            Tween.StopAll(_group);
            _group.blocksRaycasts = open;
            if (open) gameObject.SetActive(true);
            var fade = Tween.Alpha(_group, open ? 1 : 0, _fade, useUnscaledTime: true);
            fade.OnComplete(() => { if (open) Covers?.Invoke(); else gameObject.SetActive(false); }, warnIfTargetDestroyed: false); // the scene can close under it
        }

        public void ShowLoading(bool loading) => _play.interactable = _rush.interactable = _repair.interactable = !loading;

        // pictures = null while they load.
        public void Refresh(string scene, SceneAsset pictures)
        {
            for (int i = 0; i < _places.Length; i++) _places[i].Show(_game, _asset.Places[i].Data != null ? _asset.Places[i].Data.Data.name : null);
            var words = _asset.Words;
            bool goesOn = _game.Saved is { } saved && saved.Scene == scene;
            var plan = _game.Plan(scene);
            var (kind, evening) = goesOn ? (_game.Saved.Kind, _game.Saved.Evening) : (plan.Kind, plan.Evening);
            string title = words.Of(kind).Title;
            _plan.text = plan.Tutorial && !goesOn ? "Your first day" : evening ? $"{title}, in the evening" : title;
            int doubles = _game.DoublesLeft;
            _news.text = goesOn ? $"{_game.Saved.Finds} of {_game.Saved.Wishes.Count} found" : plan.Tutorial ? "Somebody has lost an umbrella"
                : plan.Double ? $"Double coins, {doubles} visit{(doubles == 1 ? "" : "s")} left today" : "Three people have lost something";
            _news.color = !goesOn && plan.Double ? _gold : _plain;
            _new.SetActive(!goesOn && (plan.NewKind || plan.NewEvening));
            _playText.text = goesOn ? "Go on" : "Start";

            var next = _game.NextRepair(scene);
            _offer.SetActive(next != null);
            _allDone.SetActive(next == null);
            if (next is { } repair)
            {
                _repairName.text = _asset.PlaceOf(scene).Repairs[Array.IndexOf(_game.SceneOf(scene).repairs, repair.Name)];
                _price.SetText("{0}", repair.Price);
            }

            bool rush = _game.CanRush(scene);
            _rushLock.SetActive(!rush);
            _rushText.text = !rush ? $"From rank {_game.Config.RushFromRank}" : _game.RushPays ? $"{_game.Config.RushCoins} coins a find" : $"Best: {_game.RushBest(scene)}";
            ShowShelf(scene, pictures);
        }

        void ShowShelf(string scene, SceneAsset pictures)
        {
            var things = _game.SceneOf(scene).things;
            for (int i = 0, slot = 0; i < things.Length && slot < _shelf.Length; i++)
            {
                if (!things[i].oddity) continue;
                _shelf[slot].enabled = pictures != null;
                if (pictures != null) _shelf[slot].sprite = pictures.Cards[i];
                _shelf[slot].color = _game.HasOddity(scene, things[i].name) ? Color.white : _notFound;
                slot++;
            }
        }
    }
}

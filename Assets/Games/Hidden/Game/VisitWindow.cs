using System;
using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Hidden
{
    // How a visit or a rush hour went. All of it is paid and saved before.
    public class VisitWindow : UI.Window
    {
        [SerializeField] TMP_Text _title, _points, _coins, _rank, _rankStars, _mainText;
        [SerializeField] Button _main; // alone, or for the next visit beside the way to the station
        [SerializeField] GameObject _station;
        [SerializeField] GameObject _stars, _people, _double, _best, _rankRow, _dog;
        [SerializeField] Image[] _star, _portraits;
        [SerializeField] RectTransform _fill;
        [SerializeField] Color _missing = new(0.1f, 0.05f, 0.25f, 0.6f);
        [SerializeField] float _delay = 0.35f, _step = 0.3f, _pop = 0.4f, _big = 1.8f, _count = 0.8f;
        [SerializeField] float _starPitch = 0.12f, _cheer = 40, _cheerTime = 0.6f; // pitch: more for each star; canvas units

        public bool WantsNext { get; private set; }

        SoundPlayer _sounds;
        Haptics _haptics;
        bool _calm;

        [Inject] public void Construct(SoundPlayer sounds, Haptics haptics, Settings settings) => (_sounds, _haptics, _calm) = (sounds, haptics, settings.ReduceMotion);

        public void Setup(VisitFinished e, HiddenGame game, HiddenAsset asset)
        {
            var visit = e.Visit;
            _title.text = asset.Words.VisitDone;
            Common(asset, e.Coins, visit.Points, asset.Words.Points, canGoOn: !visit.Tutorial); // a new player shall see the station first
            _double.SetActive(e.Double);
            _best.SetActive(false);
            _dog.SetActive(false);
            for (int i = 0; i < _portraits.Length; i++)
            {
                _portraits[i].gameObject.SetActive(i < visit.Passengers.Count);
                if (i < visit.Passengers.Count) _portraits[i].sprite = asset.Words.Of(visit.Passengers[i]).Portrait;
            }
            _rank.SetText(asset.Words.Rank, game.RankOf(visit.Scene));
            if (game.NextRankStars(visit.Scene) is { } next) _rankStars.SetText("{0}/{1}", (float)game.StarsOf(visit.Scene), next);
            else _rankStars.SetText("{0}", game.StarsOf(visit.Scene));
            float now = PlaceCard.RankPart(game, visit.Scene), before = StarsBefore() is var had && game.Config.RankFor(had) < game.RankOf(visit.Scene) ? 0 : now * had / Mathf.Max(1, game.StarsOf(visit.Scene));
            _fill.SetPart(before);
            Tween.Custom(_fill, before, now, _count, (fill, part) => fill.SetPart(part), startDelay: _delay, useUnscaledTime: true);
            Background.Run(ShowStars(e.Stars, asset.Sounds.Star));
            int StarsBefore() => game.StarsOf(visit.Scene) - e.Stars;
        }

        public void Setup(RushFinished e, HiddenAsset asset)
        {
            _title.text = asset.Words.RushDone;
            Common(asset, e.Coins, e.Finds, e.Finds == 1 ? asset.Words.OneFound : asset.Words.ManyFound, canGoOn: false);
            foreach (var part in new[] { _stars, _people, _double, _rankRow }) part.SetActive(false);
            _best.SetActive(e.Best && e.Finds > 0);
            _dog.SetActive(true);
        }

        void Common(HiddenAsset asset, int coins, int count, string text, bool canGoOn)
        {
            _station.SetActive(canGoOn);
            _mainText.text = canGoOn ? asset.Words.Next : asset.Words.Collect;
            _main.Bind(() => { WantsNext = canGoOn; Close(); });
            _sounds.Play(asset.Sounds.Finish);
            Tween.Custom(_points, 0f, count, _count, (label, value) => label.SetText(text, Mathf.RoundToInt(value)), startDelay: _delay, useUnscaledTime: true);
            _points.SetText(text, 0);
            _coins.SetText("+{0}", 0);
            Tween.Custom(_coins, 0f, coins, _count, (label, value) => label.SetText("+{0}", Mathf.RoundToInt(value)), startDelay: _delay + _step, useUnscaledTime: true);
        }

        async Task ShowStars(int stars, AudioClip sound)
        {
            foreach (var star in _star) star.color = _missing;
            await Tween.Delay(_delay, useUnscaledTime: true);
            for (int i = 0; i < stars && i < _star.Length; i++)
            {
                if (this == null) return;
                _star[i].color = Color.white;
                _sounds.Play(sound, pitch: 1 + i * _starPitch);
                _haptics.Play(Haptic.Click);
                _star[i].transform.localScale = Vector3.one * _big;
                Tween.Scale(_star[i].transform, 1, _pop, Ease.OutBack, useUnscaledTime: true);
                if (!_calm && i < _portraits.Length) Tween.PunchLocalPosition(_portraits[i].transform, new Vector3(0, _cheer, 0), _cheerTime, 3, useUnscaledTime: true);
                await Tween.Delay(_step, useUnscaledTime: true);
            }
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Tiles
{
    // How a won level went: stars, score, stamps of the album that went up, new boosters. What it brought was given and saved before: a small reward flies to the coins here, a big one gets its own window after this one.
    public class TilesResultWindow : UI.Window
    {
        [SerializeField] TMP_Text _title, _score, _coins, _opened, _about; // About = what the new booster does
        [SerializeField] Image[] _stars; // empty ones
        [SerializeField] Sprite _full;
        [SerializeField] GameObject _coinRow, _stampRow, _pageFull;
        [SerializeField] StampView _stamp; // copied for each
        [SerializeField] Button _next, _route;
        [SerializeField, Min(1)] int _mostStamps = 4;
        [SerializeField] float _delay = 0.35f, _step = 0.3f, _pop = 0.4f, _big = 1.8f, _count = 0.8f;

        readonly List<(StampView View, int Before, int Now, bool Full)> _album = new();
        TilesAsset _asset;
        SoundPlayer _sounds;
        Haptics _haptics;
        Rewards _rewards;
        Counters _counters;

        public bool WantsNext { get; private set; }

        public Task Rewarded { get; private set; } = Task.CompletedTask; // shown, also after this window

        [Inject] public void Construct(SoundPlayer sounds, Haptics haptics, Rewards rewards, Counters counters) => (_sounds, _haptics, _rewards, _counters) = (sounds, haptics, rewards, counters);

        public void Setup(LevelEnd end, IReadOnlyList<ItemAmount> items, TilesCareer career, TilesAsset asset)
        {
            _asset = asset;
            var words = asset.Words;
            _title.text = end.IsLetter ? words.LetterWon : words.Won;
            _score.SetText(words.Score, 0);
            Tween.Custom(_score, 0f, end.Score, _count, (label, value) => label.SetText(words.Score, Mathf.RoundToInt(value)), startDelay: _delay, useUnscaledTime: true);
            _coinRow.SetActive(end.Coins > 0);
            _coins.SetText(words.CoinsWon, end.Coins);
            if (end.Coins > 0) _counters.Add(asset.Coins, _coinRow.transform);
            _pageFull.SetActive(end.Pages.Count > 0);

            // Those of a page that is full now come first, then those that are nearest to full; what was full before has nothing to show.
            foreach (var (picture, before, now) in end.Album.Where(a => a.Before < career.ClearsNeeded(a.Picture))
                         .OrderByDescending(a => end.Pages.Contains(a.Picture / asset.Config.Config.PageSize)).ThenByDescending(a => (float)a.Now / career.ClearsNeeded(a.Picture)).Take(_mostStamps))
            {
                var view = Instantiate(_stamp, _stamp.transform.parent);
                view.Show(asset.Look.Faces[picture], before, career.ClearsNeeded(picture));
                view.gameObject.SetActive(true);
                _album.Add((view, before, now, career.IsFull(picture)));
            }
            _stampRow.SetActive(_album.Count > 0);

            _opened.gameObject.SetActive(end.Opened.Count > 0);
            _about.gameObject.SetActive(end.Opened.Count > 0);
            var opened = end.Opened.Select(b => asset.Boosters[(int)b]);
            _opened.text = string.Format(words.NewBooster, string.Join(", ", opened.Select(b => b.Title)));
            _about.text = string.Join("\n", opened.Select(b => b.Text));

            bool goesOn = !end.IsLetter && career.Next > 0;
            _next.gameObject.SetActive(goesOn);
            _route.SetMain(!goesOn); // the only way on is the main button
            _next.Bind(() => { WantsNext = true; Close(); });
            _route.Bind(Close);
            Background.Run(Play(end.Stars));
            if (items.Count > 0) Rewarded = Reward(end.Pages.Count > 0 ? words.PageFull : words.Reward, items);
        }

        // Once the window has come to rest, from its stars.
        async Task Reward(string title, IReadOnlyList<ItemAmount> items)
        {
            await Tween.Delay(_delay, useUnscaledTime: true);
            if (this == null && items.All(a => a.Count < a.Item.BigFrom)) return; // closed at once, with its counter: a few coins are no reason for another window
            await _rewards.Show(title, items, this == null ? null : Counters.PlaceOf(_stars[_stars.Length / 2].rectTransform));
        }

        void OnDisable() => _counters?.Remove(_coinRow.transform);

        async Task Play(int stars)
        {
            await Tween.Delay(_delay, useUnscaledTime: true);
            for (int i = 0; i < stars && i < _stars.Length; i++)
            {
                if (this == null) return;
                Destroy(_stars[i].GetComponent<ThemedImage>()); // a won one looks the same in every theme
                (_stars[i].sprite, _stars[i].color) = (_full, Color.white);
                _sounds.Play(_asset.StarSounds[i]);
                _haptics.Play(Haptic.Click);
                _stars[i].transform.localScale = Vector3.one * _big;
                _ = Tween.Scale(_stars[i].transform, 1, _pop, Ease.OutBack, useUnscaledTime: true);
                await Tween.Delay(_step, useUnscaledTime: true);
            }
            foreach (var (view, before, now, full) in _album)
            {
                if (this == null) return;
                await view.Fill(before, now, _step);
                if (this == null) return;
                if (!full) continue;
                view.Punch();
                _sounds.Play(_asset.AlbumStamp);
            }
        }
    }
}

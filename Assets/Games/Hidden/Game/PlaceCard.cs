using System;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // A scene on the station: its picture, rank and stars, or that it is closed.
    public class PlaceCard : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _picture;
        [SerializeField] TMP_Text _title, _rank, _stars;
        [SerializeField] RectTransform _fill;
        [SerializeField] GameObject _open, _closed, _mastered; // _mastered = a gold frame

        Sprite[] _looks;
        HiddenWordsAsset _words;

        public void Setup(HiddenAsset.Place place, HiddenWordsAsset words, Action tapped)
        {
            (_looks, _words, _title.text) = (place.Looks, words, place.Title);
            _picture.sprite = _looks[0];
            _button.Bind(tapped);
        }

        public void Show(HiddenGame game, string scene)
        {
            bool open = scene != null && game.IsOpen(scene);
            _open.SetActive(open);
            _closed.SetActive(!open);
            _mastered.SetActive(open && game.NextRankStars(scene) == null);
            if (!open) return;
            _picture.sprite = _looks[Mathf.Min(game.RepairsOf(scene), _looks.Length - 1)];
            int stars = game.StarsOf(scene);
            _rank.SetText(_words.Rank, game.RankOf(scene));
            if (game.NextRankStars(scene) is { } next) _stars.SetText("{0}/{1}", (float)stars, next);
            else _stars.SetText("{0}", stars);
            _fill.SetPart(RankPart(game, scene));
        }

        // As the numbers beside it say: 3/9 = a third.
        public static float RankPart(HiddenGame game, string scene) => game.NextRankStars(scene) is { } next ? (float)game.StarsOf(scene) / next : 1;
    }
}

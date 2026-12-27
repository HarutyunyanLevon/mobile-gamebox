using System;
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

        public void Setup(HiddenAsset.Place place, Action tapped)
        {
            (_picture.sprite, _title.text) = (place.Picture, place.Title);
            _button.onClick.AddListener(() => tapped());
        }

        public void Show(HiddenGame game, string scene)
        {
            bool open = scene != null && game.IsOpen(scene);
            _open.SetActive(open);
            _closed.SetActive(!open);
            _mastered.SetActive(open && game.NextRankStars(scene) == null);
            if (!open) return;
            int stars = game.StarsOf(scene);
            _rank.SetText("Rank {0}", game.RankOf(scene));
            if (game.NextRankStars(scene) is { } next) _stars.SetText("{0}/{1}", (float)stars, next);
            else _stars.SetText("{0}", stars);
            _fill.SetPart(RankPart(game, scene));
        }

        // How much of the way to the next rank is done.
        public static float RankPart(HiddenGame game, string scene)
        {
            if (game.NextRankStars(scene) is not { } next) return 1;
            int from = game.Config.RankStars[game.RankOf(scene) - 1];
            return Mathf.Clamp01((float)(game.StarsOf(scene) - from) / (next - from));
        }
    }
}

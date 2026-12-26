using System;
using Gamebox.Match3.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Match3
{
    public class LevelTile : MonoBehaviour
    {
        static readonly string[] Plain = { "bomb", "gem", "line_h" }; // for a level that shows nothing new

        [SerializeField] Button _button;
        [SerializeField] TMP_Text _name;
        [SerializeField] GridLayoutGroup _grid;
        [SerializeField] PieceIcon _icon; // copied for each piece
        [SerializeField] GameObject _won;
        [SerializeField] float _area = 150;

        public void Setup(int number, Level level, Match3Asset game, System.Collections.Generic.Dictionary<string, PieceType> types, Action open)
        {
            _name.text = level.Name;
            var shows = level.Shows.Count > 0 ? level.Shows : Array.ConvertAll(Plain, id => types[id]);
            _grid.cellSize = Vector2.one * (_area / Mathf.Ceil(Mathf.Sqrt(shows.Count)));
            for (int i = 0; i < shows.Count; i++)
                Instantiate(_icon, _icon.transform.parent).Show(game.Look, shows[i], (PieceColor)((number + i) % game.Look.Colors.Length), types["gem"]);
            _button.onClick.AddListener(() => open());
            gameObject.SetActive(true);
        }

        public void Refresh(bool won) => _won.SetActive(won);
    }
}

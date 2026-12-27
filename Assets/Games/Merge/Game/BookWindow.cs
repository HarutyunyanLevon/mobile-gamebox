using Gamebox.Merge.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Merge
{
    // Every item there is, chain by chain. Those the player has not had yet are shadows.
    public class BookWindow : UI.Window
    {
        [SerializeField] TMP_Text _title; // copied for each chain
        [SerializeField] GridLayoutGroup _row; // too
        [SerializeField] Image _item; // in the row, copied for each item
        [SerializeField] Color _shadow = new(0, 0, 0, 0.45f);

        public void Setup(MergeGame game, MergeLookAsset look)
        {
            foreach (var chain in game.Config.Chains)
            {
                int seen = 0;
                var title = Instantiate(_title, _title.transform.parent);
                var row = Instantiate(_row, _row.transform.parent);
                for (int level = 1; level <= chain.Items.Length; level++)
                {
                    var item = Instantiate(_item, row.transform);
                    item.sprite = look.SpriteOf(chain.Id, level);
                    item.gameObject.SetActive(true);
                    if (game.HasSeen(chain.Id, level)) seen++;
                    else item.color = _shadow;
                }
                title.text = $"{chain.Title}  {seen}/{chain.Items.Length}";
                title.gameObject.SetActive(true);
                row.gameObject.SetActive(true);
            }
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Economy
{
    // An item's icon with how many.
    public class ItemView : MonoBehaviour
    {
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _count;

        public void Show(ItemAmount amount)
        {
            _icon.sprite = amount.Item.Icon;
            _count.SetText("{0}", amount.Count);
            gameObject.SetActive(true);
        }
    }
}

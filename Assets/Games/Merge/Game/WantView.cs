using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Merge
{
    // An item that an order asks for.
    public class WantView : MonoBehaviour
    {
        [SerializeField] Image _icon;
        [SerializeField] GameObject _here, _today; // on the board; the flower of the day

        public Vector2 Middle => _icon.transform.position;

        public void Show(Sprite icon, bool here, bool today)
        {
            _icon.sprite = icon;
            _here.SetActive(here);
            _today.SetActive(today);
            gameObject.SetActive(true);
        }
    }
}

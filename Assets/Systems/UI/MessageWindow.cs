using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    // A title, a text and one or two buttons. Confirmed = yes.
    public class MessageWindow : Window
    {
        [SerializeField] TMP_Text _title, _text, _yesText, _noText;
        [SerializeField] Button _yes, _no;

        public bool Confirmed { get; private set; }

        // The main button is the pink one. mainIsNo: when yes loses something, as in "Leave the level?".
        public void Setup(string title, string text, string yes = "OK", string no = null, bool mainIsNo = false)
        {
            (_title.text, _text.text, _yesText.text, _noText.text) = (title, text, yes, no);
            _no.gameObject.SetActive(no != null);
            if (mainIsNo) (_yes.image.sprite, _no.image.sprite) = (_no.image.sprite, _yes.image.sprite);
            _yes.onClick.AddListener(() => { Confirmed = true; Close(); });
            _no.onClick.AddListener(Close);
        }
    }
}

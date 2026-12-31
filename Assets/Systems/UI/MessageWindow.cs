using Gamebox.Core;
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

        public bool CanConfirm { set => _yes.interactable = value; }

        // with = what stands in the text and on the yes button at {0} and so on.
        public void Setup(Message message, params object[] with) =>
            Setup(message.Title, string.Format(message.Text, with), string.Format(message.Yes, with), message.No == "" ? null : message.No, message.MainIsNo);

        // The main button is the pink one. mainIsNo: when yes loses something, as in "Leave the level?". yes = null: as in the prefab.
        public void Setup(string title, string text, string yes = null, string no = null, bool mainIsNo = false)
        {
            (_title.text, _text.text, _noText.text) = (title, text, no);
            if (yes != null) _yesText.text = yes;
            _no.gameObject.SetActive(no != null);
            if (mainIsNo) (_yes.image.sprite, _no.image.sprite) = (_no.image.sprite, _yes.image.sprite);
            _yes.Bind(() => { Confirmed = true; Close(); });
            _no.Bind(Close);
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    // A title, a text and one or two buttons. Confirmed = the first button.
    public class MessageWindow : Window
    {
        [SerializeField] TMP_Text _title, _text, _yesText, _noText;
        [SerializeField] Button _yes, _no;

        public bool Confirmed { get; private set; }

        public void Setup(string title, string text, string yes = "OK", string no = null)
        {
            (_title.text, _text.text, _yesText.text, _noText.text) = (title, text, yes, no);
            _no.gameObject.SetActive(no != null);
            _yes.onClick.AddListener(() => { Confirmed = true; Close(); });
            _no.onClick.AddListener(Close);
        }
    }
}

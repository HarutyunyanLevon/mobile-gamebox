using System;
using UnityEngine;

namespace Gamebox.UI
{
    // The texts of a question. They stand in the asset or the scene of whoever asks it.
    [Serializable]
    public class Message
    {
        public string Title;
        [TextArea] public string Text;
        public string Yes;
        [Tooltip("Empty = only one button")] public string No;
        [Tooltip("The main button is no: when yes loses something")] public bool MainIsNo;
    }
}

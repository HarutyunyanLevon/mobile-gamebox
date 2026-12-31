using Gamebox.Core;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Meta
{
    // A talk, line by line. A tap finishes the line, the next one goes on.
    public class DialogWindow : UI.Window
    {
        [SerializeField] Image _portrait;
        [SerializeField] TMP_Text _speaker, _text;
        [SerializeField] Button _tap;
        [SerializeField] float _lettersPerSecond = 40;

        DialogAsset _dialog;
        int _line;
        Tween _typing;

        public void Setup(DialogAsset dialog)
        {
            _dialog = dialog;
            _tap.Bind(Next);
            Show();
        }

        public override void Back() => Next();

        void Next()
        {
            if (_typing.isAlive) _typing.Complete();
            else if (++_line < _dialog.Lines.Length) Show();
            else Close();
        }

        void Show()
        {
            var line = _dialog.Lines[_line];
            (_portrait.sprite, _speaker.text, _text.text) = (line.Portrait, line.Speaker, line.Text);
            _text.maxVisibleCharacters = 0;
            _typing = Tween.Custom(_text, 0f, line.Text.Length, line.Text.Length / _lettersPerSecond, (text, letters) => text.maxVisibleCharacters = (int)letters, Ease.Linear, useUnscaledTime: true);
        }

        protected override void OnDestroy()
        {
            _typing.Stop();
            base.OnDestroy();
        }
    }
}

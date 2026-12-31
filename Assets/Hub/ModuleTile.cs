using System;
using Gamebox.Core;
using Gamebox.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hub
{
    public class ModuleTile : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _title, _progress;
        [SerializeField] GameObject _soon;
        [SerializeField, Range(0, 1)] float _soonAlpha = 0.5f; // the icon of a game that is not there yet

        public void Setup(ModuleAsset module, string progress, Action open)
        {
            bool ready = module.Scene != "";
            _title.text = module.Title;
            _progress.text = progress;
            _icon.sprite = module.Icon;
            _icon.enabled = module.Icon != null;
            if (!ready) _icon.color = _icon.color.Faded(_soonAlpha);
            _soon.SetActive(!ready);
            _button.interactable = ready;
            _button.Bind(open);
            gameObject.SetActive(true);
        }
    }
}

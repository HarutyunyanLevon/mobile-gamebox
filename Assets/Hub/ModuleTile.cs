using System;
using Gamebox.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hub
{
    public class ModuleTile : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _title;
        [SerializeField] GameObject _soon;

        public void Setup(ModuleAsset module, Action open)
        {
            bool ready = module.Scene != "";
            _title.text = module.Title;
            _icon.sprite = module.Icon;
            _icon.enabled = module.Icon != null;
            _soon.SetActive(!ready);
            _button.interactable = ready;
            _button.onClick.AddListener(() => open());
            gameObject.SetActive(true);
        }
    }
}

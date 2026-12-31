using System;
using Gamebox.Core;
using Gamebox.UI;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Meta
{
    // Opens the quests, with those of the open game first. The same in the hub and in every game; the hub has a second one for the achievements.
    public class QuestsButton : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] GameObject _dot; // something to claim
        [SerializeField] bool _achievements;

        TaskBook _book;

        [Inject]
        public void Construct(Tasks tasks, Windows windows, Scenes scenes, ModuleAsset[] modules)
        {
            _book = _achievements ? tasks.Achievements : tasks.Quests;
            string game = Array.Find(modules, m => m.Scene == scenes.Current && m.Scene != "")?.Id;
            _button.Bind(() =>
            {
                if (!windows.AnyOpen && !scenes.IsBusy) Background.Run(windows.Show<TasksWindow>(w => w.Setup(_book, game)));
            });
        }

        void Update()
        {
            if (_dot.activeSelf != _book.AnyToClaim) _dot.SetActive(_book.AnyToClaim);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Gamebox.Core;
using Gamebox.Economy;
using TMPro;
using UnityEngine;
using VContainer;

namespace Gamebox.Meta
{
    // The tasks of one book, for quests and achievements.
    public class TasksWindow : UI.Window
    {
        [SerializeField] TMP_Text _title;
        [SerializeField] TaskRow _row; // copied for each task

        readonly List<TaskRow> _rows = new();
        Rewards _rewards;

        [Inject] public void Construct(Rewards rewards) => _rewards = rewards;

        // game = the open one, whose tasks come first. Null in the hub.
        public void Setup(TaskBook book, string game = null)
        {
            _title.text = book.Title;
            foreach (var task in book.Tasks.OrderBy(t => string.IsNullOrEmpty(game) || t.Game != game))
            {
                var row = Instantiate(_row, _row.transform.parent);
                row.gameObject.SetActive(true);
                row.Setup(task, () => Claim(book, task, row));
                _rows.Add(row);
            }
            Refresh(book);
        }

        void Claim(TaskBook book, TaskAsset task, TaskRow row)
        {
            var place = row.RewardPlace;
            if (book.TryClaim(task)) Background.Run(_rewards.GiveAndShow(task.Title, task.Reward, task.Title, place)); // else a new day has begun
            Refresh(book);
        }

        void Refresh(TaskBook book)
        {
            foreach (var row in _rows) row.Refresh(book);
        }
    }
}

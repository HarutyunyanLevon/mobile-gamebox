using System;
using Gamebox.Core;
using Gamebox.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Meta
{
    public class TaskRow : MonoBehaviour
    {
        [SerializeField] TMP_Text _title, _progress;
        [SerializeField] RectTransform _fill;
        [SerializeField] ItemView _reward; // copied for each item
        [SerializeField] Button _claim;
        [SerializeField] GameObject _claimed;

        TaskAsset _task;

        public Vector2 RewardPlace => Counters.PlaceOf((RectTransform)_claim.transform); // on the screen

        public void Setup(TaskAsset task, Action claim)
        {
            _task = task;
            _title.text = task.Title;
            foreach (var amount in task.Reward) Instantiate(_reward, _reward.transform.parent).Show(amount);
            _claim.Bind(claim);
        }

        public void Refresh(TaskBook book)
        {
            _progress.SetText("{0} / {1}", (float)book.Progress(_task), (float)_task.Target);
            _fill.gameObject.SetActive(book.Progress(_task) > 0);
            _fill.anchorMax = new Vector2((float)book.Progress(_task) / _task.Target, 1);
            _claim.gameObject.SetActive(book.CanClaim(_task));
            _claimed.SetActive(book.IsClaimed(_task));
        }
    }
}

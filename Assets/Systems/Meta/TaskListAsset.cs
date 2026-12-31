using System;
using UnityEngine;

namespace Gamebox.Meta
{
    [CreateAssetMenu(menuName = "Gamebox/Task list")]
    public class TaskListAsset : ScriptableObject
    {
        public string Id; // in saves: never change it
        public string Title;
        [Tooltip("{0} = the task that is done")] public string Done;
        public TaskAsset[] Tasks = Array.Empty<TaskAsset>();
        [Min(0)] public int PerDay; // this many of them, new ones every day; 0 = all, forever
    }
}

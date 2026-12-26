using UnityEngine;

namespace Gamebox.Meta
{
    [CreateAssetMenu(menuName = "Gamebox/Meta")]
    public class MetaAsset : ScriptableObject
    {
        public TaskListAsset Quests, Achievements;
    }
}

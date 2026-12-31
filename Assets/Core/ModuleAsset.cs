using UnityEngine;

namespace Gamebox.Core
{
    // A game or event on the hub. The hub makes its tiles from these, so a new module never changes the hub.
    [CreateAssetMenu(menuName = "Gamebox/Module")]
    public class ModuleAsset : ScriptableObject
    {
        public string Id;
        public string Title;
        public Sprite Icon;
        [Tooltip("The line on its tile. {0} = done, {1} = of how many")] public string Progress;
        public string Scene; // its Addressables address; empty = coming soon
    }
}

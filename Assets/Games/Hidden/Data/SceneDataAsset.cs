using Gamebox.Hidden.Rules;
using UnityEngine;

namespace Gamebox.Hidden
{
    // What lies where in a scene, without its pictures: the station needs it for every scene. SceneImport writes it.
    public class SceneDataAsset : ScriptableObject
    {
        public SceneData Data = new();
    }
}

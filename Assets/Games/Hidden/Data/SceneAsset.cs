using UnityEngine;

namespace Gamebox.Hidden
{
    // The pictures of a scene, in the order of its SceneData. Many MB, so only by AssetReference. SceneImport writes it.
    public class SceneAsset : ScriptableObject
    {
        public const float PixelsPerUnit = 100;

        public Sprite[] Layers; // one for each layer
        public Sprite[] Cards; // one for each thing, for the list
    }
}

using System;
using Gamebox.Economy;
using Gamebox.Hidden.Rules;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Gamebox.Hidden
{
    // Everything the lost property office is set up with.
    [CreateAssetMenu(menuName = "Gamebox/Hidden/Game")]
    public class HiddenAsset : ScriptableObject
    {
        // A scene on the station screen. One without data is closed for repairs.
        [Serializable]
        public class Place
        {
            public string Title;
            public Sprite Picture;
            public SceneDataAsset Data;
            public AssetReferenceT<SceneAsset> Pictures;
            public string[] Repairs = Array.Empty<string>(); // their names, in the order of the scene's repairs
        }

        public HiddenConfigAsset Config;
        public HiddenLookAsset Look;
        public HiddenSoundsAsset Sounds;
        public HiddenWordsAsset Words;
        public ItemAsset Coins;
        public Place[] Places = Array.Empty<Place>();

        public SceneData[] Scenes => Array.ConvertAll(Array.FindAll(Places, p => p.Data != null), p => p.Data.Data);
        public Place PlaceOf(string scene) => Array.Find(Places, p => p.Data != null && p.Data.Data.name == scene) ?? throw new InvalidOperationException($"{name} has no scene '{scene}'");
    }
}

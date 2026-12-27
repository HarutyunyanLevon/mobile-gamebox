using System.Threading.Tasks;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Gamebox.Hidden
{
    // Holds the pictures of one scene, never of two.
    public class SceneLoader
    {
        AsyncOperationHandle<SceneAsset> _handle;
        object _key;

        // Whoever shows the scene before must have let its pictures go.
        public Task<SceneAsset> Load(AssetReferenceT<SceneAsset> pictures)
        {
            if (Equals(_key, pictures.RuntimeKey)) return _handle.Task;
            Release();
            _key = pictures.RuntimeKey;
            _handle = Addressables.LoadAssetAsync<SceneAsset>(_key);
            return _handle.Task;
        }

        public bool Holds(AssetReferenceT<SceneAsset> pictures) => Equals(_key, pictures.RuntimeKey);

        public void Release()
        {
            if (_handle.IsValid()) _handle.Release();
            _key = null;
        }
    }
}

using System;
using Gamebox.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using VContainer;

namespace Gamebox.Hub
{
    // The only scene in the build itself: loads the shared systems, then the hub. All the rest is Addressables, so nothing is there twice.
    public class Boot : MonoBehaviour
    {
        [SerializeField] AssetReferenceGameObject _root;

        async void Start()
        {
            try
            {
                var prefab = await _root.LoadAssetAsync().Task;
                var root = Instantiate(prefab).GetComponent<RootScope>();
                DontDestroyOnLoad(root.gameObject);
                await root.Container.Resolve<Scenes>().OpenHub();
            }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}

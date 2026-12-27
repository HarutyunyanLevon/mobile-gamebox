using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Gamebox.UI
{
    // Hands the shared systems to what is in the hub's or a game's scene.
    public class SceneScope : LifetimeScope
    {
        [SerializeField] GameObject[] _roots;

        protected override void Configure(IContainerBuilder builder) => builder.RegisterBuildCallback(resolver =>
        {
            foreach (var root in _roots) resolver.InjectGameObject(root);
        });
    }
}

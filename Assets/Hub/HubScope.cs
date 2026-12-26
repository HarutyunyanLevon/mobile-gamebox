using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Gamebox.Hub
{
    // Hands the shared systems to what is in the hub scene.
    public class HubScope : LifetimeScope
    {
        [SerializeField] GameObject _canvas;

        protected override void Configure(IContainerBuilder builder) => builder.RegisterBuildCallback(r => r.InjectGameObject(_canvas));
    }
}

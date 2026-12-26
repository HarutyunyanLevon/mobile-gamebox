using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Gamebox.Match3
{
    // Hands the shared systems to what is in the match-3 scene.
    public class Match3Scope : LifetimeScope
    {
        [SerializeField] GameObject[] _roots;

        protected override void Configure(IContainerBuilder builder) => builder.RegisterBuildCallback(resolver =>
        {
            foreach (var root in _roots) resolver.InjectGameObject(root);
        });
    }
}

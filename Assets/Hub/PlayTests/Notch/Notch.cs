using System;
using UnityEngine;

namespace Gamebox.PlayTests
{
    // A phone with a camera hole, for tests: Screen.safeArea ends below it until this is disposed.
    // Unity's device simulator does the same, but its class is internal. Only an assembly with this one's name may use it.
    public sealed class Notch : IDisposable
    {
        sealed class Phone : ScreenShimBase
        {
            public float Top; // part of the screen's height
            public override Rect safeArea => new(0, 0, Screen.width, Screen.height * (1 - Top));
        }

        readonly Phone _phone;

        public Notch(float top) => ShimManager.UseShim(_phone = new Phone { Top = top });
        public void Dispose() => ShimManager.RemoveShim(_phone);
    }
}

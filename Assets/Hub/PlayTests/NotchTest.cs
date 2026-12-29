using System.Collections;
using System.Linq;
using Gamebox.Hidden;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    public partial class WholeAppTest
    {
        const float CameraHole = 130f / 2400; // of an emulated phone, 1080 x 2400

        // Nothing to tap or to read lies under the camera hole of a tall phone, and a toast waits while it would cover the bar of a visit.
        [UnityTest, Timeout(120000)]
        public IEnumerator TheLostPropertyOfficeKeepsClearOfANotch()
        {
            var (w, h) = (Screen.width, Screen.height);
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1080, 2400, "Test");
            yield return Until(() => Screen.width == 1080 && Screen.height == 2400, "a tall window");
            using (new Notch(CameraHole))
            {
                yield return OpenOffice();
                AllClear("the station");
                Screenshots.Take("notch-station", 1080, 2400);
                yield return null;
                yield return Press("Start");
                yield return new WaitForSecondsRealtime(2 * Settle);
                AllClear("a visit");
                var toasts = Get<Toasts>(_office, "_toasts");
                var toast = Get<RectTransform>(toasts, "_toast");
                toasts.Show("Quest done");
                yield return new WaitForSecondsRealtime(1);
                Assert.False(toast.gameObject.activeInHierarchy, "it waits");
                Screenshots.Take("notch-visit", 1080, 2400);
                yield return null;
                yield return Press("Pause");
                AllClear("the pause");
                Screenshots.Take("notch-pause", 1080, 2400);
                yield return null;
                yield return Press("Pause leave");
                yield return Until(() => toast.gameObject.activeInHierarchy && Corners(toast)[1].y < Screen.safeArea.yMax, "the toast at the station");
                yield return Press("Start");
                _lost.FinishNow();
                yield return Until(() => Find("Main"), "the result");
                yield return new WaitForSecondsRealtime(4 * Settle);
                AllClear("the result");
                Screenshots.Take("notch-result", 1080, 2400);
                yield return null;
            }
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)w, (uint)h, "Test");
            yield return null;

            static Vector3[] Corners(RectTransform rect) // from below on the left, clockwise; an overlay canvas has pixels
            {
                var corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                return corners;
            }

            static void AllClear(string where)
            {
                Assert.Less(Screen.safeArea.yMax, Screen.height, "the test's camera hole");
                var things = Object.FindObjectsByType<Button>().Select(b => (RectTransform)b.transform).Where(t => t.anchorMin == t.anchorMax) // not a whole screen that takes taps
                    .Concat(Object.FindObjectsByType<ScenePointer>().Select(p => p.rectTransform)).ToArray();
                Assert.IsNotEmpty(things);
                foreach (var t in things) Assert.LessOrEqual(Corners(t)[1].y, Screen.safeArea.yMax + 1, $"{t.name} in {where}");
            }
        }
    }
}

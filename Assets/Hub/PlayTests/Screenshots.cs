using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.PlayTests
{
    // Pictures of the whole screen that also work in batch mode, where ScreenCapture gives nothing. They land in Logs/shots.
    public static class Screenshots
    {
        static readonly string Folder = Path.GetFullPath("Logs/shots");

        public static void Take(string name, int width = 1080, int height = 1920, RenderTexture over = null)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return; // -nographics
            Directory.CreateDirectory(Folder);
            var camera = Camera.main;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            camera.SendMessage("Update", SendMessageOptions.DontRequireReceiver); // FitCamera

            // A camera's picture has no overlay canvases, so they go in front of it for the shot.
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude).Where(c => c.isRootCanvas).ToArray();
            foreach (var canvas in canvases)
            {
                (canvas.renderMode, canvas.worldCamera, canvas.planeDistance) = (RenderMode.ScreenSpaceCamera, camera, 5);
                canvas.sortingOrder += Above;
                canvas.GetComponent<CanvasScaler>().SendMessage("Handle");
            }
            Canvas.ForceUpdateCanvases();
            foreach (var layout in canvases.SelectMany(c => c.GetComponentsInChildren<LayoutGroup>())) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)layout.transform);
            Canvas.ForceUpdateCanvases();
            camera.Render();
            if (over != null) Lay(over, target);

            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(Folder, $"{name}.png"), picture.EncodeToPNG());

            RenderTexture.active = null;
            camera.targetTexture = null;
            camera.ResetAspect();
            foreach (var canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder -= Above;
            }
            Object.Destroy(picture);
            Object.Destroy(target);
        }

        // UI Toolkit draws into its own texture.
        static void Lay(RenderTexture over, RenderTexture target)
        {
            RenderTexture.active = target;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, target.width, target.height, 0);
            Graphics.DrawTexture(new Rect(0, 0, target.width, target.height), over);
            GL.PopMatrix();
        }

        const int Above = 5000; // over every sprite
    }
}

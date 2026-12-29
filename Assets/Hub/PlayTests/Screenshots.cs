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
            var picture = Draw(width, height, over);
            Save(name, picture);
            Object.Destroy(picture);
        }

        public static void Save(string name, Texture2D picture)
        {
            string path = Path.Combine(Folder, $"{name}.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, picture.EncodeToPNG());
        }

        // The caller destroys it.
        public static Texture2D Draw(int width, int height, RenderTexture over = null)
        {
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
            // A list ends elsewhere on another screen, and the route shows only the streets in view.
            var lists = Object.FindObjectsByType<ScrollRect>(FindObjectsInactive.Exclude).Select(s => (Scroll: s, At: s.content.anchoredPosition)).ToArray();
            foreach (var (scroll, _) in lists) scroll.SendMessage("LateUpdate");
            foreach (var route in Object.FindObjectsByType<Tiles.RouteView>()) route.SendMessage("LateUpdate");
            // A level of the tile game places its bar, pile and bag by the size of the screen, else only in its next Update.
            foreach (var level in Object.FindObjectsByType<Tiles.LevelView>())
            {
                level.SendMessage("Fit");
                level.SendMessage("Draw");
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            if (over != null) Lay(over, target);

            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);

            RenderTexture.active = null;
            camera.targetTexture = null;
            camera.ResetAspect();
            foreach (var (scroll, at) in lists) scroll.content.anchoredPosition = at;
            foreach (var canvas in canvases)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder -= Above;
            }
            Object.Destroy(target);
            return picture;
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

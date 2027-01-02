using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    [Serializable]
    public class PictureStyle
    {
        public PictureRole Role;
        [Tooltip("Empty = a plain colour. An icon has its own")] public Sprite Sprite;
        public Color Color = Color.white;
        [Tooltip("Empty = the usual one")] public Material Material;
        public Image.Type Type = Image.Type.Sliced;
        [Tooltip("More = finer borders")] public float PixelsPerUnit = 1;
    }

    [Serializable]
    public class TextStyle
    {
        public TextRole Role;
        public TMP_FontAsset Font;
        [Tooltip("One of this font")] public Material Material;
        public Color Color = Color.white;
    }

    // How a window comes in.
    [Serializable]
    public class WindowMotion
    {
        [Tooltip("Seconds")] public float Time = 0.35f;
        [Tooltip("Where it comes from, in units of the canvas")] public Vector2 Offset;
        [Tooltip("Its size at the start. Not with less motion")] public float Scale = 1;
        [Tooltip("Degrees at the start. Not with less motion")] public float Tilt;
        public AnimationCurve Curve;
    }

    // One look of the whole app.
    [CreateAssetMenu(menuName = "Gamebox/Theme")]
    public class ThemeAsset : ScriptableObject
    {
        [Tooltip("In the save: never change it")] public string Id;
        public string Title;
        [Tooltip("In the settings")] public Sprite Preview;
        public AudioClip Click;
        public WindowMotion Motion;
        [Tooltip("The role Icon shows the white pictures, in its colour")] public bool WhiteIcons;
        [Tooltip("Laid over the picture of a button that cannot be pressed")] public Color Disabled;
        [Tooltip("The backdrop of the hub keeps its shape and loses what is too much. Off = a gradient, stretched")] public bool PictureBehind;
        public PictureStyle[] Pictures = Array.Empty<PictureStyle>();
        public TextStyle[] Texts = Array.Empty<TextStyle>();

        // Null if it is missing, which a test finds: whoever asks then stays as it is.
        public PictureStyle Find(PictureRole role)
        {
            foreach (var style in Pictures) if (style.Role == role) return style;
            return null;
        }

        public TextStyle Find(TextRole role)
        {
            foreach (var style in Texts) if (style.Role == role) return style;
            return null;
        }
    }
}

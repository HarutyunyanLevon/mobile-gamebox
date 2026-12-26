using System;
using UnityEngine;

namespace Gamebox.Meta
{
    [CreateAssetMenu(menuName = "Gamebox/Dialog")]
    public class DialogAsset : ScriptableObject
    {
        [Serializable]
        public class Line
        {
            public string Speaker;
            public Sprite Portrait;
            [TextArea] public string Text;
        }

        public string Id; // in saves: never change it
        public Line[] Lines = Array.Empty<Line>();
    }
}

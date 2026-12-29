using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gamebox.Tiles
{
    // An invisible graphic behind the buttons: tells of every finger the moment it comes down, also of several in one frame.
    public class TilePointer : Graphic, IPointerDownHandler
    {
        public event Action<Vector2> Pressed; // on the screen

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Pressed?.Invoke(e.position);
        }

        protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();
    }
}

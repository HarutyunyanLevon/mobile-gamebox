using Gamebox.Hidden.Rules;
using UnityEngine;

namespace Gamebox.Hidden
{
    // Puts the camera so that the play area shows what PanZoom says. It draws the whole screen; the bars cover the rest.
    [RequireComponent(typeof(Camera))]
    public class SceneCamera : MonoBehaviour
    {
        [SerializeField] RectTransform _canvas;
        [SerializeField] ScenePointer _play;

        Camera _camera;

        public Camera Camera => _camera != null ? _camera : _camera = GetComponent<Camera>();

        public void Fit(PanZoom view)
        {
            float unit = view.DpInWorld() / ScenePointer.UnitsPerDp;
            Vector2 play = _canvas.InverseTransformPoint(_play.transform.TransformPoint(_play.rectTransform.rect.center));
            var middle = view.Middle.ToWorld() - (Vector3)((play - _canvas.rect.center) * unit);
            Camera.orthographicSize = _canvas.rect.height / 2 * unit;
            transform.position = new Vector3(middle.x, middle.y, transform.position.z);
        }
    }
}

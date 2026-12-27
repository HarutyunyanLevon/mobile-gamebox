using Gamebox.Match3.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;

namespace Gamebox.Match3
{
    // One goal in the HUD: how many are left, or a check mark.
    public class GoalView : MonoBehaviour
    {
        [SerializeField] PieceIcon _icon;
        [SerializeField] TMP_Text _count;
        [SerializeField] GameObject _check;

        HudAsset _hud;
        int _left = -1;

        public bool IsOpen => _left != 0;
        public Vector2 Middle => _icon.transform.position;

        public void Setup(LookAsset look, HudAsset hud, PieceType type)
        {
            _hud = hud;
            _icon.Show(look, type, default); // alone: with a candy it reads as a goal for candies
            gameObject.SetActive(true);
        }

        public void Show(int left)
        {
            if (left == _left) return;
            if (_left >= 0) Tween.PunchScale(_count.transform.parent, Vector3.one * _hud.GoalPunch, _hud.GoalTime);
            _left = left;
            _count.SetText("{0}", left);
            _count.enabled = left > 0;
            _check.SetActive(left == 0);
        }
    }
}

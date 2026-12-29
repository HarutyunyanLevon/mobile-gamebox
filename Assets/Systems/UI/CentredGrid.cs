using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    // A grid with a fixed number of columns whose last row stands in the middle when it is not full.
    public class CentredGrid : GridLayoutGroup
    {
        public override void SetLayoutVertical()
        {
            base.SetLayoutVertical(); // places the cells along both axes
            int last = rectChildren.Count % constraintCount;
            if (rectChildren.Count < constraintCount) return; // a single row is centred by its alignment
            for (int i = rectChildren.Count - last; i < rectChildren.Count; i++)
                rectChildren[i].anchoredPosition += (constraintCount - last) * (cellSize.x + spacing.x) / 2 * Vector2.right;
        }
    }
}

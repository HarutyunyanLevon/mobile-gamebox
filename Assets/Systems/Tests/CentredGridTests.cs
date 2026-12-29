using System.Linq;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Tests
{
    public class CentredGridTests
    {
        // Two columns of 100 with 20 between them, in the middle of 400: the middles are at 140 and 260.
        [TestCase(1, new float[] { 200 })]
        [TestCase(2, new float[] { 140, 260 })]
        [TestCase(5, new float[] { 140, 260, 140, 260, 200 })]
        [TestCase(6, new float[] { 140, 260, 140, 260, 140, 260 })]
        public void ALastRowThatIsNotFullStandsInTheMiddle(int count, float[] expected)
        {
            var grid = new GameObject("Grid", typeof(RectTransform)).AddComponent<CentredGrid>();
            try
            {
                var rect = (RectTransform)grid.transform;
                rect.sizeDelta = new Vector2(400, 400);
                (grid.constraint, grid.constraintCount, grid.childAlignment) = (GridLayoutGroup.Constraint.FixedColumnCount, 2, TextAnchor.MiddleCenter);
                (grid.cellSize, grid.spacing) = (new Vector2(100, 80), new Vector2(20, 20));
                for (int i = 0; i < count; i++) new GameObject("Cell", typeof(RectTransform)).transform.SetParent(rect, false);
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect); // does not move them further
                CollectionAssert.AreEqual(expected, rect.Cast<RectTransform>().Select(c => c.anchoredPosition.x).ToArray());
            }
            finally { Object.DestroyImmediate(grid.gameObject); }
        }
    }
}

using Gamebox.Economy;
using Gamebox.Plain;
using TMPro;
using UnityEngine;

namespace Gamebox.Merge
{
    public class EnergyLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text _count, _next;

        const int Full = -1;

        int _shownCount = -1, _shownNext = -2; // nothing yet

        public void Refresh(Refill energy)
        {
            int count = energy.Count;
            if (count != _shownCount) _count.SetText("{0}", _shownCount = count);
            if (!energy.IsFull) LivesLabel.SetTime(_next, energy.Next, ref _shownNext);
            else if (_shownNext != Full)
            {
                _shownNext = Full;
                _next.SetText("Full");
            }
        }
    }
}

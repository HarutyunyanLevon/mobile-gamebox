using Gamebox.Economy;
using Gamebox.Plain;
using TMPro;
using UnityEngine;

namespace Gamebox.Merge
{
    public class EnergyLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text _count, _next;

        public void Refresh(Refill energy)
        {
            _count.SetText("{0}", energy.Count);
            if (energy.IsFull) _next.SetText("Full");
            else LivesLabel.SetTime(_next, energy.Next);
        }
    }
}

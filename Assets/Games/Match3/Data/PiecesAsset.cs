using System;
using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    [CreateAssetMenu(menuName = "Gamebox/Match3/Pieces")]
    public class PiecesAsset : ScriptableObject
    {
        public PieceType[] Types = Array.Empty<PieceType>();
    }
}

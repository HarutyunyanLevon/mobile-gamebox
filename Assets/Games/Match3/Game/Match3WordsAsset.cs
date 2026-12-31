using System;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // What the player reads in match-3.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Words")]
    public class Match3WordsAsset : ScriptableObject
    {
        [Header("Tutorials")]
        public string SwapHint;
        public string BonusHint, ComboHint;

        [Header("Leaving")]
        public Message Leave; // {0} = one of the next two
        public string LeaveLife, LeaveScore;
        public string PauseLife, PauseScore, ToLevels;

        [Header("Before a level")]
        public string BestScore; // {0} = the score
        public string Seconds, Moves; // {0} = how many
        [Header("Its goals. {0} = how many, {1} = the pieces")]
        public string NoGoals;
        public string All, Collect, Use, Clear, Pop, Break;
        [Tooltip("One for each piece")] public PieceName[] Names;

        [Header("In a level")]
        public string TimeLeft;
        public string MovesLeft;

        [Header("After a level")]
        public string Won;
        public string NoMoves, TimeUp, OutOfMoves;
        public string FirstWin, Reward; // the titles of the reward
        public string Score; // {0} = the score
        public string Continue; // {0} = one of the next two
        public string ExtraSeconds, ExtraMoves;
        public string Owned; // {0} = how many extras

        [Serializable]
        public struct PieceName
        {
            public string Id, One, Many;
        }
    }
}

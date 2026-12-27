using System;
using System.Collections.Generic;
using Gamebox.Economy;
using Gamebox.Match3.Rules;
using Gamebox.Meta;
using UnityEngine;

namespace Gamebox.Match3
{
    // Everything the match-3 game is set up with.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Game")]
    public class Match3Asset : ScriptableObject
    {
        [Serializable]
        public struct LimitRange
        {
            public int Min, Max, Step;
        }

        [Header("One for each separate thing, in Content/Config")]
        public GameAsset Game;
        public ScoreAsset Score;
        public BonusesAsset Bonuses;
        public CombosAsset Combos;
        public MovementAsset Movement;
        public DestructionAsset Destruction;
        public BlockersAsset Blockers;
        public ScreenAsset Screen;
        public ParticlesAsset Particles;
        public HintsAsset Hints;
        public FinaleAsset Finale;

        [Header("Content")]
        public PiecesAsset Pieces;
        public LevelAsset[] Levels;
        public LookAsset Look;
        public SoundsAsset Sounds;

        [Header("What the player can pick before a level")]
        public LimitRange Seconds = new() { Min = 30, Max = 180, Step = 10 };
        public LimitRange Moves = new() { Min = 10, Max = 60, Step = 5 };

        [Header("Economy")]
        public ItemAmount[] FirstWin; // for the first win of a level
        public ItemAmount[] Win; // for each later win, and for a game without goals
        public ItemAsset Hammer, Shuffle, Extra;
        public int ExtraSeconds = 15, ExtraMoves = 5;

        [Header("HUD")]
        public float HurrySeconds = 10, LastSeconds = 3;
        public int HurryMoves = 5;
        public Color HurryText = new Color32(255, 92, 100, 255);
        public Gradient Combo; // of its text, from x2 to the highest multiplier

        [Header("Story")]
        public DialogAsset Intro;
        public string SwapHint = "Swap two candies to line up 3 of the same colour";
        public string BonusHint = "Tap it, or swap it with a neighbour";
        public string ComboHint = "Swap two bonuses for a combo";

        // The parts are the assets' own, so a change in the Inspector works while playing.
        public GameConfig CreateConfig() => new()
        {
            Game = Game.Rules, Score = Score.Rules, Bonuses = Bonuses.Rules, Combos = Combos.Rules, Movement = Movement.Rules, Blockers = Blockers.Rules, Finale = Finale.Rules,
        };

        // Level.Create checks the data, so a mistake shows when the game opens.
        public Dictionary<string, PieceType> CreateTypes() => PieceTypes.Table(Pieces.Types);
    }
}

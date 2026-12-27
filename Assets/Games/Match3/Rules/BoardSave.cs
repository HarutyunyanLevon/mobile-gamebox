namespace Gamebox.Match3.Rules;

// A game in the middle, to come back to it and repeat what happened. Unity turns it into JSON, so it has public fields.
[Serializable]
public class BoardSave
{
    [Serializable]
    public class Entry
    {
        public int Row, Col, Color, Hp; // Color -1 = none
        public string Piece = "";
    }

    public string Level = "";
    public int Seed, Moves, MovesLeft, Score;
    public bool ByMoves;
    public float Time, TimeLeft;
    public Amount[] Goals = []; // how many are left
    public Entry[] Pieces = [];
}

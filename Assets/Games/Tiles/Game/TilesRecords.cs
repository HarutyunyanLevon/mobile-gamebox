using Gamebox.Meta;
using Gamebox.Tiles.Rules;

namespace Gamebox.Tiles
{
    // The career's stars and wins are in the progress that all games share. It tells the line for the hub too.
    public class TilesRecords : ILevelRecords
    {
        readonly Progress _progress;
        readonly TileLevelAsset[] _levels;

        public TilesRecords(Progress progress, TileLevelAsset[] levels)
        {
            (_progress, _levels) = (progress, levels);
            Tell();
        }

        string Id(int level) => _levels[level - 1].name;
        public int Stars(int level) => _progress.Stars(TilesScreen.Id, Id(level));
        public int Wins(int level) => _progress.Wins(TilesScreen.Id, Id(level));

        public void Add(int level, bool won, int score, int stars)
        {
            _progress.Record(TilesScreen.Id, Id(level), won ? Outcome.Won : Outcome.Lost, score, stars);
            Tell();
        }

        void Tell()
        {
            int won = 0;
            for (int level = 1; level <= _levels.Length; level++) if (Wins(level) > 0) won++;
            _progress.Tell(TilesScreen.Id, won, _levels.Length);
        }
    }
}

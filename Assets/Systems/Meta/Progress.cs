using System;
using System.Collections.Generic;
using Gamebox.Cheats;
using Gamebox.Core;

namespace Gamebox.Meta
{
    public enum Outcome { Played, Won, Lost } // Played = only the score counts

    // How far the player is in every game: a record for each level, and two numbers for the line on the hub's tile.
    public class Progress
    {
        [Serializable] class Level { public string Id; public int Best, Stars, Wins, Losses; }
        [Serializable] class Game { public string Id; public int Done, Of; public List<Level> Levels = new(); }
        [Serializable] class Data { public List<Game> Games = new(); }

        readonly SaveFile _save;
        readonly CheatList _cheats;
        readonly Data _data;

        public Progress(SaveFile save, CheatList cheats) => (_save, _cheats, _data) = (save, cheats, save.Part<Data>("progress"));

        public int Best(string game, string level) => Find(game, level)?.Best ?? 0;
        public int Stars(string game, string level) => Find(game, level)?.Stars ?? 0;
        public int Wins(string game, string level) => Find(game, level)?.Wins ?? 0;
        public int Losses(string game, string level) => Find(game, level)?.Losses ?? 0;
        public bool IsWon(string game, string level) => Wins(game, level) > 0;

        // True if the score is a new best.
        public bool Record(string game, string level, Outcome outcome, int score, int stars = 0)
        {
            var entry = Find(game, level);
            if (entry == null) GameOf(game).Levels.Add(entry = new Level { Id = level });
            bool best = score > entry.Best;
            (entry.Best, entry.Stars) = (Math.Max(score, entry.Best), Math.Max(stars, entry.Stars));
            if (outcome == Outcome.Won) entry.Wins++;
            if (outcome == Outcome.Lost) entry.Losses++;
            _save.Changed();
            _cheats.Note(CheatList.App, $"{game} {level} {outcome}, score {score}{(best ? ", the best" : "")}, {entry.Wins} won, {entry.Losses} lost");
            return best;
        }

        // For the line on the hub's tile: 5 of 14 levels, 3 of 8 repairs, or rank 4 (of nothing). Only what changes is saved.
        public void Tell(string game, int done, int of = 0)
        {
            var data = GameOf(game);
            if ((data.Done, data.Of) == (done, of)) return;
            (data.Done, data.Of) = (done, of);
            _save.Changed();
        }

        // Empty until the game has told something.
        public string LineOf(ModuleAsset module) => _data.Games.Find(g => g.Id == module.Id) is { } game && (game.Done > 0 || game.Of > 0) ? string.Format(module.Progress, game.Done, game.Of) : "";

        Game GameOf(string id)
        {
            var game = _data.Games.Find(g => g.Id == id);
            if (game == null) _data.Games.Add(game = new Game { Id = id });
            return game;
        }

        Level Find(string game, string level) => _data.Games.Find(g => g.Id == game)?.Levels.Find(l => l.Id == level);
    }
}

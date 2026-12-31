namespace Gamebox.Plain;

// The coins, which all games share. reason = a short text for the log, such as "level 5".
public interface IPurse
{
    int Coins { get; }
    void Add(int coins, string reason);
    bool TrySpend(int coins, string reason);
    bool TryTakeBack(int coins, string reason); // what was given by mistake: does not count as spent
}

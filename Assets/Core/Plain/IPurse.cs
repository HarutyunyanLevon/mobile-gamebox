namespace Gamebox.Plain;

// The coins, which all games share.
public interface IPurse
{
    int Coins { get; }
    void Add(int coins);
    bool TrySpend(int coins);
}

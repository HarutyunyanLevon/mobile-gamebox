namespace Gamebox.Merge.Rules;

// Orders ask only for what the player's generators can make, one order for each size.
public partial class MergeGame
{
    void NewOrders()
    {
        _state.Orders.Clear();
        for (int i = 0; i < _cfg.Orders.Length; i++)
        {
            _state.Orders.Add(new Order());
            NewOrder(i);
        }
    }

    IEnumerable<Piece> Owned => _state.Spots.Where(s => s is { Weeds: 0, Piece: not null }).Select(s => s.Piece!).Concat(_state.Bag).Concat(_state.Gifts);

    // The chains that can be made now, with or without energy.
    string[] Makeable(bool free) =>
        [.. _cfg.Generators.Where(g => g.Energy == 0 == free && Owned.Any(p => p.Kind == g.Id)).Select(g => g.Makes).Distinct()];

    void NewOrder(int slot)
    {
        var size = _cfg.Orders[slot];
        int most = Math.Max(size.MinTaps, size.MaxTaps + size.MoreTapsPerPart * _state.Parts);
        var order = new Order { Customer = NewCustomer(slot) };
        var chains = Makeable(free: false);
        if (chains.Length == 0) chains = Makeable(free: true);
        if (chains.Length == 0) chains = [_cfg.Generators[0].Makes]; // only a cheat can take all generators away
        bool pair = Chance(size.PairChance);

        if (size.AsksForDaily && _state.DailyDone != _day && DailyLevel > 0 && chains.Contains(_cfg.DailyChain) && !_state.Orders.Any(SellsDaily))
            order.Wants.Add(new Want { Kind = _cfg.DailyChain, Level = DailyLevel });
        else order.Wants.Add(Pick(chains, size.MinTaps, pair ? Math.Max(size.MinTaps, most * 2 / 3) : most));

        if (pair)
        {
            var second = size.FreeItems && Makeable(free: true) is { Length: > 0 } free ? free : chains;
            var want = Pick(second, 1, Math.Max(2, most / 3));
            if (!order.Wants.Any(w => w.Kind == want.Kind && w.Level == want.Level)) order.Wants.Add(want);
        }
        if (size.GiftEvery > 0 && (_state.BigServed + 1) % size.GiftEvery == 0)
        {
            var gifts = _cfg.Generators.Where(g => g.Energy > 0 && Owned.Any(p => p.Kind == g.Id)).ToArray();
            if (gifts.Length > 0) order.Gift = gifts[Roll(gifts.Length)].Id;
        }
        SetPrice(order);
        _state.Orders[slot] = order;
        Add(new OrderCame(slot, order));
    }

    void SetPrice(Order order)
    {
        foreach (var w in order.Wants) w.Daily = IsDaily(w.Kind, w.Level);
        order.Coins = order.Wants.Sum(w => _cfg.WorthOf(w.Level) * (w.Daily ? _cfg.DailyBonus : 1));
    }

    // Not the flower of another day, whose order is still open.
    bool SellsDaily(Order order) => order.Wants.Any(w => w.Daily && IsDaily(w.Kind, w.Level));

    // Nobody waits twice at the counter.
    string NewCustomer(int slot)
    {
        var away = _cfg.Customers.Where(c => !_state.Orders.Where((o, i) => i != slot && o.ComesAt == 0).Any(o => o.Customer == c)).ToArray();
        return away.Length > 0 ? away[Roll(away.Length)] : _cfg.Customers[Roll(_cfg.Customers.Length)];
    }

    // An item that takes at least and at most so many taps, or the nearest that the chain has.
    Want Pick(string[] chains, int least, int most)
    {
        string kind = chains[Roll(chains.Length)];
        var fitting = Enumerable.Range(1, _cfg.LevelsOf(kind)).Where(l => MergeConfig.TapsFor(l) >= least && MergeConfig.TapsFor(l) <= most).ToArray();
        int level = fitting.Length > 0 ? fitting[Roll(fitting.Length)] : Enumerable.Range(1, _cfg.LevelsOf(kind)).Last(l => l == 1 || MergeConfig.TapsFor(l) <= most);
        return new Want { Kind = kind, Level = level };
    }

    // A cell for each item of the order, null where it is still missing.
    public Cell?[] FindFor(Order order)
    {
        var found = new Cell?[order.Wants.Count];
        foreach (var c in Cells)
        {
            if (this[c] is not { IsBubble: false } p) continue;
            for (int i = 0; i < found.Length; i++)
                if (found[i] == null && p.Is(order.Wants[i].Kind, order.Wants[i].Level)) { found[i] = c; break; }
        }
        return found;
    }

    public bool CanServe(int slot) => _state.Orders[slot] is { ComesAt: 0 } order && FindFor(order).All(c => c != null);

    public bool Serve(int slot)
    {
        if (!CanServe(slot)) return false;
        var cells = FindFor(_state.Orders[slot]).Select(c => c!.Value).ToArray();
        foreach (var c in cells) At(c).Piece = null;
        Finish(slot, cells);
        return true;
    }

    void Finish(int slot, Cell[] cells)
    {
        var order = _state.Orders[slot];
        _purse.Add(order.Coins, "an order");
        int customer = Array.IndexOf(_cfg.Customers, order.Customer);
        if (customer >= 0) _state.Served[customer]++;
        if (SellsDaily(order)) _state.DailyDone = _day;
        if (_cfg.Orders[slot].GiftEvery > 0) _state.BigServed++;
        _state.Orders[slot] = new Order { ComesAt = NoPause ? Now : Now + Seconds(_cfg.OrderPause) };
        Add(new Served(slot, order, cells, order.Coins));
        if (order.Gift != "") Give(order.Gift);
    }
}

# Tuning

| What | Where | Now |
|---|---|---|
| Match-3 rules: speeds, bomb size, points, multiplier, steps per second | `Games/Match3/Content/Config.asset` | as in the original |
| Pieces and what they do | `Games/Match3/Content/Pieces.asset` | 16 types |
| Levels and goals | `Games/Match3/Content/Levels/` | tuned in the original for 60 s / 30 moves |
| Time and moves the player can pick | `Games/Match3/Content/Match3.asset` | 30–180 s, 10–60 moves |
| When the hint shows a possible move | same, `HintAfter` | 5 s without a swap, 0 = never |
| How the hint moves | `Games/Match3/Content/Look.asset`, `Hint…` | leans 0.16 cells, twice in 0.7 s, then rests 0.9 s |
| Win rewards | same | first win 50 coins and a hammer, later wins 20 coins |
| Extra | same | +15 s or +5 moves |
| Flower shop: chains, generators, orders, prices, energy, bubbles, start board | `Games/Merge/Content/Config.asset` | 100 energy, 1 back every 2 min, 300 at the start |
| Taps and rests of seed bag, watering can and ribbon box, by level | same, `Generators` | 60 / 70 / 85 / 105 taps, then 120 / 96 / 72 / 48 s of rest: the only bag at the start must last until the second one comes |
| Shop parts and what they bring | same, `Parts` | 240, 90, 180, 280, 380, 480, 580, 730 coins, 2960 together: the second part brings the watering can, so it is cheap |
| When the shop shows a possible merge | `Games/Merge/Content/Merge.asset`, `HintAfter` | 5 s |
| Customers and their talks | same | after 2 and 8 orders |
| Start items, lives | `Systems/Economy/Content/Economy.asset` | 200 coins, 3 hammers, 3 shuffles, 2 extras; 5 lives, 20 min each |
| Prices | `Systems/Economy/Content/` | hammer 40, shuffle 30, extra 60, life 50 |
| How long after a change the game is saved | `Hub/Root.prefab`, `SaveWriter` | 10 s; 1 s when coins or other items change (`ChangedUrgently`) |
| Quests and achievements | `Systems/Meta/Content/` | 3 of 8 quests a day, 11 achievements |

The economy numbers are first guesses: nobody has played with them yet.

The flower shop is tuned with two players who visit three times a day. The robot repairs the first part within a minute and all eight after about 2.2 days and 53 minutes of play. A lazy player, who does something every 2 to 4 seconds and misses half of the merges, repairs the second part after about 6 minutes and all eight after about 7.5 days. In the first 10 minutes he waits 0.1 minutes on average; 7% of such players wait more than one. `ContentTests` fails if the robot or the first 10 minutes drift too far.

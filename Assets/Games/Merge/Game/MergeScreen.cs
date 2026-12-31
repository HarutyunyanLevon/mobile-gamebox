using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Merge.Rules;
using Gamebox.Meta;
using Gamebox.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Merge
{
    // The flower shop's scene: the board and everything around it. Each frame it reads the input, then what happened, and shows it.
    public partial class MergeScreen : MonoBehaviour
    {
        const string SaveId = "merge", TapLesson = "merge.tap", MergeLesson = "merge.merge", ServeLesson = "merge.serve", ShopLesson = "merge.shop";
        const float LongestFrame = 0.1f; // seconds

        [SerializeField] MergeAsset _asset;
        [SerializeField] Camera _camera;
        [SerializeField] MergeBoardView _board;
        [SerializeField] OrderCard[] _orders; // one for each order size
        [SerializeField] InfoBar _info;
        [SerializeField] BagBar _bagBar;
        [SerializeField] ShopView _shop;
        [SerializeField] Flights _flights;
        [SerializeField] Button _home, _shopButton, _double, _bag, _giftButton, _book, _buyEnergy, _settings;
        [SerializeField] GameObject _doubleOn, _shopReady;
        [SerializeField] RectTransform _shopFill;
        [SerializeField] TMP_Text _bagCount, _giftCount;
        [SerializeField] Transform _coinsIcon;
        [SerializeField] float _dragStart = 0.3f; // cells
        [SerializeField] float _itemSize = 130, _coinSize = 64;
        [SerializeField] int _mostCoins = 8; // in one flight

        Windows _windows;
        Scenes _scenes;
        SoundPlayer _sounds;
        Haptics _haptics;
        Signals _signals;
        Inventory _inventory;
        Refills _refills;
        Rewards _rewards;
        Progress _progress;
        Story _story;
        CheatList _cheats;
        SaveFile _save;
        Clock _clock;

        MergeWordsAsset Words => _asset.Words;
        MergeState _state;
        MergeGame _game;
        Cell?[][] _found; // for each order the items it can take
        Piece _selected;
        Cell? _pressed;
        Vector2 _pressedAt;
        (Refusal Why, Cell? Cell, int Coins)? _refused; // why the last tap did nothing, and the coins there were
        int _shownWait; // seconds, or minus the taps that are left
        float _idleFor;
        (Cell A, Cell B)? _hint;
        (string Lesson, Vector2 From, Vector2 To) _lesson; // the shown one
        string _lessonText; // for the info bar
        bool _stale; // something changed that the screen does not show yet
        bool _busy; // a story is told

        // For MergeScreen.Cheats.cs, which a release build has not.
        partial void AddCheats();
        partial void RemoveCheats();
        partial void CheatsStarted();
        partial void CheatsFrame(ref bool taken); // taken = the pointer is not for playing
        partial void CheatsRead(); // the events, before they are cleared
        partial void CheatsBack(ref bool taken); // Escape or back was for them

        [Inject]
        public void Construct(Windows windows, Scenes scenes, SoundPlayer sounds, Haptics haptics, Signals signals, Inventory inventory, Refills refills,
            Rewards rewards, Progress progress, Story story, CheatList cheats, SaveFile save, Clock clock)
        {
            (_windows, _scenes, _sounds, _haptics, _signals, _inventory) = (windows, scenes, sounds, haptics, signals, inventory);
            (_refills, _rewards, _progress, _story, _cheats, _save, _clock) = (refills, rewards, progress, story, cheats, save, clock);
            _asset.Config.Config.Validate();
            _state = save.Part<MergeState>(SaveId);

            for (int i = 0; i < _orders.Length; i++)
            {
                int slot = i;
                _orders[i].Setup(() => TapOrder(slot));
            }
            _bagBar.Setup(_asset.Config.Config.MaxBagSlots, TakeFromBag, () => _game.GrowBag());
            _shop.Setup(_asset, () => Background.Run(Restore()), () => _shop.SetOpen(false));
            _home.Bind(() => { if (!windows.AnyOpen) Background.Run(scenes.OpenHub()); });
            _shopButton.Bind(() => _shop.SetOpen(true));
            _double.Bind(() => { _game.Double = !_game.Double; _stale = true; });
            _bag.Bind(() => ShowBag(!_bagBar.gameObject.activeSelf));
            _giftButton.Bind(() => _game.PlaceGift());
            _book.Bind(() => Background.Run(windows.Show<BookWindow>(w => w.Setup(_game, _asset.Look))));
            _settings.Bind(() => { if (CanPlay) Background.Run(windows.Show<SettingsWindow>()); });
            _buyEnergy.Bind(() => Background.Run(AskForEnergy()));
            inventory.Changed += CoinsChanged;
            windows.BackPressed += Back;
            SetTales();
            AddCheats();
            Begin();
            Background.Run(TellTheLatest());
        }

        // For the cheats: all that the shop can tell.
        void SetTales()
        {
            var tales = new List<Story.Tale> { new(_asset.Intro), new(TapLesson, Words.TapHint), new(MergeLesson, Words.MergeHint), new(ServeLesson, Words.ServeHint), new(ShopLesson, Words.ShopHint) };
            foreach (var talk in _asset.PartTalks) tales.Add(new(talk));
            foreach (var customer in _asset.Customers)
                foreach (var talk in customer.Talks) tales.Add(new(talk.Dialog));
            _story.SetTales(tales.ToArray());
        }

        // seed is only for a new shop.
        void Begin(uint? seed = null)
        {
            _game = new MergeGame(_asset.Config.Config, _state, new Purse(_inventory, _asset.Coins), _refills.Of(_asset.Energy), () => _clock.UtcNow, () => _clock.Today, seed ?? (uint)UnityEngine.Random.Range(1, int.MaxValue), _save.Changed);
            _found = new Cell?[_game.Orders.Count][];
            (_selected, _pressed, _refused, _hint, _idleFor, _stale) = (null, null, null, null, 0, true);
            _board.Show(_game);
            _shop.Show(_game);
            ShowBag(false);
            CheatsStarted();
            _game.Events.Clear(); // the first orders are simply there
            TellProgress();
        }

        void TellProgress() => _progress.Tell(SaveId, _game.Restored, _game.Config.Parts.Length); // for the hub

        // Closes what is open over the board, or else goes to the hub.
        void Back()
        {
            if (_busy || _scenes.IsBusy) return;
            bool taken = false;
            CheatsBack(ref taken);
            if (taken) return;
            if (_shop.IsOpen) _shop.SetOpen(false);
            else if (_bagBar.gameObject.activeSelf) ShowBag(false);
            else Background.Run(_scenes.OpenHub());
        }

        void CoinsChanged(ItemAsset _) => _stale = true;

        void Update()
        {
            if (_game == null) return;
            float dt = Mathf.Min(Time.deltaTime, LongestFrame);
            bool taken = false;
            CheatsFrame(ref taken);
            _game.Tick();
            if (!taken) ReadInput();
            ReadEvents();
            if (_stale) Refresh();
            for (int i = 0; i < _orders.Length; i++) _orders[i].Tick(_game.ComesIn(_game.Orders[i]));
            ShowWaits();
            ShowHint(dt);
            Teach();
            _board.Step(dt);
            _board.Draw();
        }

        bool CanPlay => !_windows.AnyOpen && !_shop.IsOpen && !_busy && !_scenes.IsBusy;

        // A tap on a generator makes an item; other pieces are selected. A drag moves a piece, or puts it into the bag.
        void ReadInput()
        {
            if (Pointer.current is not { } pointer) return;
            var screen = pointer.position.ReadValue();
            Vector2 world = _camera.ScreenToWorldPoint(screen);
            if (pointer.press.wasPressedThisFrame && CanPlay)
            {
                _idleFor = 0;
                _pressed = EventSystem.current.IsPointerOverGameObject() ? null : _board.CellAt(world);
                _pressedAt = _board.PlaceOf(world);
                if (_pressed is { } cell && _game[cell] == null) { _pressed = null; Select(null); }
            }
            if (_pressed is not { } from) return;
            if (!CanPlay || _game[from] is not { } piece) { LetGo(); return; }

            var place = _board.PlaceOf(world);
            if (_board.Held == null && !piece.IsBubble && Vector2.Distance(place, _pressedAt) >= _dragStart)
            {
                _board.Held = piece;
                Select(piece);
                _sounds.Play(_asset.Sounds.Take);
            }
            _board.HeldAt = place;
            if (pointer.press.isPressed) return; // also a quick swipe ends below, in the frame of its release

            bool dragged = _board.Held != null;
            LetGo();
            if (!dragged) TapPiece(from, piece);
            else if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_bag.transform, screen)) _game.ToBag(from);
            else if (_board.CellAt(world) is { } to) _game.Drop(from, to);
        }

        void LetGo()
        {
            _board.Release();
            _pressed = null;
        }

        void TapPiece(Cell cell, Piece piece)
        {
            Select(piece);
            if (!piece.IsBubble && _game.IsGenerator(piece)) _game.Tap(cell);
            else _sounds.Play(_asset.Sounds.Take);
        }

        void Select(Piece piece)
        {
            (_selected, _refused, _shownWait) = (piece, null, int.MinValue);
            if (piece != null) ShowBag(false);
            _stale = true;
        }

        void ShowBag(bool shown)
        {
            _bagBar.gameObject.SetActive(shown);
            _info.gameObject.SetActive(!shown);
        }

        void TakeFromBag(int index) => _game.FromBag(index, new Cell(_game.Config.Rows - 1, _game.Config.Columns / 2));

        void TapOrder(int slot)
        {
            if (!CanPlay || _game.Orders[slot].ComesAt > 0) return;
            _idleFor = 0;
            if (_game.Serve(slot)) return;
            _sounds.Play(_asset.Sounds.Refuse);
            _orders[slot].Refuse(_found[slot]);
        }

        void ReadEvents()
        {
            if (_game.Events.Count == 0) return;
            for (int i = 0; i < _game.Events.Count; i++) // telling the signals may add coins, never events
            {
                var e = _game.Events[i];
                _board.Read(e);
                _sounds.Play(_asset.Sounds.Of(e));
                Read(e);
            }
            CheatsRead();
            _game.Events.Clear();
            _board.EndEvents();
            _stale = true;
        }

        void Read(MergeEvent e)
        {
            switch (e)
            {
                case Made: _story.MarkSeen(TapLesson); _refused = null; break;
                case Merged m:
                    _story.MarkSeen(MergeLesson);
                    _refused = null;
                    _signals.Send(SignalKind.ItemMerged, m.Piece.Kind);
                    _haptics.Play(m.Piece.Level >= _game.Config.BubbleFrom ? Haptic.Click : Haptic.Tick);
                    _selected = m.Piece;
                    break;
                case Served s:
                    _story.MarkSeen(ServeLesson);
                    _signals.Send(SignalKind.OrderServed, s.Order.Customer);
                    _haptics.Play(Haptic.Heavy);
                    var card = _orders[s.Slot];
                    for (int i = 0; i < s.Cells.Count; i++)
                        _flights.Fly(_asset.Look.SpriteOf(s.Order.Wants[i].Kind, s.Order.Wants[i].Level), ScreenOf(s.Cells[i]), card.PlaceOf(i), _itemSize);
                    FlyCoins(s.Coins, card.Coins);
                    Background.Run(TalkTo(s.Order.Customer));
                    break;
                case Sold s: FlyCoins(s.Coins, ScreenOf(s.Cell)); _selected = null; break;
                case BubbleGone b: FlyCoins(b.Coins, ScreenOf(b.Cell)); break;
                case PutInBag b: _flights.Fly(_asset.Look.SpriteOf(b.Piece.Kind, b.Piece.Level), ScreenOf(b.Cell), _bag.transform.position, _itemSize); break;
                case PartRestored p: _signals.Send(SignalKind.PartRestored, p.Part.Id); TellProgress(); break;
                case Refused { Why: Refusal.NoEnergy }: Background.Run(AskForEnergy()); break;
                case Refused { Why: Refusal.Resting }: break; // the info bar counts down
                case Refused r:
                    _refused = (r.Why, r.Cell, _game.Coins);
                    ShowBag(false); // the reason is in the info bar below it
                    break;
                case Moved or Swapped or BagGrew or TakenFromBag: _refused = null; break;
            }
        }

        string TextOf(Refusal why) => why switch
        {
            Refusal.NoRoom => Words.NoRoom,
            Refusal.Weeds => Words.Weeds,
            Refusal.BagFull => Words.BagFull,
            Refusal.NoCoins => Words.NoCoins,
            _ => null,
        };

        // Null once the reason is gone.
        string RefusalText => _refused is var (why, cell, coins) && why switch
        {
            Refusal.NoRoom => _game.FreeCells == 0,
            Refusal.Weeds => cell is { } c && _game.WeedsAt(c) > 0,
            Refusal.BagFull => _game.Bag.Count >= _game.BagSlots,
            Refusal.NoCoins => _game.Coins <= coins,
            _ => false,
        } ? TextOf(why) : null;

        Vector2 ScreenOf(Cell cell) => _camera.WorldToScreenPoint(_board.WorldOf(cell));
        void FlyCoins(int coins, Vector2 from) { if (coins > 0) _flights.Shower(_asset.Coins.Icon, Mathf.Min(coins, _mostCoins), from, _coinsIcon.position, _coinSize); }

        // What only changes with an event, a coin or a selection.
        void Refresh()
        {
            (_stale, _shownWait, _hint) = (false, int.MinValue, null); // an order may need the shown pair now
            if (RefusalText == null) _refused = null;
            _board.Wanted.Clear();
            for (int i = 0; i < _orders.Length; i++)
            {
                _found[i] = _game.FindFor(_game.Orders[i]);
                foreach (var cell in _found[i]) if (cell is { } c) _board.Wanted.Add(c);
                _orders[i].Show(_game.Orders[i], _found[i], _asset);
            }
            if (_selected != null && _game.Find(_selected) == null) _selected = null;
            _board.Selected = _selected;
            ShowSelected();
            _bagBar.Refresh(_game, _asset.Look);
            _bagCount.SetText("{0}/{1}", (float)_game.Bag.Count, _game.BagSlots);
            _giftButton.gameObject.SetActive(_game.Gifts.Count > 0);
            _giftCount.SetText("{0}", _game.Gifts.Count);
            _doubleOn.SetActive(_game.Double);
            var part = _game.NextPart;
            _shopFill.anchorMax = new Vector2(part == null ? 1 : Mathf.Clamp01((float)_game.Coins / part.Price), 1);
            _shopReady.SetActive(part != null && _game.Coins >= part.Price);
            if (_shop.IsOpen) _shop.Refresh();
        }

        void ShowSelected()
        {
            var cfg = _game.Config;
            string refusal = RefusalText;
            if (refusal == null && _lessonText != null) { _info.Say(_lessonText); return; }
            if (_selected is not { } p)
            {
                string today = _game.DailyLevel > 0 ? string.Format(Words.DailyPays, cfg.TitleOf(cfg.DailyChain, _game.DailyLevel)) : "";
                _info.Show(_game.DailyLevel > 0 ? _asset.Look.SpriteOf(cfg.DailyChain, _game.DailyLevel) : null, Words.Daily, refusal ?? today);
                if (_game.LastSold is { } sold) _info.Offer(Words.UndoSale, -_game.SalePrice(sold), () => _game.Unsell());
                return;
            }
            string title = cfg.TitleOf(p.Kind, p.Level), kind = p.Kind;
            if (_game.IsGenerator(p))
            {
                if (cfg.LevelsOf(kind) > 1) title = string.Format(Words.GeneratorLevel, title, p.Level);
                _info.Show(_asset.Look.SpriteOf(kind, p.Level), title, refusal);
                return;
            }
            string next = p.Level < cfg.LevelsOf(kind) ? string.Format(Words.MergeToGet, cfg.TitleOf(kind, p.Level + 1)) : Words.BestOfKind;
            _info.Show(_asset.Look.SpriteOf(kind, p.Level), title, refusal ?? next, p.IsBubble);
            if (p.IsBubble) _info.Offer(Words.PopBubble, -_game.BubblePrice(p), () => { if (_game.Find(p) is { } at) _game.PopBubble(at); });
            else if (_game.SalePrice(p) > 0) _info.Offer(Words.Sell, _game.SalePrice(p), () => { if (_game.Find(p) is { } at) _game.Sell(at); });
        }

        // Waiting times in the info bar, once a second.
        void ShowWaits()
        {
            if (_selected is not { } p || (!p.IsBubble && !_game.IsGenerator(p)) || _refused != null || _lessonText != null) return;
            var wait = p.IsBubble ? _game.BubbleLeft(p) : _game.RestLeft(p);
            int state = p.IsBubble || p.RestsUntil > 0 ? (int)Math.Ceiling(wait.TotalSeconds) : -_game.TapsLeft(p);
            if (state == _shownWait) return;
            _shownWait = state;
            string time = $"{state / 60}:{state % 60:00}";
            _info.SetText(p.IsBubble ? string.Format(Words.BubbleLeft, time) : p.RestsUntil > 0 ? string.Format(Words.RestLeft, time) : string.Format(Words.TapsLeft, _game.TapsLeft(p)));
        }

        // After a while of doing nothing two equal pieces show themselves.
        void ShowHint(float dt)
        {
            bool idle = CanPlay && _asset.HintAfter > 0 && _pressed == null && _lesson.Lesson == null;
            _idleFor = idle ? _idleFor + dt : 0;
            if (_idleFor < _asset.HintAfter) _hint = null;
            else if (_hint is not var (a, b) || !_game.CanMerge(a, b)) _hint = _game.FindPair(any: false);
            _board.Hint = _hint is { } pair ? (pair, _idleFor - _asset.HintAfter) : null;
        }

        // The first tap, merge, order and repair: a hand shows each until it is done once.
        void Teach()
        {
            (string Lesson, Vector2 From, Vector2 To, string Text) next = default;
            if (_board.Held == null && !_windows.AnyOpen && !_busy && !_scenes.IsBusy)
            {
                if (_shop.IsOpen) { if (_story.IsNew(ShopLesson) && _shopReady.activeSelf) next = (ShopLesson, _shop.RestoreButton, _shop.RestoreButton, Words.ShopHint); }
                else if (_story.IsNew(ServeLesson) && Array.Find(_orders, o => o.IsReady) is { } card) next = (ServeLesson, card.Middle, card.Middle, Words.ServeHint);
                else if (_story.IsNew(TapLesson) && FirstGenerator() is { } bag) next = (TapLesson, ScreenOf(bag), ScreenOf(bag), Words.TapHint);
                else if (_story.IsNew(MergeLesson) && _game.FindPair() is var (a, b)) next = (MergeLesson, ScreenOf(a), ScreenOf(b), Words.MergeHint);
                else if (_story.IsNew(ShopLesson) && _shopReady.activeSelf) next = (ShopLesson, _shopButton.transform.position, _shopButton.transform.position, Words.ShopHint);
            }
            if ((next.Lesson, next.From, next.To) == _lesson) return;
            _lesson = (next.Lesson, next.From, next.To);
            (_lessonText, _stale) = (_shop.IsOpen ? null : next.Text, true);
            if (next.Lesson == null) { _story.StopTeaching(); return; }
            var nudge = next.From == next.To ? new Vector2(0, -0.03f * Screen.height) : Vector2.zero; // a tap: the hand comes from below
            if (_shop.IsOpen) _story.Teach(next.Lesson, next.Text, next.From + nudge, next.To, _shop.HintPlace);
            else _story.Teach(next.Lesson, null, next.From + nudge, next.To); // the info bar has the text
        }

        Cell? FirstGenerator()
        {
            foreach (var c in _game.Cells)
                if (_game[c] is { } p && _game.IsGenerator(p)) return c;
            return null;
        }

        async Task Restore()
        {
            if (_busy || _game.NextPart is not { } part) return;
            int index = _game.Restored;
            if (!_game.Restore()) return;
            _story.MarkSeen(ShopLesson);
            _haptics.Play(Haptic.Heavy);
            _busy = true;
            try
            {
                await _shop.Restore(part.Id);
                if (this != null && index < _asset.PartTalks.Length) await _story.PlayOnce(_asset.PartTalks[index]);
            }
            finally { _busy = false; }
        }

        // What was due when the shop was last closed. Only the latest is told: the parts come after the customers.
        async Task TellTheLatest()
        {
            var due = new List<(int After, DialogAsset Dialog)>();
            foreach (string name in _game.Config.Customers)
                foreach (var talk in _asset.CustomerOf(name).Talks)
                    if (talk.After <= _game.ServedOf(name)) due.Add((talk.After, talk.Dialog));
            due.Sort((a, b) => a.After.CompareTo(b.After));
            due.Insert(0, (0, _asset.Intro));
            for (int i = 0; i < _game.Restored && i < _asset.PartTalks.Length; i++) due.Add((0, _asset.PartTalks[i]));
            due.RemoveAll(d => !_story.IsNew(d.Dialog.Id));
            if (due.Count == 0) return;
            for (int i = 0; i < due.Count - 1; i++) _story.MarkSeen(due[i].Dialog.Id);
            await _story.PlayOnce(due[^1].Dialog);
        }

        async Task TalkTo(string customer)
        {
            int served = _game.ServedOf(customer);
            foreach (var talk in _asset.CustomerOf(customer).Talks)
                if (talk.After == served) await _story.PlayOnce(talk.Dialog);
        }

        async Task AskForEnergy()
        {
            if (_windows.AnyOpen) return;
            var energy = _asset.Energy;
            string wait = _game.Energy.IsFull ? "" : string.Format(Words.EnergyWait, TimeSpan.FromSeconds(energy.Seconds).TotalMinutes);
            var ask = await _windows.Show<MessageWindow>(w =>
            {
                w.Setup(Words.MoreEnergy, wait, energy.Pack, energy.Price);
                w.CanConfirm = _refills.CanBuy(energy);
            });
            if (this == null || !ask.Confirmed) return;
            if (!_refills.TryBuy(energy, "buying")) { _game.Events.Add(new Refused(Refusal.NoCoins, null)); return; } // shown like every other
            _sounds.Play(_asset.Sounds.Sell);
            await _rewards.Show(Words.EnergyBought, new[] { new ItemAmount { Item = energy.Item, Count = energy.Pack } });
        }

        void OnDestroy()
        {
            if (_story == null) return;
            _inventory.Changed -= CoinsChanged;
            _windows.BackPressed -= Back;
            _story.StopTeaching();
            _story.SetTales();
            RemoveCheats();
        }
    }
}

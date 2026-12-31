using System;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Core;

namespace Gamebox.Meta
{
    // The progress of one task list. Daily quests and achievements are both one.
    public class TaskBook : IDisposable
    {
        [Serializable] class Entry { public string Id; public int Progress; public bool Claimed; }
        [Serializable] class Data { public int Day; public List<Entry> Entries = new(); }

        readonly SaveFile _save;
        readonly TaskListAsset _list;
        readonly Signals _signals;
        readonly Clock _clock;
        readonly CheatList _cheats;
        readonly Data _data;
        List<TaskAsset> _tasks = new();

        public event Action<TaskAsset> Completed;
        public event Action<TaskAsset> Missed; // done but not claimed when its day ended: the listener gives the reward

        public TaskBook(TaskListAsset list, SaveFile save, Signals signals, Clock clock, CheatList cheats)
        {
            (_list, _save, _signals, _clock, _cheats) = (list, save, signals, clock, cheats);
            _data = save.Part<Data>(list.Id);
            if (list.PerDay == 0) _tasks.AddRange(list.Tasks);
            else _tasks = PickFor(_data.Day);
            signals.Sent += Count;
        }

        public string Title => _list.Title;
        public IReadOnlyList<TaskAsset> Tasks { get { StartDay(); return _tasks; } }
        public bool AnyToClaim
        {
            get
            {
                StartDay();
                foreach (var task in _tasks)
                    if (CanClaim(task)) return true;
                return false;
            }
        }
        public int Progress(TaskAsset task) => Math.Min(task.Target, Find(task)?.Progress ?? 0);
        public bool IsDone(TaskAsset task) => Progress(task) >= task.Target;
        public bool IsClaimed(TaskAsset task) => Find(task)?.Claimed ?? false;
        public bool CanClaim(TaskAsset task) => IsDone(task) && !IsClaimed(task);

        // Marks it as claimed; the caller gives the reward.
        public bool TryClaim(TaskAsset task)
        {
            if (!Tasks.Contains(task) || !CanClaim(task)) return false;
            Find(task).Claimed = true;
            _save.Changed();
            Note(task, "claimed");
            _signals.Send(SignalKind.QuestClaimed, _list.Id);
            return true;
        }

        // For cheats.
        public void CompleteAll()
        {
            foreach (var task in Tasks) Advance(task, task.Target);
        }

        // For cheats: so far, or done. One that was claimed can be claimed again.
        public void Set(TaskAsset task, int progress)
        {
            if (Find(task) is { } entry) _data.Entries.Remove(entry);
            Advance(task, Math.Max(0, progress));
        }

        void Count(Signal signal)
        {
            StartDay();
            foreach (var task in _tasks)
                if (task.Signal == signal.Kind && (task.SignalId == "" || task.SignalId == signal.Id)) Advance(task, signal.Amount);
        }

        void Advance(TaskAsset task, int by)
        {
            if (IsDone(task)) return;
            var entry = Find(task);
            if (entry == null) _data.Entries.Add(entry = new Entry { Id = task.Id });
            entry.Progress = Math.Min(task.Target, entry.Progress + by);
            _save.Changed();
            if (!IsDone(task)) return;
            Note(task, "done");
            Completed?.Invoke(task);
        }

        void Note(TaskAsset task, string what) => _cheats.Note(CheatList.Quests, $"{Title}: {task.Title} is {what}");

        Entry Find(TaskAsset task)
        {
            foreach (var entry in _data.Entries)
                if (entry.Id == task.Id) return entry;
            return null;
        }

        void StartDay()
        {
            // shortcut: after a clock set ahead and back the quests stay until that day comes, a server's time would solve it
            if (_list.PerDay == 0 || _data.Day >= _clock.Today) return;
            var missed = _list.Tasks.Where(CanClaim).ToList();
            _data.Day = _clock.Today;
            _data.Entries.Clear();
            _tasks = PickFor(_data.Day);
            _save.Changed();
            foreach (var task in missed)
            {
                Note(task, "not claimed in its day: the reward comes by itself");
                Missed?.Invoke(task);
                _signals.Send(SignalKind.QuestClaimed, _list.Id);
            }
        }

        // The same ones all day.
        List<TaskAsset> PickFor(int day)
        {
            var rng = new Random(day);
            return _list.Tasks.Select(task => (task, order: rng.Next())).OrderBy(t => t.order).Take(_list.PerDay).Select(t => t.task).ToList();
        }

        public void Dispose() => _signals.Sent -= Count;
    }
}

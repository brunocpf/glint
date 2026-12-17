using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BrunoCPF.Glint
{
    /// <summary>Runs stages one after another; each stage waits for all of its items. Owned by a <see cref="Sequence"/>.</summary>
    internal sealed class SequenceMotion : Motion
    {
        private readonly List<List<Item>> _stages = new List<List<Item>>();
        private readonly List<MotionHandle> _running = new List<MotionHandle>();
        private readonly Action _childDone;
        private int _stage = -1;
        private int _pending;
        private bool _completing;

        internal SequenceMotion()
        {
            _childDone = ChildDone;
            Reduced = Reduced.Keep;
        }

        internal enum ItemKind
        {
            Handle,
            Start,
            Action,
            Wait,
        }

        internal override bool IsTimed => false;

        internal override string Kind => "Sequence";

        internal void Add(Item item, bool newStage)
        {
            if (State == MotionState.Done)
            {
                throw new InvalidOperationException(GlintErrors.Format("GL0140", "This sequence has already finished; start a new one with GlintMotion.Sequence()."));
            }

            if (newStage || _stages.Count == 0)
            {
                _stages.Add(new List<Item>());
            }

            int index = _stages.Count - 1;
            if (item.Kind == ItemKind.Handle && index != _stage)
            {
                Motion? motion = item.Handle.Live;
                if (motion != null && motion.State == MotionState.Pending)
                {
                    motion.Held = true;
                    motion.Unprime();
                    JoinGroup(motion);
                }
            }

            _stages[index].Add(item);
            if (index == _stage && Begun)
            {
                StartItem(item);
            }
        }

        protected override void OnBegin()
        {
            Clock.BeginJoinNow();
            try
            {
                StartStage(0);
            }
            finally
            {
                Clock.EndJoinNow();
            }
        }

        protected override void Apply(float progress)
        {
        }

        protected override void OnEnd(bool completed)
        {
            if (completed)
            {
                return;
            }

            for (int i = 0; i < _running.Count; i++)
            {
                _running[i].Cancel();
            }

            for (int s = Math.Max(0, _stage + 1); s < _stages.Count; s++)
            {
                List<Item> items = _stages[s];
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].Kind == ItemKind.Handle)
                    {
                        items[i].Handle.Cancel();
                    }
                }
            }

            if (_stage < 0 && _stages.Count > 0)
            {
                List<Item> first = _stages[0];
                for (int i = 0; i < first.Count; i++)
                {
                    if (first[i].Kind == ItemKind.Handle)
                    {
                        first[i].Handle.Cancel();
                    }
                }
            }
        }

        protected override void CompleteChildren()
        {
            _completing = true;
            EnsureBegun();
            if (State == MotionState.Done)
            {
                return;
            }

            for (int i = 0; i < _running.Count; i++)
            {
                _running[i].Complete();
            }

            for (int s = _stage + 1; s < _stages.Count; s++)
            {
                _stage = s;
                List<Item> items = _stages[s];
                for (int i = 0; i < items.Count; i++)
                {
                    Item item = items[i];
                    switch (item.Kind)
                    {
                        case ItemKind.Handle:
                            item.Handle.Complete();
                            break;
                        case ItemKind.Start:
                            item.Start!().Complete();
                            break;
                        case ItemKind.Action:
                            item.Action!();
                            break;
                    }
                }
            }
        }

        protected override void DescribeDetails(StringBuilder builder)
        {
            builder.Append(" stage ").Append((Math.Max(_stage, 0) + 1).ToString(CultureInfo.InvariantCulture))
                .Append('/').Append(_stages.Count.ToString(CultureInfo.InvariantCulture))
                .Append(", waiting on ").Append(_running.Count.ToString(CultureInfo.InvariantCulture));
        }

        private void StartStage(int index)
        {
            while (State != MotionState.Done)
            {
                _stage = index;
                _running.Clear();
                if (index >= _stages.Count)
                {
                    Finish(true);
                    return;
                }

                _pending++;
                List<Item> items = _stages[index];
                for (int i = 0; i < items.Count; i++)
                {
                    StartItem(items[i]);
                }

                _pending--;
                if (_pending > 0)
                {
                    return;
                }

                index++;
            }
        }

        private void StartItem(Item item)
        {
            switch (item.Kind)
            {
                case ItemKind.Handle:
                {
                    Motion? motion = item.Handle.Live;
                    if (motion != null && motion.Held)
                    {
                        motion.Held = false;
                        motion.ReadyStep = motion.Clock.JoinStep;
                        motion.Prime();
                    }

                    Track(item.Handle);
                    break;
                }

                case ItemKind.Start:
                    Track(item.Start!());
                    break;
                case ItemKind.Action:
                    item.Action!();
                    break;
                default:
                    Track(Clock.Wait(item.Seconds));
                    break;
            }
        }

        /// <summary>Puts the motions already held for later stages in this sequence's group.</summary>
        internal void AdoptHeld()
        {
            for (int s = 0; s < _stages.Count; s++)
            {
                List<Item> items = _stages[s];
                for (int i = 0; i < items.Count; i++)
                {
                    Motion? motion = items[i].Kind == ItemKind.Handle ? items[i].Handle.Live : null;
                    if (motion != null)
                    {
                        JoinGroup(motion);
                    }
                }
            }
        }

        private void JoinGroup(Motion motion)
        {
            if (Group != null && motion.Group == null && motion.Clock == Group.Clock)
            {
                motion.Group = Group;
            }
        }

        private void Track(MotionHandle handle)
        {
            Motion? motion = handle.Live;
            if (motion == null)
            {
                return;
            }

            JoinGroup(motion);

            _pending++;
            _running.Add(handle);
            motion.AddContinuation(_childDone);
        }

        private void ChildDone()
        {
            _pending--;
            if (_pending == 0 && State != MotionState.Done && !_completing)
            {
                StartStage(_stage + 1);
            }
        }

        internal readonly struct Item
        {
            internal Item(ItemKind kind, MotionHandle handle, Func<MotionHandle>? start, Action? action, float seconds)
            {
                Kind = kind;
                Handle = handle;
                Start = start;
                Action = action;
                Seconds = seconds;
            }

            internal ItemKind Kind { get; }

            internal MotionHandle Handle { get; }

            internal Func<MotionHandle>? Start { get; }

            internal Action? Action { get; }

            internal float Seconds { get; }
        }
    }
}

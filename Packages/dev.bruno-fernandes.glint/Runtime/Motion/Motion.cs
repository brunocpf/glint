using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>Lifecycle of a motion on its clock.</summary>
    internal enum MotionState
    {
        Pending,
        Running,
        Done,
    }

    /// <summary>
    /// One running thing on a <see cref="GlintClock"/>: timing (delay, duration, iterations, direction, fill), reduced
    /// motion, group, completion callbacks and awaiters. Subclasses write the frame for a directed iteration progress.
    /// Instances may be pooled: <see cref="Version"/> increments when a motion finishes, so stale handles go inactive.
    /// </summary>
    internal abstract class Motion
    {
        private const double Epsilon = 1e-5;

        private Action? _continuation;
        private List<Action>? _continuations;
        private bool _backwardsApplied;
        private InlineSnapshot _snapshot;
        private InlineBase? _underlying;
        private InlineBase.State _underlyingBeforePrime;
        private float _lastProgress;
        private bool _hasLast;

        internal GlintClock Clock { get; set; } = null!;

        internal int Version { get; private set; }

        internal int Id { get; set; }

        internal MotionState State { get; set; }

        internal bool Held { get; set; }

        internal bool Begun { get; private set; }

        /// <summary>True when the first frame was written at creation; start values were captured then.</summary>
        internal bool Primed { get; private set; }

        internal int ReadyStep { get; set; }

        internal double Elapsed { get; private set; }

        internal float Duration { get; set; }

        internal float Delay { get; set; }

        internal float Iterations { get; set; } = 1f;

        internal PlaybackDirection Direction { get; set; }

        internal Fill Fill { get; set; }

        internal Reduced Reduced { get; set; }

        internal GlintGroup? Group { get; set; }

        internal Action? Completed { get; set; }

        internal VisualElement? Target { get; set; }

        internal int Channels { get; set; }

        /// <summary>
        /// Order in which this motion started writing its element (first frame or begin); 0 before that. Among motions
        /// on one element the highest layer shows on a shared channel.
        /// </summary>
        internal int Layer { get; set; }

        /// <summary>Channels a higher layer on the same element drives now; this motion skips writing them.</summary>
        internal int Covered { get; set; }

        /// <summary>Multiplies the time this motion receives (the handle's playback rate); 1 by default.</summary>
        internal float TimeScale { get; set; } = 1f;

        internal virtual bool HasCustom => false;

        internal virtual bool IsTimed => true;

        internal abstract string Kind { get; }

        internal bool FillsForwards => Fill == Fill.Forwards || Fill == Fill.Both;

        internal static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

        internal void Tick(float delta)
        {
            Elapsed += delta * (double)TimeScale;
            bool jump = Reduced == Reduced.Instant && Clock.ReducedMotion;
            if (Elapsed < Delay - Epsilon)
            {
                if (!jump && IsTimed && (Fill == Fill.Backwards || Fill == Fill.Both) && !_backwardsApplied)
                {
                    EnsureBegun();
                    _backwardsApplied = true;
                    ApplyAt(Direct(0f, 0));
                }

                return;
            }

            EnsureBegun();
            if (State == MotionState.Done || !IsTimed)
            {
                return;
            }

            // Up to Epsilon before the delay ends counts as its end, so this can be just below zero; unclamped, that would be
            // the end of an iteration before the first one.
            double active = Math.Max(0d, Elapsed - Delay);
            if (jump || IsPastEnd(active))
            {
                ApplyAt(EndProgress(active));
                Finish(true);
                return;
            }

            ApplyAt(ProgressAt(active));
        }

        /// <summary>
        /// Writes the first frame now, before any step, so a motion started after the clock's step in a frame never
        /// shows the element's un-animated style for a frame. Called after every builder change (undoing the previous
        /// write first), so chained options are respected. Skipped while held, during a delay without backwards fill,
        /// and when reduced motion will jump the motion to its end.
        /// </summary>
        internal void Prime()
        {
            if (Begun || State != MotionState.Pending || Target == null)
            {
                return;
            }

            Unprime();
            if (Held || Channels == 0 || (Clock.ReducedMotion && Reduced == Reduced.Instant))
            {
                return;
            }

            if (Delay > 0f && Fill != Fill.Backwards && Fill != Fill.Both)
            {
                return;
            }

            _snapshot.Capture(Target, Channels);
            CaptureUnderlying(Target, true);
            Primed = true;
            Layer = Clock.NextLayer();
            Clock.Relayer(Target);
            PrepareStart();
            float progress = Delay < 0f ? ProgressAt(-(double)Delay) : Direct(0f, 0);
            _lastProgress = progress;
            _hasLast = true;
            ApplyStyle(progress);
        }

        /// <summary>Undoes <see cref="Prime"/>: restores the inline style the element had before it.</summary>
        internal void Unprime()
        {
            if (!Primed || Begun)
            {
                return;
            }

            Primed = false;
            Layer = 0;
            _hasLast = false;
            if (Target != null)
            {
                _snapshot.Restore(Target);
            }

            _underlying?.Load(_underlyingBeforePrime);
            _underlying = null;
            Clock.Relayer(Target);
        }

        internal void EnsureBegun()
        {
            if (Begun)
            {
                return;
            }

            Begun = true;
            if (!Primed && Target != null && Channels != 0)
            {
                CaptureUnderlying(Target, false);
            }

            if (Layer == 0)
            {
                Layer = Clock.NextLayer();
            }

            OnBegin();
            Clock.Relayer(Target);
        }

        /// <summary>Writes the style channels of the last frame again, for channels a higher layer stopped covering.</summary>
        internal void RewriteStyle()
        {
            if (_hasLast && State != MotionState.Done && Target != null)
            {
                ApplyStyle(_lastProgress);
            }
        }

        internal void CompleteNow()
        {
            if (State == MotionState.Done)
            {
                return;
            }

            if (!IsTimed)
            {
                CompleteChildren();
                Finish(true);
                return;
            }

            EnsureBegun();
            if (State == MotionState.Done)
            {
                return;
            }

            ApplyAt(EndProgress(Math.Max(0d, Elapsed - Delay)));
            Finish(true);
        }

        internal void Finish(bool completed)
        {
            if (State == MotionState.Done)
            {
                return;
            }

            if (!completed && Primed && !Begun)
            {
                // Cancelled before its first step: nothing ran yet, so put back the style the first-frame write replaced.
                Unprime();
            }

            State = MotionState.Done;
            Version++;
            Held = false;
            Clock.OnFinished();
            try
            {
                OnEnd(completed);
            }
            catch (Exception exception)
            {
                GlintLog.Exception(exception, this);
            }

            if (Target != null && Channels != 0 && Layer != 0)
            {
                if (completed && FillsForwards)
                {
                    // A forwards fill keeps showing over the layers below it, as in CSS: they lose these channels.
                    Clock.TakeBelow(this);
                }

                Clock.Relayer(Target);
            }

            if (completed && Completed != null)
            {
                Action completedCallback = Completed;
                Completed = null;
                try
                {
                    completedCallback();
                }
                catch (Exception exception)
                {
                    GlintLog.Exception(exception, this);
                }
            }

            Action? first = _continuation;
            _continuation = null;
            if (first != null)
            {
                Run(first);
            }

            if (_continuations != null)
            {
                for (int i = 0; i < _continuations.Count; i++)
                {
                    Run(_continuations[i]);
                }

                _continuations.Clear();
            }
        }

        internal void AddContinuation(Action continuation)
        {
            if (_continuation == null)
            {
                _continuation = continuation;
                return;
            }

            _continuations ??= new List<Action>(2);
            _continuations.Add(continuation);
        }

        internal virtual void Recycle()
        {
        }

        internal void Describe(StringBuilder builder)
        {
            builder.Append('#').Append(Id.ToString(CultureInfo.InvariantCulture)).Append(' ').Append(Kind);
            if (Target != null)
            {
                builder.Append(' ').Append(TargetName(Target));
            }

            DescribeDetails(builder);
            if (IsTimed)
            {
                builder.Append(" | ").Append(Number(Duration)).Append('s');
                if (Iterations != 1f)
                {
                    builder.Append(" x").Append(float.IsPositiveInfinity(Iterations) ? "infinite" : Number(Iterations));
                }

                if (Direction != PlaybackDirection.Normal)
                {
                    builder.Append(' ').Append(Direction.ToString().ToLowerInvariant());
                }

                if (Fill != Fill.None)
                {
                    builder.Append(" fill ").Append(Fill.ToString().ToLowerInvariant());
                }
            }

            if (Delay > 0f)
            {
                builder.Append(" | delay ").Append(Number(Delay)).Append('s');
            }

            if (Delay < 0f)
            {
                builder.Append(" | starts ").Append(Number(-Delay)).Append("s in");
            }

            if (TimeScale != 1f)
            {
                builder.Append(" | rate ").Append(Number(TimeScale));
            }

            if (Covered != 0)
            {
                builder.Append(" | covered");
            }

            builder.Append(" | t=").Append(Number(Elapsed)).Append('s');
            builder.Append(" | ").Append(Held ? "held" : State == MotionState.Pending ? "pending" : "running");
            if (Reduced == Reduced.Keep)
            {
                builder.Append(" | keeps reduced");
            }

            if (Group != null)
            {
                builder.Append(" | group ").Append(Group.Name);
                if (Group.Paused)
                {
                    builder.Append(" (paused)");
                }
            }
        }

        internal string DescribeLine()
        {
            StringBuilder builder = new StringBuilder();
            Describe(builder);
            return builder.ToString();
        }

        protected static string TargetName(VisualElement element) =>
            string.IsNullOrEmpty(element.name) ? element.GetType().Name : "#" + element.name;

        protected virtual void OnBegin()
        {
        }

        /// <summary>
        /// Puts back the underlying inline style of this motion's channels at its end (Fill None), as CSS does: the
        /// inline values the element had before Glint animated them, or none (its USS) if it had none. Channels that share
        /// a style property with one another motion still drives (translate X/Y, scale X/Y) get their underlying axis
        /// value instead, so the other motion's axis is kept.
        /// </summary>
        protected void ClearStyle()
        {
            VisualElement? target = Target;
            if (target == null || Channels == 0)
            {
                return;
            }

            // Channels another motion still writes (a layer below shows again, a layer above keeps covering) stay with it.
            int mask = Channels & ~Clock.ApplyingChannelsOn(target, this);
            if (mask != 0)
            {
                StyleChannels.Restore(target, mask, Clock.ChannelsOn(target, this), _underlying ?? InlineBase.Capture(target, mask));
            }
        }

        /// <summary>Writes this motion's style channels from <paramref name="values"/> (indexed by channel).</summary>
        protected void WriteStyle(VisualElement target, float[] values)
        {
            int mask = Channels & ~Covered;
            if (mask == 0)
            {
                return;
            }

            StyleChannels.Write(target, mask, values);
            _underlying?.WroteChannels(target, mask);
        }

        /// <summary>Captures start values (current style for to-only channels and missing keyframe ends).</summary>
        protected virtual void PrepareStart()
        {
        }

        /// <summary>Writes only the style channels of the frame at <paramref name="progress"/>.</summary>
        protected virtual void ApplyStyle(float progress)
        {
        }

        protected abstract void Apply(float progress);

        protected virtual void OnEnd(bool completed)
        {
        }

        protected virtual void CompleteChildren()
        {
        }

        protected virtual void DescribeDetails(StringBuilder builder)
        {
        }

        /// <summary>Clears everything but <see cref="Version"/> so a pooled instance can run again.</summary>
        protected void ResetBase()
        {
            State = MotionState.Pending;
            Held = false;
            Begun = false;
            Primed = false;
            _snapshot = default;
            _underlying = null;
            _underlyingBeforePrime = default;
            _backwardsApplied = false;
            _lastProgress = 0f;
            _hasLast = false;
            Layer = 0;
            Covered = 0;
            TimeScale = 1f;
            Elapsed = 0d;
            Duration = 0f;
            Delay = 0f;
            Iterations = 1f;
            Direction = PlaybackDirection.Normal;
            Fill = Fill.None;
            Reduced = Reduced.Instant;
            Group = null;
            Completed = null;
            Target = null;
            Channels = 0;
            _continuation = null;
            _continuations?.Clear();
        }

        private void CaptureUnderlying(VisualElement target, bool priming)
        {
            InlineBase? existing = InlineBase.Find(target);
            if (priming)
            {
                _underlyingBeforePrime = existing != null ? existing.Save() : default;
            }

            _underlying = InlineBase.Capture(target, Channels);
        }

        private bool IsPastEnd(double active) => Duration <= 0f || active >= (Duration * (double)Iterations) - Epsilon;

        /// <summary>The directed iteration progress <paramref name="active"/> seconds after the delay.</summary>
        private float ProgressAt(double active)
        {
            if (IsPastEnd(active))
            {
                return EndProgress(active);
            }

            long iteration = (long)Math.Floor(active / Duration);
            float local = (float)((active - (iteration * (double)Duration)) / Duration);
            return Direct(local, iteration);
        }

        private void ApplyAt(float progress)
        {
            _lastProgress = progress;
            _hasLast = true;
            Apply(progress);
        }

        private float EndProgress(double active)
        {
            if (float.IsPositiveInfinity(Iterations))
            {
                long current = Duration > 0f ? Math.Max(0L, (long)Math.Floor(active / Duration)) : 0L;
                return Direct(1f, current);
            }

            long index = Math.Max(0L, (long)Math.Ceiling(Iterations) - 1L);
            return Direct((float)(Iterations - index), index);
        }

        private float Direct(float local, long iteration)
        {
            bool reverse = Direction switch
            {
                PlaybackDirection.Reverse => true,
                PlaybackDirection.Alternate => iteration % 2L == 1L,
                PlaybackDirection.AlternateReverse => iteration % 2L == 0L,
                _ => false,
            };
            return reverse ? 1f - local : local;
        }

        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                GlintLog.Exception(exception, this);
            }
        }
    }

    /// <summary>Reports exceptions thrown by user callbacks without stopping the clock.</summary>
    internal static class GlintLog
    {
        internal static void Exception(Exception exception, Motion? motion)
        {
            string where = motion == null ? "a motion" : motion.Kind + " #" + motion.Id.ToString(CultureInfo.InvariantCulture);
            Debug.LogError(GlintErrors.Format("GL0199", "A callback of " + where + " threw; the clock kept running.") + "\n" + exception);
        }
    }
}

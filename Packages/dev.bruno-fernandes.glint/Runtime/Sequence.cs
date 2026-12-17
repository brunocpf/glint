using System;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// Runs motions in stages: <see cref="Then(MotionHandle)"/> starts a new stage after the previous one finishes,
    /// <see cref="With(MotionHandle)"/> adds to the current stage. Motions passed in are held until their stage starts.
    /// Starts on the clock's next step without a terminal call; awaitable; converts to <see cref="MotionHandle"/>.
    /// </summary>
    /// <example><code>
    /// GlintMotion.Sequence().Then(title.FadeIn()).With(subtitle.Animate(0.3f).TranslateX(-24f, 0f)).Then(0.1f).Then(() =&gt; buttons.Play(Pop, 0.3f));
    /// </code></example>
    public sealed class Sequence
    {
        private readonly SequenceMotion _motion;
        private readonly int _version;

        internal Sequence(GlintClock clock)
        {
            _motion = new SequenceMotion();
            clock.Add(_motion);
            _version = _motion.Version;
        }

        /// <summary>The sequence's handle.</summary>
        public MotionHandle Handle => new MotionHandle(_motion, _version);

        /// <summary>True until every stage has finished or the sequence is cancelled.</summary>
        public bool IsActive => Handle.IsActive;

        /// <summary>Converts to the sequence's handle.</summary>
        /// <param name="sequence">The sequence.</param>
        public static implicit operator MotionHandle(Sequence sequence) => sequence == null ? default : sequence.Handle;

        /// <summary>New stage: the motion, held until the previous stage finishes. A motion already running is only waited on.</summary>
        /// <param name="motion">The motion, for example <c>title.FadeIn()</c>.</param>
        /// <returns>This sequence.</returns>
        public Sequence Then(MotionHandle motion) => Add(new SequenceMotion.Item(SequenceMotion.ItemKind.Handle, motion, null, null, 0f), true);

        /// <summary>New stage: a pause of <paramref name="seconds"/> (kept under reduced motion).</summary>
        /// <param name="seconds">Seconds.</param>
        /// <returns>This sequence.</returns>
        public Sequence Then(float seconds) => Add(new SequenceMotion.Item(SequenceMotion.ItemKind.Wait, default, null, null, GlintClock.CheckTime(seconds, nameof(seconds))), true);

        /// <summary>New stage: calls <paramref name="action"/> when reached and moves on.</summary>
        /// <param name="action">The action.</param>
        /// <returns>This sequence.</returns>
        public Sequence Then(Action action) => Add(new SequenceMotion.Item(SequenceMotion.ItemKind.Action, default, null, Checked(action), 0f), true);

        /// <summary>New stage: calls <paramref name="start"/> when reached and waits for the motion it returns.</summary>
        /// <param name="start">Starts a motion, for example <c>() =&gt; badge.Play(Pop, 0.3f)</c>.</param>
        /// <returns>This sequence.</returns>
        public Sequence Then(Func<MotionHandle> start) => Add(new SequenceMotion.Item(SequenceMotion.ItemKind.Start, default, Checked(start), null, 0f), true);

        /// <summary>Adds the motion to the last stage, running alongside it.</summary>
        /// <param name="motion">The motion.</param>
        /// <returns>This sequence.</returns>
        public Sequence With(MotionHandle motion) => Add(new SequenceMotion.Item(SequenceMotion.ItemKind.Handle, motion, null, null, 0f), false);

        /// <summary>Adds a call to the last stage.</summary>
        /// <param name="action">The action.</param>
        /// <returns>This sequence.</returns>
        public Sequence With(Action action) => Add(new SequenceMotion.Item(SequenceMotion.ItemKind.Action, default, null, Checked(action), 0f), false);

        /// <summary>Adds a motion started when the last stage starts.</summary>
        /// <param name="start">Starts a motion.</param>
        /// <returns>This sequence.</returns>
        public Sequence With(Func<MotionHandle> start) => Add(new SequenceMotion.Item(SequenceMotion.ItemKind.Start, default, Checked(start), null, 0f), false);

        /// <summary>
        /// Runs the sequence in <paramref name="group"/>, with every motion it starts that has no group of its own (its
        /// stages' motions and waits), so the group's pause, time scale and <see cref="GlintGroup.Seek"/> move the whole
        /// sequence. Call it before the sequence starts (the clock's next step); motions on another clock than the group's
        /// keep their clock.
        /// </summary>
        /// <param name="group">The group.</param>
        /// <returns>This sequence.</returns>
        /// <exception cref="ArgumentNullException">GL0160: the group is null.</exception>
        /// <exception cref="InvalidOperationException">GL0163: the sequence has already started.</exception>
        public Sequence In(GlintGroup group)
        {
            if (group == null)
            {
                throw new ArgumentNullException(nameof(group), GlintErrors.Format("GL0160", "In needs a group."));
            }

            if (_motion.Begun || _motion.State == MotionState.Done)
            {
                throw new InvalidOperationException(GlintErrors.Format("GL0163", "In must be called before the sequence starts (it starts on the clock's next step)."));
            }

            group.Clock.Adopt(_motion);
            _motion.Group = group;
            _motion.AdoptHeld();
            return this;
        }

        /// <summary>Runs <paramref name="callback"/> when the last stage finishes (not on cancel).</summary>
        /// <param name="callback">The callback.</param>
        /// <returns>This sequence.</returns>
        public Sequence OnComplete(Action callback)
        {
            _motion.Completed += callback;
            return this;
        }

        /// <summary>Cancels the running stage and every motion held for later stages.</summary>
        public void Cancel() => Handle.Cancel();

        /// <summary>Completes every remaining stage now, in order (pauses are skipped).</summary>
        public void Complete() => Handle.Complete();

        /// <summary>Lets <c>await</c> wait for the whole sequence.</summary>
        /// <returns>The awaiter.</returns>
        public MotionAwaiter GetAwaiter() => Handle.GetAwaiter();

        /// <summary>Describes the sequence.</summary>
        /// <returns>One line.</returns>
        public override string ToString() => Handle.ToString();

        private static T Checked<T>(T callback)
            where T : class
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback), GlintErrors.Format("GL0130", "Sequence steps need a callback."));
            }

            return callback;
        }

        private Sequence Add(SequenceMotion.Item item, bool newStage)
        {
            if (_motion.Version != _version)
            {
                throw new InvalidOperationException(GlintErrors.Format("GL0140", "This sequence has already finished; start a new one with GlintMotion.Sequence()."));
            }

            _motion.Add(item, newStage);
            return this;
        }
    }
}

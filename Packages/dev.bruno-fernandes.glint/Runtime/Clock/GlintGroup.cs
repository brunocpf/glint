using System;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// A named set of motions on one clock that can be paused, slowed or scrubbed without touching the others. Get one with
    /// <see cref="GlintClock.Group"/>; put motions in it with <c>.In(group)</c> (builders and sequences) or a <c>group</c>
    /// argument.
    /// </summary>
    public sealed class GlintGroup
    {
        private float _timeScale = 1f;

        internal GlintGroup(GlintClock clock, string name)
        {
            Clock = clock;
            Name = name;
        }

        /// <summary>The group's name.</summary>
        public string Name { get; }

        /// <summary>The clock the group belongs to.</summary>
        public GlintClock Clock { get; }

        /// <summary>While true, motions in the group do not advance. The clock's <see cref="GlintClock.Time"/> still does.</summary>
        public bool Paused { get; set; }

        /// <summary>Multiplies the step delta for motions in the group. Defaults to 1.</summary>
        public float TimeScale
        {
            get => _timeScale;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), GlintErrors.Format("GL0161", "TimeScale must be finite and zero or more."));
                }

                _timeScale = value;
            }
        }

        /// <summary>
        /// Seconds the group has advanced: each clock step's scaled delta times <see cref="TimeScale"/> while neither the group
        /// nor the clock is paused, plus <see cref="Seek"/> and <see cref="Advance"/>. Zero at creation and after
        /// <see cref="GlintClock.Reset"/>. A timeline built when the group's time was 0 is at this time.
        /// </summary>
        public double Time { get; private set; }

        /// <summary>
        /// Rebuilds the group's motions from time 0. When set, <see cref="Seek"/> to an earlier time cancels the group,
        /// sets <see cref="Time"/> to 0, calls this, then plays forward to the target. It must start every motion the group
        /// had at time 0 and give each animated property its start value (a <c>from</c> value or backwards fill), since
        /// cancelled motions leave their last values in place.
        /// </summary>
        public Action? Rebuild { get; set; }

        /// <summary>Motions in the group that have not finished.</summary>
        public int ActiveCount => Clock.CountIn(this);

        /// <summary>Cancels every motion in the group.</summary>
        public void CancelAll() => Clock.CancelIn(this);

        /// <summary>
        /// Moves the group to <paramref name="time"/> (in <see cref="Time"/>'s seconds): forward, its motions play the gap in
        /// frames of <paramref name="frame"/>, so sequences start their stages and callbacks run in order; backward, it
        /// replays from 0 with <see cref="Rebuild"/>. Works while the group or the clock is paused, which is how to scrub:
        /// pause, then seek. Only the group's motions move; the clock's <see cref="GlintClock.Time"/> doesn't.
        /// </summary>
        /// <param name="time">Target group time, zero or more.</param>
        /// <param name="frame">Frame length; defaults to 1/60 s.</param>
        /// <exception cref="ArgumentOutOfRangeException">GL0105 for a negative or non-finite time; GL0150 for a bad frame.</exception>
        /// <exception cref="InvalidOperationException">GL0162: seeking backward without <see cref="Rebuild"/>.</exception>
        public void Seek(float time, float frame = 1f / 60f)
        {
            GlintClock.CheckTime(time, nameof(time));
            GlintClock.CheckFrame(frame);
            if (time < Time - 1e-6)
            {
                if (Rebuild == null)
                {
                    throw new InvalidOperationException(GlintErrors.Format("GL0162", "Group '" + Name + "' can't seek backward: motions that finished are gone. Set Rebuild to replay the group from 0, or seek forward only."));
                }

                CancelAll();
                Time = 0d;
                Rebuild();
            }

            Play(time - Time, frame);
        }

        /// <summary>Plays the group's motions forward by <paramref name="seconds"/>, even while paused: frame-by-frame stepping.</summary>
        /// <param name="seconds">Seconds, zero or more.</param>
        /// <param name="frame">Frame length; defaults to 1/60 s.</param>
        public void Advance(float seconds, float frame = 1f / 60f)
        {
            GlintClock.CheckTime(seconds, nameof(seconds));
            GlintClock.CheckFrame(frame);
            Play(seconds, frame);
        }

        internal void AddTime(double seconds) => Time += seconds;

        internal void ResetTime() => Time = 0d;

        private void Play(double seconds, float frame)
        {
            double left = seconds;
            while (left > 1e-6)
            {
                float delta = (float)Math.Min(left, frame);
                Clock.StepGroup(this, delta);
                Time += delta;
                left -= delta;
            }
        }
    }
}

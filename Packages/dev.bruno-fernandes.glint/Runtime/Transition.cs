using System;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// A CSS-style transition on one value: <see cref="Set"/> runs from wherever the value is now to the new target,
    /// so changing the target mid-way retargets smoothly. For bars, counters and anything driven by game state.
    /// </summary>
    /// <example><code>
    /// var hp = new Transition(0.25f, Ease.InOut, v =&gt; fill.style.width = Length.Percent(v));
    /// hp.Set(42f);
    /// </code></example>
    public sealed class Transition
    {
        private readonly Action<float> _apply;
        private readonly Action<float> _onValue;
        private float _duration;
        private float _delay;
        private MotionHandle _handle;

        /// <summary>Creates the transition. Nothing is applied until <see cref="Set"/> or <see cref="Jump"/>.</summary>
        /// <param name="duration">Seconds per change.</param>
        /// <param name="ease">Timing function.</param>
        /// <param name="apply">Receives the value every step.</param>
        /// <param name="initial">Starting value.</param>
        public Transition(float duration, Easing ease, Action<float> apply, float initial = 0f)
        {
            _apply = apply ?? throw new ArgumentNullException(nameof(apply), GlintErrors.Format("GL0130", "Transition needs an apply callback."));
            _duration = GlintClock.CheckTime(duration, nameof(duration));
            Ease = ease;
            Value = initial;
            Target = initial;
            _onValue = OnValue;
        }

        /// <summary>Seconds per change.</summary>
        public float Duration
        {
            get => _duration;
            set => _duration = GlintClock.CheckTime(value, nameof(value));
        }

        /// <summary>Seconds to wait before each change starts, for lagging trails.</summary>
        public float Delay
        {
            get => _delay;
            set => _delay = GlintClock.CheckTime(value, nameof(value));
        }

        /// <summary>Timing function.</summary>
        public Easing Ease { get; set; }

        /// <summary>Reduced-motion behaviour; defaults to <see cref="BrunoCPF.Glint.Reduced.Instant"/>.</summary>
        public Reduced Reduced { get; set; }

        /// <summary>Clock to run on; null uses <see cref="GlintMotion.Clock"/>. Ignored when <see cref="Group"/> is set.</summary>
        public GlintClock? Clock { get; set; }

        /// <summary>Optional group (its clock is used).</summary>
        public GlintGroup? Group { get; set; }

        /// <summary>The value shown now.</summary>
        public float Value { get; private set; }

        /// <summary>Where the value is going.</summary>
        public float Target { get; private set; }

        /// <summary>True while a change is running.</summary>
        public bool IsRunning => _handle.IsActive;

        /// <summary>Moves to <paramref name="target"/> from the current value. Setting the current target again does nothing.</summary>
        /// <param name="target">New target.</param>
        /// <param name="animate">False jumps at once.</param>
        /// <returns>The running change's handle (inactive when it jumped).</returns>
        public MotionHandle Set(float target, bool animate = true)
        {
            if (target == Target && (IsRunning || Value == target))
            {
                return _handle;
            }

            _handle.Cancel();
            Target = target;
            if (!animate || (_duration <= 0f && _delay <= 0f))
            {
                Jump(target);
                return default;
            }

            GlintClock clock = Group?.Clock ?? Clock ?? GlintMotion.Clock;
            TweenMotion motion = clock.RentTween(_duration);
            motion.Ease = Ease;
            motion.Delay = _delay;
            motion.Reduced = Reduced;
            motion.Group = Group;
            motion.AddCustom(Value, target, _onValue);
            clock.Add(motion);
            _handle = new MotionHandle(motion, motion.Version);
            return _handle;
        }

        /// <summary>Sets the value at once, cancelling any running change.</summary>
        /// <param name="value">The value.</param>
        public void Jump(float value)
        {
            _handle.Cancel();
            _handle = default;
            Target = value;
            Value = value;
            _apply(value);
        }

        private void OnValue(float value)
        {
            Value = value;
            _apply(value);
        }
    }
}

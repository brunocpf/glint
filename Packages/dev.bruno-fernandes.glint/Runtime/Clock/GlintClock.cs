using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// A deterministic, steppable clock. Every Glint motion runs on one. <see cref="GlintMotion.Clock"/> is stepped every frame
    /// (player loop in Play mode and players, editor update in Edit mode); <see cref="Manual"/> clocks only move when you call <see cref="Step"/>,
    /// <see cref="Advance"/> or <see cref="Settle"/>, which makes tests and captures exact.
    /// A motion created between steps joins the next step with that step's full delta; a motion created during a step
    /// (in a callback) joins the step after. A motion on an element that leaves its panel is cancelled, as CSS cancels
    /// the animations of an element removed from the document.
    /// </summary>
    public sealed class GlintClock
    {
        /// <summary>Name of the global shader float that carries <see cref="Time"/>, wrapped to <see cref="ShaderTimePeriod"/>.</summary>
        public const string ShaderTimeProperty = "_GlintTime";

        /// <summary>
        /// Seconds after which <c>_GlintTime</c> wraps back to zero (one hour). A float shader time loses precision as it
        /// grows, so it is sent as <c>Time % ShaderTimePeriod</c>; loops whose period divides an hour (0.5, 1, 2, 3, 4, 5,
        /// 6, 10, 12, 15, 30, 60 s and so on) stay seamless across the wrap.
        /// </summary>
        public const double ShaderTimePeriod = 3600d;

        /// <summary>Default of <see cref="MaxAutoStep"/>: 0.1 s.</summary>
        public const float DefaultMaxAutoStep = 0.1f;

        private static readonly int _shaderTimeId = Shader.PropertyToID(ShaderTimeProperty);

        private readonly List<Motion> _motions = new List<Motion>();
        private readonly Stack<TweenMotion> _tweenPool = new Stack<TweenMotion>();
        private readonly Stack<KeyframesMotion> _keyframesPool = new Stack<KeyframesMotion>();
        private readonly Dictionary<string, GlintGroup> _groups = new Dictionary<string, GlintGroup>(StringComparer.Ordinal);
        private int _stepIndex;
        private int _joinNow;
        private int _nextId;
        private int _nextLayer;
        private readonly List<Motion> _layers = new List<Motion>();
        private bool _inStep;
        private bool _dirty;
        private float _maxAutoStep = DefaultMaxAutoStep;
        private float _timeScale = 1f;

        internal GlintClock(bool setsShaderTime)
        {
            SetsShaderTime = setsShaderTime;
        }

        /// <summary>
        /// Seconds this clock has advanced: the sum of its step deltas times <see cref="TimeScale"/>, not counting steps
        /// while <see cref="Paused"/>, regardless of groups. For loops, particles and shaders.
        /// </summary>
        public double Time { get; private set; }

        /// <summary>
        /// While true, steps advance nothing: no motion, no <see cref="Time"/>, no <c>_GlintTime</c>. Everything on the clock
        /// freezes together (tweens, keyframes, sequences, transitions, and anything that reads <see cref="Time"/>, such as
        /// particles) and resumes where it was. <see cref="GlintGroup.Seek"/> still moves a group while the clock is paused.
        /// </summary>
        public bool Paused { get; set; }

        /// <summary>
        /// Multiplies every step's delta, <see cref="Time"/> included: 0.5 is half speed, 2 double. Defaults to 1. Combines
        /// with each group's <see cref="GlintGroup.TimeScale"/>.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">GL0152: the value is negative or not finite.</exception>
        public float TimeScale
        {
            get => _timeScale;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), GlintErrors.Format("GL0152", "The clock's TimeScale must be finite and zero or more."));
                }

                _timeScale = value;
            }
        }

        /// <summary>When on, motions with <see cref="Reduced.Instant"/> jump to their end state once their delay has passed.</summary>
        public bool ReducedMotion { get; set; }

        /// <summary>When on, every step sets the global shader float <c>_GlintTime</c> to <see cref="Time"/>. On for <see cref="GlintMotion.Clock"/>, off for manual clocks.</summary>
        public bool SetsShaderTime { get; set; }

        /// <summary>
        /// The longest delta, in seconds, that one automatic step of <see cref="GlintMotion.Clock"/> (player loop or
        /// editor update) advances. A frame after a hitch, a breakpoint or an unfocused editor is clamped to it, so motion
        /// resumes where it was instead of jumping. Explicit <see cref="Step"/>, <see cref="Advance"/> and
        /// <see cref="Settle"/> calls are never clamped. Defaults to <see cref="DefaultMaxAutoStep"/>.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">GL0150: the value is not a finite number above zero.</exception>
        public float MaxAutoStep
        {
            get => _maxAutoStep;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), GlintErrors.Format("GL0150", "MaxAutoStep must be a finite number of seconds above zero."));
                }

                _maxAutoStep = value;
            }
        }

        /// <summary>Motions on this clock that have not finished, including pending and held ones.</summary>
        public int ActiveCount { get; private set; }

        internal int JoinStep => _inStep ? _stepIndex - (_joinNow > 0 ? 1 : 0) : _stepIndex;

        /// <summary>Creates a clock that only moves when stepped. Point elements at it with <c>root.SetGlintClock(clock)</c>.</summary>
        /// <returns>The clock.</returns>
        public static GlintClock Manual() => new GlintClock(false);

        /// <summary>Gets or creates the named group on this clock.</summary>
        /// <param name="name">The group name.</param>
        /// <returns>The group.</returns>
        public GlintGroup Group(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentException(GlintErrors.Format("GL0160", "A group needs a non-empty name."), nameof(name));
            }

            if (!_groups.TryGetValue(name, out GlintGroup? group))
            {
                group = new GlintGroup(this, name);
                _groups.Add(name, group);
            }

            return group;
        }

        /// <summary>
        /// Advances every motion by <paramref name="delta"/> seconds times <see cref="TimeScale"/>; does nothing while
        /// <see cref="Paused"/>.
        /// </summary>
        /// <param name="delta">Seconds, zero or more.</param>
        public void Step(float delta)
        {
            if (!(delta >= 0f) || float.IsInfinity(delta))
            {
                throw new ArgumentOutOfRangeException(nameof(delta), GlintErrors.Format("GL0150", "Step needs a finite delta of zero or more seconds."));
            }

            CheckNotInStep();
            if (Paused)
            {
                return;
            }

            delta *= _timeScale;
            foreach (GlintGroup group in _groups.Values)
            {
                if (!group.Paused)
                {
                    group.AddTime(delta * group.TimeScale);
                }
            }

            Run(delta, null);
        }

        /// <summary>Steps only the motions of <paramref name="only"/> by <paramref name="delta"/> group seconds, ignoring pauses and scales.</summary>
        internal void StepGroup(GlintGroup only, float delta)
        {
            CheckNotInStep();
            Run(delta, only);
        }

        private void CheckNotInStep()
        {
            if (_inStep)
            {
                throw new InvalidOperationException(GlintErrors.Format("GL0151", "Step was called from inside a step (a motion callback). Step the clock from outside motion callbacks."));
            }
        }

        private void Run(float delta, GlintGroup? only)
        {
            if (_dirty)
            {
                Compact();
            }

            _inStep = true;
            _stepIndex++;
            try
            {
                if (only == null)
                {
                    Time += delta;
                    if (SetsShaderTime)
                    {
                        Shader.SetGlobalFloat(_shaderTimeId, ShaderTime(Time));
                    }
                }

                for (int i = 0; i < _motions.Count; i++)
                {
                    Motion motion = _motions[i];
                    if (motion.State == MotionState.Done || motion.Held || motion.ReadyStep >= _stepIndex)
                    {
                        continue;
                    }

                    float scaled = delta;
                    GlintGroup? group = motion.Group;
                    if (only != null)
                    {
                        if (group != only)
                        {
                            continue;
                        }
                    }
                    else if (group != null)
                    {
                        if (group.Paused)
                        {
                            continue;
                        }

                        scaled *= group.TimeScale;
                    }

                    motion.State = MotionState.Running;
                    try
                    {
                        motion.Tick(scaled);
                    }
                    catch (Exception exception)
                    {
                        GlintLog.Exception(exception, motion);
                        motion.Finish(false);
                    }
                }
            }
            finally
            {
                _inStep = false;
                Compact();
            }
        }

        /// <summary>
        /// Steps <paramref name="seconds"/> in frames of <paramref name="frame"/> seconds (the last one shorter if needed), as
        /// a capture does. Each frame goes through <see cref="Step"/>, so <see cref="Paused"/> and <see cref="TimeScale"/> apply.
        /// </summary>
        /// <param name="seconds">Total seconds.</param>
        /// <param name="frame">Frame length; defaults to 1/60 s.</param>
        public void Advance(float seconds, float frame = 1f / 60f)
        {
            CheckFrame(frame);
            CheckTime(seconds, nameof(seconds));
            double left = seconds;
            while (left > 1e-6)
            {
                float delta = (float)Math.Min(left, frame);
                Step(delta);
                left -= delta;
            }
        }

        /// <summary>Steps in frames until no motion is active, for at most <paramref name="maxSeconds"/>.</summary>
        /// <param name="maxSeconds">Upper bound; infinite loops, paused groups and a paused clock never settle.</param>
        /// <param name="frame">Frame length; defaults to 1/60 s.</param>
        /// <returns>True when every motion finished within the bound.</returns>
        public bool Settle(float maxSeconds = 10f, float frame = 1f / 60f)
        {
            CheckFrame(frame);
            CheckTime(maxSeconds, nameof(maxSeconds));
            double spent = 0d;
            while (ActiveCount > 0)
            {
                if (spent >= maxSeconds - 1e-6)
                {
                    return false;
                }

                Step(frame);
                spent += frame;
            }

            return true;
        }

        /// <summary>Tweens a value from <paramref name="from"/> to <paramref name="to"/>, calling <paramref name="apply"/> every step.</summary>
        /// <param name="from">Start value.</param>
        /// <param name="to">End value.</param>
        /// <param name="duration">Seconds.</param>
        /// <param name="apply">Receives the value.</param>
        /// <returns>A builder for further options.</returns>
        public MotionBuilder Tween(float from, float to, float duration, Action<float> apply)
        {
            if (apply == null)
            {
                throw new ArgumentNullException(nameof(apply), GlintErrors.Format("GL0130", "Tween needs an apply callback."));
            }

            TweenMotion motion = RentTween(duration);
            motion.AddCustom(from, to, apply);
            Add(motion);
            return new MotionBuilder(motion);
        }

        /// <summary>A handle that finishes after <paramref name="seconds"/>; awaitable. Waits keep their time under reduced motion.</summary>
        /// <param name="seconds">Seconds to wait.</param>
        /// <returns>The handle.</returns>
        public MotionHandle Wait(float seconds)
        {
            TweenMotion motion = RentTween(seconds);
            motion.Reduced = Reduced.Keep;
            Add(motion);
            return new MotionHandle(motion, motion.Version);
        }

        /// <summary>Starts a sequence on this clock; see <see cref="BrunoCPF.Glint.Sequence"/>.</summary>
        /// <returns>The sequence.</returns>
        public Sequence Sequence() => new Sequence(this);

        /// <summary>Cancels every motion on this clock.</summary>
        public void CancelAll()
        {
            int count = _motions.Count;
            for (int i = 0; i < count && i < _motions.Count; i++)
            {
                _motions[i].Finish(false);
            }
        }

        /// <summary>Cancels every motion and sets <see cref="Time"/> back to zero, so a capture starts from the same state.</summary>
        public void Reset()
        {
            CancelAll();
            Time = 0d;
            foreach (GlintGroup group in _groups.Values)
            {
                group.ResetTime();
            }
            if (SetsShaderTime)
            {
                Shader.SetGlobalFloat(_shaderTimeId, 0f);
            }
        }

        /// <summary>Plain text listing every active motion, one per line, for debugging and coding agents.</summary>
        /// <returns>The description.</returns>
        public string Describe()
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("GlintClock t=").Append(Motion.Number(Time)).Append("s, ")
                .Append(ActiveCount.ToString(CultureInfo.InvariantCulture)).Append(" active");
            if (ReducedMotion)
            {
                builder.Append(", reduced motion on");
            }

            if (Paused)
            {
                builder.Append(", paused");
            }

            if (_timeScale != 1f)
            {
                builder.Append(", time scale ").Append(Motion.Number(_timeScale));
            }

            for (int i = 0; i < _motions.Count; i++)
            {
                Motion motion = _motions[i];
                if (motion.State != MotionState.Done)
                {
                    builder.Append('\n');
                    motion.Describe(builder);
                }
            }

            return builder.ToString();
        }

        /// <summary><paramref name="time"/> wrapped to <see cref="ShaderTimePeriod"/>, as sent to <c>_GlintTime</c>.</summary>
        internal static float ShaderTime(double time) => (float)(time % ShaderTimePeriod);

        /// <summary>Steps by an automatic frame delta, clamped to <see cref="MaxAutoStep"/>.</summary>
        internal void AutoStep(float delta)
        {
            if (!(delta >= 0f))
            {
                delta = 0f;
            }

            Step(Math.Min(delta, _maxAutoStep));
        }

        internal static float CheckTime(float seconds, string name)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(name, GlintErrors.Format("GL0105", "Durations and delays must be finite and zero or more seconds."));
            }

            return seconds;
        }

        /// <summary>A delay: finite, any sign. A negative delay starts the motion that many seconds in, as in CSS.</summary>
        internal static float CheckDelay(float seconds, string name)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(name, GlintErrors.Format("GL0105", "Delays must be finite seconds; a negative delay starts the motion partway through."));
            }

            return seconds;
        }

        internal TweenMotion RentTween(float duration)
        {
            CheckTime(duration, nameof(duration));
            TweenMotion motion = _tweenPool.Count > 0 ? _tweenPool.Pop() : new TweenMotion();
            motion.Duration = duration;
            motion.Ease = BrunoCPF.Glint.Ease.Out;
            return motion;
        }

        internal KeyframesMotion RentKeyframes() => _keyframesPool.Count > 0 ? _keyframesPool.Pop() : new KeyframesMotion();

        internal void ReturnTween(TweenMotion motion) => _tweenPool.Push(motion);

        internal void ReturnKeyframes(KeyframesMotion motion) => _keyframesPool.Push(motion);

        internal void Add(Motion motion)
        {
            motion.Clock = this;
            motion.Id = ++_nextId;
            motion.State = MotionState.Pending;
            motion.ReadyStep = JoinStep;
            _motions.Add(motion);
            ActiveCount++;
            if (motion.Target != null)
            {
                ElementTracker.Track(motion.Target, this);
            }
        }

        /// <summary>Moves a pending motion from its clock to this one.</summary>
        internal void Adopt(Motion motion)
        {
            GlintClock old = motion.Clock;
            if (old == this)
            {
                return;
            }

            old._motions.Remove(motion);
            old.ActiveCount--;
            Add(motion);
        }

        internal void OnFinished()
        {
            ActiveCount--;
            _dirty = true;
        }

        internal void BeginJoinNow() => _joinNow++;

        internal void EndJoinNow() => _joinNow--;

        /// <summary>
        /// Takes the channels of <paramref name="motion"/> away from older running tweens on the same element, and from
        /// an older run of the same <see cref="Keyframes"/> (a restart), as a new CSS transition replaces the running one.
        /// Other keyframes animations stay and are only covered while <paramref name="motion"/> shows (see
        /// <see cref="Relayer"/>). A motion left with no channels is cancelled.
        /// </summary>
        internal void Overwrite(Motion motion)
        {
            if (motion.Target == null || motion.Channels == 0)
            {
                return;
            }

            for (int i = 0; i < _motions.Count; i++)
            {
                Motion other = _motions[i];
                if (other == motion || other.State == MotionState.Done || !other.Begun || other.Target != motion.Target || (other.Channels & motion.Channels) == 0)
                {
                    continue;
                }

                bool replaces = other is TweenMotion
                    || (other is KeyframesMotion older && motion is KeyframesMotion newer && older.Keyframes == newer.Keyframes);
                if (!replaces)
                {
                    continue;
                }

                other.Channels &= ~motion.Channels;
                if (other.Channels == 0 && !other.HasCustom)
                {
                    other.Finish(false);
                }
            }
        }

        internal int NextLayer() => ++_nextLayer;

        /// <summary>
        /// Recomputes which channels each motion on <paramref name="target"/> may write: on a channel several motions
        /// drive, the one that started writing last (highest <see cref="Motion.Layer"/>) shows, like the last animation in
        /// a CSS <c>animation</c> list. A motion that is no longer covered on a channel writes its last frame again at once,
        /// so a layer that ends or is cancelled reveals the one below in the same frame.
        /// </summary>
        internal void Relayer(VisualElement? target)
        {
            if (target == null)
            {
                return;
            }

            for (int i = 0; i < _motions.Count; i++)
            {
                Motion motion = _motions[i];
                if (motion.Target != target || motion.State == MotionState.Done)
                {
                    continue;
                }

                if (motion.Layer == 0)
                {
                    motion.Covered = 0;
                    continue;
                }

                // Insertion sort by layer, highest first; an element has a handful of motions at most.
                int at = _layers.Count;
                _layers.Add(motion);
                while (at > 0 && _layers[at - 1].Layer < motion.Layer)
                {
                    _layers[at] = _layers[at - 1];
                    at--;
                }

                _layers[at] = motion;
            }

            int covered = 0;
            for (int i = 0; i < _layers.Count; i++)
            {
                Motion motion = _layers[i];
                int before = motion.Covered;
                motion.Covered = covered & motion.Channels;
                covered |= motion.Channels;
                if ((before & ~motion.Covered) != 0)
                {
                    motion.RewriteStyle();
                }
            }

            _layers.Clear();
        }

        /// <summary>
        /// A forwards fill keeps showing over the layers below it: those lose its channels for good, and one left with no
        /// channels is cancelled.
        /// </summary>
        internal void TakeBelow(Motion motion)
        {
            for (int i = 0; i < _motions.Count; i++)
            {
                Motion other = _motions[i];
                if (other == motion || other.State == MotionState.Done || other.Target != motion.Target || other.Layer == 0
                    || other.Layer > motion.Layer || (other.Channels & motion.Channels) == 0)
                {
                    continue;
                }

                other.Channels &= ~motion.Channels;
                if (other.Channels == 0 && !other.HasCustom)
                {
                    other.Finish(false);
                }
            }
        }

        /// <summary>The style channels that motions other than <paramref name="except"/> write on <paramref name="target"/> now (started, not finished).</summary>
        internal int ApplyingChannelsOn(VisualElement target, Motion except)
        {
            int channels = 0;
            for (int i = 0; i < _motions.Count; i++)
            {
                Motion other = _motions[i];
                if (other != except && other.State != MotionState.Done && other.Target == target && other.Layer != 0)
                {
                    channels |= other.Channels;
                }
            }

            return channels;
        }

        /// <summary>The style channels that motions other than <paramref name="except"/> drive on <paramref name="target"/>.</summary>
        internal int ChannelsOn(VisualElement target, Motion except)
        {
            int channels = 0;
            for (int i = 0; i < _motions.Count; i++)
            {
                Motion other = _motions[i];
                if (other != except && other.State != MotionState.Done && other.Target == target)
                {
                    channels |= other.Channels;
                }
            }

            return channels;
        }

        internal int CountIn(GlintGroup group)
        {
            int count = 0;
            for (int i = 0; i < _motions.Count; i++)
            {
                if (_motions[i].Group == group && _motions[i].State != MotionState.Done)
                {
                    count++;
                }
            }

            return count;
        }

        internal void CancelIn(GlintGroup group)
        {
            int count = _motions.Count;
            for (int i = 0; i < count && i < _motions.Count; i++)
            {
                if (_motions[i].Group == group)
                {
                    _motions[i].Finish(false);
                }
            }
        }

        internal int Stop(VisualElement target, bool complete)
        {
            int stopped = 0;
            int count = _motions.Count;
            for (int i = 0; i < count && i < _motions.Count; i++)
            {
                Motion motion = _motions[i];
                if (motion.Target != target || motion.State == MotionState.Done)
                {
                    continue;
                }

                stopped++;
                if (complete)
                {
                    motion.CompleteNow();
                }
                else
                {
                    motion.Finish(false);
                }
            }

            return stopped;
        }

        internal bool HasMotionOn(VisualElement target)
        {
            for (int i = 0; i < _motions.Count; i++)
            {
                if (_motions[i].Target == target && _motions[i].State != MotionState.Done)
                {
                    return true;
                }
            }

            return false;
        }

        internal static void CheckFrame(float frame)
        {
            if (!(frame > 0f) || float.IsInfinity(frame))
            {
                throw new ArgumentOutOfRangeException(nameof(frame), GlintErrors.Format("GL0150", "The frame length must be a finite number of seconds above zero."));
            }
        }

        private void Compact()
        {
            if (_inStep)
            {
                return;
            }

            _dirty = false;
            int write = 0;
            int count = _motions.Count;
            for (int read = 0; read < count; read++)
            {
                Motion motion = _motions[read];
                if (motion.State == MotionState.Done)
                {
                    motion.Recycle();
                    continue;
                }

                _motions[write++] = motion;
            }

            if (write < count)
            {
                _motions.RemoveRange(write, count - write);
            }
        }
    }
}

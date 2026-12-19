using System;
using System.Runtime.CompilerServices;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// A reference to a running motion: check it, cancel it, complete it or <c>await</c> it. A handle to a finished
    /// motion is inactive and every call on it does nothing. <c>default</c> is an inactive handle.
    /// </summary>
    public readonly struct MotionHandle : IEquatable<MotionHandle>
    {
        private readonly Motion? _motion;
        private readonly int _version;

        internal MotionHandle(Motion motion, int version)
        {
            _motion = motion;
            _version = version;
        }

        /// <summary>An inactive handle.</summary>
        public static MotionHandle None => default;

        /// <summary>True while the motion is pending, held, in its delay or running.</summary>
        public bool IsActive => Live != null;

        internal Motion? Live => _motion != null && _motion.Version == _version ? _motion : null;

        /// <summary>
        /// The motion's playback rate: 2 plays twice as fast, 0.5 half as fast, 0 holds it. Changing it keeps the motion's
        /// place (it does not restart), like the Web Animations <c>playbackRate</c>; it combines with its group's and clock's
        /// <c>TimeScale</c>. Defaults to 1. Has no effect on a sequence or a <c>Stagger</c> handle (they follow their
        /// children; give those a <see cref="GlintGroup"/> instead). An inactive handle reads 1 and ignores writes.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">GL0152: the value is negative or not finite.</exception>
        public float TimeScale
        {
            get => Live?.TimeScale ?? 1f;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), GlintErrors.Format("GL0152", "A motion's TimeScale must be finite and zero or more."));
                }

                Motion? motion = Live;
                if (motion != null)
                {
                    motion.TimeScale = value;
                }
            }
        }

        /// <summary>Stops the motion where it is. Inline styles stay as last written; <c>OnComplete</c> does not run; awaiters resume.</summary>
        public void Cancel() => Live?.Finish(false);

        /// <summary>Jumps to the end now: writes the final frame, applies the fill mode, runs <c>OnComplete</c> and resumes awaiters.
        /// An infinite loop ends at the end of its current iteration.</summary>
        public void Complete() => Live?.CompleteNow();

        /// <summary>Lets <c>await handle;</c> resume when the motion finishes, completed or cancelled. Continuations run on the clock step.</summary>
        /// <returns>The awaiter.</returns>
        public MotionAwaiter GetAwaiter() => new MotionAwaiter(this);

        /// <inheritdoc/>
        public bool Equals(MotionHandle other) => ReferenceEquals(_motion, other._motion) && _version == other._version;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is MotionHandle other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(_motion, _version);

        /// <summary>One line describing the motion, the same as a line of <see cref="GlintClock.Describe"/>.</summary>
        /// <returns>The description.</returns>
        public override string ToString()
        {
            Motion? motion = Live;
            return motion == null ? "MotionHandle (inactive)" : motion.DescribeLine();
        }

        /// <summary>Compares handles.</summary>
        /// <param name="left">First.</param>
        /// <param name="right">Second.</param>
        /// <returns>True when both refer to the same run.</returns>
        public static bool operator ==(MotionHandle left, MotionHandle right) => left.Equals(right);

        /// <summary>Compares handles.</summary>
        /// <param name="left">First.</param>
        /// <param name="right">Second.</param>
        /// <returns>True when they refer to different runs.</returns>
        public static bool operator !=(MotionHandle left, MotionHandle right) => !left.Equals(right);
    }

    /// <summary>Awaiter for <see cref="MotionHandle"/>. Not used directly.</summary>
    public readonly struct MotionAwaiter : INotifyCompletion
    {
        private readonly MotionHandle _handle;

        internal MotionAwaiter(MotionHandle handle)
        {
            _handle = handle;
        }

        /// <summary>True once the motion has finished.</summary>
        public bool IsCompleted => !_handle.IsActive;

        /// <summary>Registers the continuation; it runs when the motion finishes, or now if it already has.</summary>
        /// <param name="continuation">The continuation.</param>
        public void OnCompleted(Action continuation)
        {
            Motion? motion = _handle.Live;
            if (motion == null)
            {
                continuation();
                return;
            }

            motion.AddContinuation(continuation);
        }

        /// <summary>Ends the await. Returns nothing; check <see cref="MotionHandle.IsActive"/> beforehand if you need to know.</summary>
        public void GetResult()
        {
        }
    }
}

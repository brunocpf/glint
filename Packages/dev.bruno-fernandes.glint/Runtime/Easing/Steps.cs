using System;
using System.Globalization;

namespace BrunoCPF.Glint
{
    /// <summary>A CSS <c>steps(count, position)</c> timing function. Converts implicitly to <see cref="Easing"/>.</summary>
    public readonly struct Steps : IEquatable<Steps>
    {
        /// <summary>Creates <paramref name="count"/> equal steps with jumps at <paramref name="position"/>.</summary>
        /// <param name="count">Number of steps: at least 1, or at least 2 for <see cref="StepPosition.JumpNone"/>.</param>
        /// <param name="position">Where the jumps fall; CSS defaults to <see cref="StepPosition.JumpEnd"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException">GL0111: the count is too small for the position.</exception>
        public Steps(int count, StepPosition position = StepPosition.JumpEnd)
        {
            if (count < 1 || (position == StepPosition.JumpNone && count < 2))
            {
                throw new ArgumentOutOfRangeException(nameof(count), GlintErrors.Format("GL0111", "steps() needs a count of at least 1, or at least 2 with jump-none."));
            }

            Count = count;
            Position = position;
        }

        /// <summary>Number of steps.</summary>
        public int Count { get; }

        /// <summary>Where the jumps fall.</summary>
        public StepPosition Position { get; }

        /// <summary>The stepped progress at <paramref name="t"/>, following the CSS Easing Functions step algorithm.</summary>
        /// <param name="t">Input progress, 0..1.</param>
        /// <returns>The output progress, a multiple of 1 / jumps.</returns>
        public float Evaluate(float t)
        {
            int count = Math.Max(Count, 1);
            int step = (int)MathF.Floor(t * count);
            if (Position == StepPosition.JumpStart || Position == StepPosition.JumpBoth)
            {
                step++;
            }

            int jumps = Position switch
            {
                StepPosition.JumpBoth => count + 1,
                StepPosition.JumpNone => count - 1,
                _ => count,
            };
            if (t >= 0f && step < 0)
            {
                step = 0;
            }

            if (t <= 1f && step > jumps)
            {
                step = jumps;
            }

            return jumps <= 0 ? (t >= 1f ? 1f : 0f) : (float)step / jumps;
        }

        /// <inheritdoc/>
        public bool Equals(Steps other) => Count == other.Count && Position == other.Position;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Steps other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Count, (int)Position);

        /// <summary>The CSS text, for example <c>steps(4, jump-end)</c>.</summary>
        /// <returns>The CSS text.</returns>
        public override string ToString()
        {
            string position = Position switch
            {
                StepPosition.JumpStart => "jump-start",
                StepPosition.JumpNone => "jump-none",
                StepPosition.JumpBoth => "jump-both",
                _ => "jump-end",
            };
            return "steps(" + Count.ToString(CultureInfo.InvariantCulture) + ", " + position + ")";
        }

        /// <summary>Compares two step functions.</summary>
        /// <param name="left">First.</param>
        /// <param name="right">Second.</param>
        /// <returns>True when equal.</returns>
        public static bool operator ==(Steps left, Steps right) => left.Equals(right);

        /// <summary>Compares two step functions.</summary>
        /// <param name="left">First.</param>
        /// <param name="right">Second.</param>
        /// <returns>True when different.</returns>
        public static bool operator !=(Steps left, Steps right) => !left.Equals(right);
    }
}

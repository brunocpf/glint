using System;
using System.Globalization;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// A CSS <c>cubic-bezier(x1, y1, x2, y2)</c> timing curve. X values must lie in 0..1; Y values may overshoot.
    /// Converts implicitly to <see cref="Easing"/>, so any API that takes an easing accepts it.
    /// </summary>
    public readonly struct CubicBezier : IEquatable<CubicBezier>
    {
        /// <summary>Creates the curve with control points (<paramref name="x1"/>, <paramref name="y1"/>) and (<paramref name="x2"/>, <paramref name="y2"/>).</summary>
        /// <exception cref="ArgumentOutOfRangeException">GL0110: an X value is outside 0..1 or a value is not finite.</exception>
        public CubicBezier(float x1, float y1, float x2, float y2)
        {
            if (!(x1 >= 0f && x1 <= 1f) || !(x2 >= 0f && x2 <= 1f) || float.IsNaN(y1) || float.IsInfinity(y1) || float.IsNaN(y2) || float.IsInfinity(y2))
            {
                throw new ArgumentOutOfRangeException(nameof(x1), GlintErrors.Format("GL0110", "cubic-bezier X values must be within 0..1 and every value finite."));
            }

            X1 = x1;
            Y1 = y1;
            X2 = x2;
            Y2 = y2;
        }

        /// <summary>CSS <c>linear</c>: <c>cubic-bezier(0, 0, 1, 1)</c>.</summary>
        public static CubicBezier Linear => new CubicBezier(0f, 0f, 1f, 1f);

        /// <summary>CSS <c>ease</c>: <c>cubic-bezier(0.25, 0.1, 0.25, 1)</c>, the CSS default timing function.</summary>
        public static CubicBezier Ease => new CubicBezier(0.25f, 0.1f, 0.25f, 1f);

        /// <summary>CSS <c>ease-in</c>: <c>cubic-bezier(0.42, 0, 1, 1)</c>.</summary>
        public static CubicBezier EaseIn => new CubicBezier(0.42f, 0f, 1f, 1f);

        /// <summary>CSS <c>ease-out</c>: <c>cubic-bezier(0, 0, 0.58, 1)</c>.</summary>
        public static CubicBezier EaseOut => new CubicBezier(0f, 0f, 0.58f, 1f);

        /// <summary>CSS <c>ease-in-out</c>: <c>cubic-bezier(0.42, 0, 0.58, 1)</c>.</summary>
        public static CubicBezier EaseInOut => new CubicBezier(0.42f, 0f, 0.58f, 1f);

        /// <summary>X of the first control point.</summary>
        public float X1 { get; }

        /// <summary>Y of the first control point.</summary>
        public float Y1 { get; }

        /// <summary>X of the second control point.</summary>
        public float X2 { get; }

        /// <summary>Y of the second control point.</summary>
        public float Y2 { get; }

        /// <summary>Same as the constructor, written like the CSS function: <c>CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f)</c>.</summary>
        /// <param name="x1">X of the first control point (0..1).</param>
        /// <param name="y1">Y of the first control point.</param>
        /// <param name="x2">X of the second control point (0..1).</param>
        /// <param name="y2">Y of the second control point.</param>
        /// <returns>The curve.</returns>
        public static CubicBezier Css(float x1, float y1, float x2, float y2) => new CubicBezier(x1, y1, x2, y2);

        /// <summary>Progress at time <paramref name="t"/> (0..1). The result may leave 0..1 when the curve overshoots.</summary>
        /// <param name="t">Input progress; values outside 0..1 clamp to the ends.</param>
        /// <returns>The eased progress.</returns>
        public float Evaluate(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            if (X1 == Y1 && X2 == Y2)
            {
                return t;
            }

            float u = t;
            for (int i = 0; i < 8; i++)
            {
                float error = Sample(X1, X2, u) - t;
                if (MathF.Abs(error) < 1e-6f)
                {
                    return Sample(Y1, Y2, u);
                }

                float slope = Slope(X1, X2, u);
                if (MathF.Abs(slope) < 1e-6f)
                {
                    break;
                }

                u -= error / slope;
            }

            float low = 0f;
            float high = 1f;
            u = t;
            for (int i = 0; i < 30; i++)
            {
                if (Sample(X1, X2, u) < t)
                {
                    low = u;
                }
                else
                {
                    high = u;
                }

                u = (low + high) * 0.5f;
            }

            return Sample(Y1, Y2, u);
        }

        /// <inheritdoc/>
        public bool Equals(CubicBezier other) => X1 == other.X1 && Y1 == other.Y1 && X2 == other.X2 && Y2 == other.Y2;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is CubicBezier other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(X1, Y1, X2, Y2);

        /// <summary>The CSS text, for example <c>cubic-bezier(0.2, 0.8, 0.2, 1)</c>.</summary>
        /// <returns>The CSS text.</returns>
        public override string ToString() =>
            "cubic-bezier(" + Num(X1) + ", " + Num(Y1) + ", " + Num(X2) + ", " + Num(Y2) + ")";

        /// <summary>Compares two curves by their control points.</summary>
        /// <param name="left">First curve.</param>
        /// <param name="right">Second curve.</param>
        /// <returns>True when equal.</returns>
        public static bool operator ==(CubicBezier left, CubicBezier right) => left.Equals(right);

        /// <summary>Compares two curves by their control points.</summary>
        /// <param name="left">First curve.</param>
        /// <param name="right">Second curve.</param>
        /// <returns>True when different.</returns>
        public static bool operator !=(CubicBezier left, CubicBezier right) => !left.Equals(right);

        internal static string Num(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

        private static float Sample(float a, float b, float u)
        {
            float v = 1f - u;
            return (3f * v * v * u * a) + (3f * v * u * u * b) + (u * u * u);
        }

        private static float Slope(float a, float b, float u)
        {
            float v = 1f - u;
            return (3f * v * v * a) + (6f * v * u * (b - a)) + (3f * u * u * (1f - b));
        }
    }
}

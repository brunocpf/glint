using System;
using System.Globalization;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// A timing function: linear, a <see cref="CubicBezier"/>, <see cref="Steps"/>, or a custom function. Every Glint
    /// API takes this one type; cubic-bezier and steps values convert implicitly. <c>default(Easing)</c> is linear.
    /// <see cref="Parse"/> reads CSS timing-function text such as <c>"ease-in-out"</c> or <c>"steps(4, jump-end)"</c>.
    /// </summary>
    public readonly struct Easing : IEquatable<Easing>
    {
        private readonly Kind _kind;
        private readonly CubicBezier _bezier;
        private readonly Steps _steps;
        private readonly Func<float, float>? _function;
        private readonly string? _name;

        private Easing(Kind kind, CubicBezier bezier, Steps steps, Func<float, float>? function, string? name)
        {
            _kind = kind;
            _bezier = bezier;
            _steps = steps;
            _function = function;
            _name = name;
        }

        private enum Kind
        {
            Linear,
            Bezier,
            Steps,
            Function,
        }

        /// <summary>Linear progress, the same as <c>default(Easing)</c>.</summary>
        public static Easing Linear => default;

        /// <summary>True for a linear easing.</summary>
        public bool IsLinear => _kind == Kind.Linear;

        /// <summary>Wraps a custom function of progress (0..1 in; the result may overshoot).</summary>
        /// <param name="function">The function. It must not allocate if the motion is meant to be allocation-free.</param>
        /// <param name="name">Name shown by <see cref="ToString"/> and <see cref="GlintClock.Describe"/>.</param>
        /// <returns>The easing.</returns>
        /// <exception cref="ArgumentNullException">GL0130: <paramref name="function"/> is null.</exception>
        public static Easing Custom(Func<float, float> function, string? name = null)
        {
            if (function == null)
            {
                throw new ArgumentNullException(nameof(function), GlintErrors.Format("GL0130", "Easing.Custom needs a function."));
            }

            return new Easing(Kind.Function, default, default, function, name);
        }

        /// <summary>Reads CSS timing-function text: <c>linear</c>, <c>ease</c>, <c>ease-in</c>, <c>ease-out</c>,
        /// <c>ease-in-out</c>, <c>step-start</c>, <c>step-end</c>, <c>cubic-bezier(x1, y1, x2, y2)</c> or
        /// <c>steps(n[, position])</c>. Case and whitespace are ignored.</summary>
        /// <param name="css">The text.</param>
        /// <returns>The easing.</returns>
        /// <exception cref="FormatException">GL0112: the text is not a supported timing function.</exception>
        public static Easing Parse(string css)
        {
            if (TryParse(css, out Easing easing))
            {
                return easing;
            }

            throw new FormatException(GlintErrors.Format("GL0112", "'" + css + "' is not a supported CSS timing function (linear, ease, ease-in, ease-out, ease-in-out, step-start, step-end, cubic-bezier(), steps())."));
        }

        /// <summary>Like <see cref="Parse"/>, returning false instead of throwing.</summary>
        /// <param name="css">The text.</param>
        /// <param name="easing">The easing, or linear when the text is not valid.</param>
        /// <returns>True when the text was valid.</returns>
        public static bool TryParse(string? css, out Easing easing)
        {
            easing = default;
            if (css == null)
            {
                return false;
            }

            string text = css.Trim().ToLowerInvariant();
            switch (text)
            {
                case "linear":
                    return true;
                case "ease":
                    easing = CubicBezier.Ease;
                    return true;
                case "ease-in":
                    easing = CubicBezier.EaseIn;
                    return true;
                case "ease-out":
                    easing = CubicBezier.EaseOut;
                    return true;
                case "ease-in-out":
                    easing = CubicBezier.EaseInOut;
                    return true;
                case "step-start":
                    easing = new Steps(1, StepPosition.JumpStart);
                    return true;
                case "step-end":
                    easing = new Steps(1, StepPosition.JumpEnd);
                    return true;
            }

            if (!TryArguments(text, "cubic-bezier", out string[] args))
            {
                if (!TryArguments(text, "steps", out args) || args.Length < 1 || args.Length > 2)
                {
                    return false;
                }

                if (!int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int count))
                {
                    return false;
                }

                StepPosition position = StepPosition.JumpEnd;
                if (args.Length == 2)
                {
                    switch (args[1])
                    {
                        case "jump-start":
                        case "start":
                            position = StepPosition.JumpStart;
                            break;
                        case "jump-end":
                        case "end":
                            position = StepPosition.JumpEnd;
                            break;
                        case "jump-none":
                            position = StepPosition.JumpNone;
                            break;
                        case "jump-both":
                            position = StepPosition.JumpBoth;
                            break;
                        default:
                            return false;
                    }
                }

                if (count < 1 || (position == StepPosition.JumpNone && count < 2))
                {
                    return false;
                }

                easing = new Steps(count, position);
                return true;
            }

            if (args.Length != 4)
            {
                return false;
            }

            float[] values = new float[4];
            for (int i = 0; i < 4; i++)
            {
                // Overflowing text such as 1e999 parses to infinity on newer runtimes; CSS needs finite numbers.
                if (!float.TryParse(args[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]) || float.IsNaN(values[i]) || float.IsInfinity(values[i]))
                {
                    return false;
                }
            }

            if (values[0] < 0f || values[0] > 1f || values[2] < 0f || values[2] > 1f)
            {
                return false;
            }

            easing = new CubicBezier(values[0], values[1], values[2], values[3]);
            return true;
        }

        /// <summary>Converts a cubic-bezier curve.</summary>
        /// <param name="bezier">The curve.</param>
        public static implicit operator Easing(CubicBezier bezier) => new Easing(Kind.Bezier, bezier, default, null, null);

        /// <summary>Converts a steps function.</summary>
        /// <param name="steps">The steps.</param>
        public static implicit operator Easing(Steps steps) => new Easing(Kind.Steps, default, steps, null, null);

        /// <summary>Eased progress at <paramref name="t"/> (0..1).</summary>
        /// <param name="t">Input progress.</param>
        /// <returns>Output progress; may overshoot for some curves.</returns>
        public float Evaluate(float t)
        {
            switch (_kind)
            {
                case Kind.Bezier:
                    return _bezier.Evaluate(t);
                case Kind.Steps:
                    return _steps.Evaluate(t);
                case Kind.Function:
                    return _function!(t);
                default:
                    return t;
            }
        }

        /// <inheritdoc/>
        public bool Equals(Easing other) =>
            _kind == other._kind && _bezier.Equals(other._bezier) && _steps.Equals(other._steps) && ReferenceEquals(_function, other._function);

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is Easing other && Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine((int)_kind, _bezier, _steps, _function);

        /// <summary>CSS text (<c>linear</c>, <c>ease</c>, <c>cubic-bezier(...)</c>, <c>steps(...)</c>) or the custom name.</summary>
        /// <returns>The text.</returns>
        public override string ToString()
        {
            switch (_kind)
            {
                case Kind.Bezier:
                    if (_bezier == CubicBezier.Ease)
                    {
                        return "ease";
                    }

                    if (_bezier == CubicBezier.EaseIn)
                    {
                        return "ease-in";
                    }

                    if (_bezier == CubicBezier.EaseOut)
                    {
                        return "ease-out";
                    }

                    if (_bezier == CubicBezier.EaseInOut)
                    {
                        return "ease-in-out";
                    }

                    return _bezier.ToString();
                case Kind.Steps:
                    return _steps.ToString();
                case Kind.Function:
                    return _name ?? "custom";
                default:
                    return "linear";
            }
        }

        /// <summary>Compares two easings.</summary>
        /// <param name="left">First.</param>
        /// <param name="right">Second.</param>
        /// <returns>True when equal.</returns>
        public static bool operator ==(Easing left, Easing right) => left.Equals(right);

        /// <summary>Compares two easings.</summary>
        /// <param name="left">First.</param>
        /// <param name="right">Second.</param>
        /// <returns>True when different.</returns>
        public static bool operator !=(Easing left, Easing right) => !left.Equals(right);

        private static bool TryArguments(string text, string function, out string[] args)
        {
            args = Array.Empty<string>();
            if (!text.StartsWith(function, StringComparison.Ordinal))
            {
                return false;
            }

            string rest = text.Substring(function.Length).TrimStart();
            if (rest.Length < 2 || rest[0] != '(' || rest[rest.Length - 1] != ')')
            {
                return false;
            }

            args = rest.Substring(1, rest.Length - 2).Split(',');
            for (int i = 0; i < args.Length; i++)
            {
                args[i] = args[i].Trim();
            }

            return true;
        }
    }
}

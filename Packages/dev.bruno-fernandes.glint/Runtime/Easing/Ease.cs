using System;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// Named easings. <see cref="Out"/>, <see cref="In"/> and <see cref="InOut"/> are Glint's UI defaults; the rest are
    /// the familiar Sine/Quad/Cubic/Quart/Quint/Expo/Circ/Back families as CSS cubic-bezier curves, plus Bounce and
    /// Elastic as functions. For the CSS keywords use <see cref="CubicBezier"/> presets or <see cref="Easing.Parse"/>.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Ease
    {
        /// <summary>Linear.</summary>
        public static readonly Easing Linear = default;

        /// <summary>CSS <c>ease</c>, the CSS default timing function and the default for keyframes.</summary>
        public static readonly Easing Css = CubicBezier.Ease;

        /// <summary>Glint's entrance curve, <c>cubic-bezier(0.22, 1, 0.36, 1)</c>: fast start, long settle. The default for <c>Animate</c> and fades.</summary>
        public static readonly Easing Out = new CubicBezier(0.22f, 1f, 0.36f, 1f);

        /// <summary>Glint's exit curve, <c>cubic-bezier(0.64, 0, 0.78, 0)</c>: the mirror of <see cref="Out"/>.</summary>
        public static readonly Easing In = new CubicBezier(0.64f, 0f, 0.78f, 0f);

        /// <summary>Glint's move curve, <c>cubic-bezier(0.65, 0, 0.35, 1)</c>.</summary>
        public static readonly Easing InOut = new CubicBezier(0.65f, 0f, 0.35f, 1f);

        /// <summary>Sine in.</summary>
        public static readonly Easing InSine = new CubicBezier(0.12f, 0f, 0.39f, 0f);

        /// <summary>Sine out.</summary>
        public static readonly Easing OutSine = new CubicBezier(0.61f, 1f, 0.88f, 1f);

        /// <summary>Sine in-out.</summary>
        public static readonly Easing InOutSine = new CubicBezier(0.37f, 0f, 0.63f, 1f);

        /// <summary>Quadratic in.</summary>
        public static readonly Easing InQuad = new CubicBezier(0.11f, 0f, 0.5f, 0f);

        /// <summary>Quadratic out.</summary>
        public static readonly Easing OutQuad = new CubicBezier(0.5f, 1f, 0.89f, 1f);

        /// <summary>Quadratic in-out.</summary>
        public static readonly Easing InOutQuad = new CubicBezier(0.45f, 0f, 0.55f, 1f);

        /// <summary>Cubic in.</summary>
        public static readonly Easing InCubic = new CubicBezier(0.32f, 0f, 0.67f, 0f);

        /// <summary>Cubic out.</summary>
        public static readonly Easing OutCubic = new CubicBezier(0.33f, 1f, 0.68f, 1f);

        /// <summary>Cubic in-out.</summary>
        public static readonly Easing InOutCubic = new CubicBezier(0.65f, 0f, 0.35f, 1f);

        /// <summary>Quartic in.</summary>
        public static readonly Easing InQuart = new CubicBezier(0.5f, 0f, 0.75f, 0f);

        /// <summary>Quartic out.</summary>
        public static readonly Easing OutQuart = new CubicBezier(0.25f, 1f, 0.5f, 1f);

        /// <summary>Quartic in-out.</summary>
        public static readonly Easing InOutQuart = new CubicBezier(0.76f, 0f, 0.24f, 1f);

        /// <summary>Quintic in.</summary>
        public static readonly Easing InQuint = new CubicBezier(0.64f, 0f, 0.78f, 0f);

        /// <summary>Quintic out.</summary>
        public static readonly Easing OutQuint = new CubicBezier(0.22f, 1f, 0.36f, 1f);

        /// <summary>Quintic in-out.</summary>
        public static readonly Easing InOutQuint = new CubicBezier(0.83f, 0f, 0.17f, 1f);

        /// <summary>Exponential in.</summary>
        public static readonly Easing InExpo = new CubicBezier(0.7f, 0f, 0.84f, 0f);

        /// <summary>Exponential out.</summary>
        public static readonly Easing OutExpo = new CubicBezier(0.16f, 1f, 0.3f, 1f);

        /// <summary>Exponential in-out.</summary>
        public static readonly Easing InOutExpo = new CubicBezier(0.87f, 0f, 0.13f, 1f);

        /// <summary>Circular in.</summary>
        public static readonly Easing InCirc = new CubicBezier(0.55f, 0f, 1f, 0.45f);

        /// <summary>Circular out.</summary>
        public static readonly Easing OutCirc = new CubicBezier(0f, 0.55f, 0.45f, 1f);

        /// <summary>Circular in-out.</summary>
        public static readonly Easing InOutCirc = new CubicBezier(0.85f, 0f, 0.15f, 1f);

        /// <summary>Back in: pulls back below 0 before moving.</summary>
        public static readonly Easing InBack = new CubicBezier(0.36f, 0f, 0.66f, -0.56f);

        /// <summary>Back out: overshoots 1, then settles.</summary>
        public static readonly Easing OutBack = new CubicBezier(0.34f, 1.56f, 0.64f, 1f);

        /// <summary>Back in-out.</summary>
        public static readonly Easing InOutBack = new CubicBezier(0.68f, -0.6f, 0.32f, 1.6f);

        /// <summary>Bounce out: drops and bounces to rest at 1.</summary>
        public static readonly Easing OutBounce = Easing.Custom(BounceOut, "out-bounce");

        /// <summary>Bounce in.</summary>
        public static readonly Easing InBounce = Easing.Custom(t => 1f - BounceOut(1f - t), "in-bounce");

        /// <summary>Elastic out: overshoots and oscillates into 1.</summary>
        public static readonly Easing OutElastic = Easing.Custom(ElasticOut, "out-elastic");

        /// <summary>CSS <c>steps(count, position)</c>.</summary>
        /// <param name="count">Number of steps.</param>
        /// <param name="position">Where the jumps fall.</param>
        /// <returns>The easing.</returns>
        public static Easing Steps(int count, StepPosition position = StepPosition.JumpEnd) => new Steps(count, position);

        private static float BounceOut(float t)
        {
            const float n = 7.5625f;
            const float d = 2.75f;
            if (t < 1f / d)
            {
                return n * t * t;
            }

            if (t < 2f / d)
            {
                t -= 1.5f / d;
                return (n * t * t) + 0.75f;
            }

            if (t < 2.5f / d)
            {
                t -= 2.25f / d;
                return (n * t * t) + 0.9375f;
            }

            t -= 2.625f / d;
            return (n * t * t) + 0.984375f;
        }

        private static float ElasticOut(float t)
        {
            if (t <= 0f)
            {
                return 0f;
            }

            if (t >= 1f)
            {
                return 1f;
            }

            const float c4 = 2f * MathF.PI / 3f;
            return (MathF.Pow(2f, -10f * t) * MathF.Sin(((t * 10f) - 0.75f) * c4)) + 1f;
        }
    }
}

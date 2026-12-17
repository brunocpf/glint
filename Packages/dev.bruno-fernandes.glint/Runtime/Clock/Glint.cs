using System;
using UnityEngine;

namespace BrunoCPF.Glint
{
    /// <summary>Entry points that need no element: the shared clock, value tweens, waits and sequences.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class Glint
    {
        /// <summary>Default duration in seconds of <c>FadeIn</c> and <c>FadeOut</c>.</summary>
        public const float DefaultDuration = 0.2f;

        /// <summary>Iteration count that never ends, for <c>Play(..., iterations: Glint.Infinite)</c>.</summary>
        public const float Infinite = float.PositiveInfinity;

        private static GlintClock? _clock;

        /// <summary>The shared clock. Stepped once a frame with unscaled time in Play mode and players; never in Edit mode.</summary>
        public static GlintClock Clock => _clock ??= new GlintClock(true);

        /// <summary>When false, the player loop stops stepping <see cref="Clock"/> so you can step it yourself. Defaults to true.</summary>
        public static bool AutoStep { get; set; } = true;

        /// <summary>Tweens a value on the shared clock; see <see cref="GlintClock.Tween"/>.</summary>
        /// <param name="from">Start value.</param>
        /// <param name="to">End value.</param>
        /// <param name="duration">Seconds.</param>
        /// <param name="apply">Receives the value every step.</param>
        /// <returns>A builder for further options.</returns>
        public static MotionBuilder Tween(float from, float to, float duration, Action<float> apply) => Clock.Tween(from, to, duration, apply);

        /// <summary>Waits on the shared clock; see <see cref="GlintClock.Wait"/>.</summary>
        /// <param name="seconds">Seconds.</param>
        /// <returns>An awaitable handle.</returns>
        public static MotionHandle Wait(float seconds) => Clock.Wait(seconds);

        /// <summary>Starts a sequence on the shared clock.</summary>
        /// <returns>The sequence.</returns>
        public static Sequence Sequence() => Clock.Sequence();

        /// <summary>Resets all static state. Runs automatically when entering Play mode (Domain Reload may be disabled).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            _clock = null;
            AutoStep = true;
            GlintExtensions.ResetStatics();
        }
    }
}

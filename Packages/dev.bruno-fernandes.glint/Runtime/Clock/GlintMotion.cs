using System;
using UnityEngine;

namespace BrunoCPF.Glint
{
    /// <summary>Entry points that need no element: the shared clock, value tweens, waits and sequences.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class GlintMotion
    {
        /// <summary>Default duration in seconds of <c>FadeIn</c> and <c>FadeOut</c>.</summary>
        public const float DefaultDuration = 0.2f;

        /// <summary>Iteration count that never ends, for <c>Play(..., iterations: GlintMotion.Infinite)</c>.</summary>
        public const float Infinite = float.PositiveInfinity;

        private static GlintClock? _clock;

        /// <summary>
        /// The shared clock. Stepped once a frame with unscaled time: from the player loop in Play mode and players, and
        /// from the editor update in Edit mode, so editor windows animate too. Each automatic step is clamped to
        /// <see cref="GlintClock.MaxAutoStep"/>. Its motions are cancelled when Play mode starts or ends.
        /// </summary>
        public static GlintClock Clock => _clock ??= new GlintClock(true);

        /// <summary>When false, neither the player loop nor the editor update steps <see cref="Clock"/>, so you can step it yourself. Defaults to true.</summary>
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

        /// <summary>
        /// Resets all static state, cancelling the shared clock's motions first. Runs automatically when Play mode starts
        /// (Domain Reload may be disabled) and, in the editor, when it ends, so motions on play-mode elements never run on
        /// in Edit mode.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            GlintClock? old = _clock;
            _clock = null;
            old?.CancelAll();
            AutoStep = true;
            GlintExtensions.ResetStatics();
            ElementTracker.ResetStatics();
        }
    }
}

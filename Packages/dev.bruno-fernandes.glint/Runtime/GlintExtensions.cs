using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// Motion entry points on <see cref="VisualElement"/>: <c>Animate</c>, <c>FadeIn</c>, <c>FadeOut</c>, <c>Play</c>,
    /// <c>Stagger</c>, stopping, and per-tree clocks. An element that leaves its panel has its motions cancelled, as CSS
    /// does for an element removed from the document; this includes moving it to another parent. Elements that were
    /// never in a panel animate directly.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static class GlintExtensions
    {
        private static ConditionalWeakTable<VisualElement, GlintClock> _clocks = new ConditionalWeakTable<VisualElement, GlintClock>();
        private static int _clockCount;

        /// <summary>Starts a tween on <paramref name="element"/> (on its clock's next step). Chain channels and options on the result.</summary>
        /// <param name="element">The element.</param>
        /// <param name="duration">Seconds.</param>
        /// <returns>The builder; await it or keep its handle.</returns>
        public static MotionBuilder Animate(this VisualElement element, float duration)
        {
            CheckElement(element);
            GlintClock clock = element.GetGlintClock();
            TweenMotion motion = clock.RentTween(duration);
            motion.Target = element;
            clock.Add(motion);
            return new MotionBuilder(motion);
        }

        /// <summary>Fades opacity in to 1 with <see cref="Ease.Out"/>: from 0, or from the current inline opacity if a fade left one. Kept under reduced motion. At the end the opacity returns to its underlying value (Fill None): the inline opacity set before the fades, else USS.</summary>
        /// <param name="element">The element.</param>
        /// <param name="duration">Seconds; defaults to 0.2.</param>
        /// <returns>The builder.</returns>
        public static MotionBuilder FadeIn(this VisualElement element, float duration = GlintMotion.DefaultDuration) =>
            element.Animate(duration).OpacityFromInlineOrZero(1f).Reduced(Reduced.Keep);

        /// <summary>Fades opacity from its current value to 0 with <see cref="Ease.Out"/> and keeps it there (Fill Forwards). Kept under reduced motion.</summary>
        /// <param name="element">The element.</param>
        /// <param name="duration">Seconds; defaults to 0.2.</param>
        /// <returns>The builder.</returns>
        public static MotionBuilder FadeOut(this VisualElement element, float duration = GlintMotion.DefaultDuration) =>
            element.Animate(duration).Opacity(0f).Fill(Fill.Forwards).Reduced(Reduced.Keep);

        /// <summary>
        /// Plays <paramref name="keyframes"/> on <paramref name="element"/>, like a CSS <c>animation</c>. Several animations
        /// on one element run together like a CSS <c>animation</c> list: on a channel two of them drive, the one that started
        /// last shows, and the one below shows again when it ends or is cancelled. Playing the same
        /// <see cref="Keyframes"/> again restarts it instead, and a forwards fill keeps covering the animations below it.
        /// </summary>
        /// <param name="element">The element.</param>
        /// <param name="keyframes">The keyframes.</param>
        /// <param name="duration">Seconds per iteration.</param>
        /// <param name="delay">Seconds before the first iteration. Negative starts the animation that many seconds in, as a
        /// negative CSS <c>animation-delay</c> does: a loop of 2 s with a delay of -0.5 starts a quarter through, with no wait.</param>
        /// <param name="fill">CSS <c>animation-fill-mode</c>.</param>
        /// <param name="iterations">Number of iterations, fractional allowed; <see cref="GlintMotion.Infinite"/> loops forever.</param>
        /// <param name="direction">CSS <c>animation-direction</c>.</param>
        /// <param name="ease">Default segment easing; CSS <c>ease</c> when null.</param>
        /// <param name="reduced">What reduced motion does.</param>
        /// <param name="group">Optional group (its clock is used).</param>
        /// <returns>The handle.</returns>
        public static MotionHandle Play(
            this VisualElement element,
            Keyframes keyframes,
            float duration,
            float delay = 0f,
            Fill fill = Fill.None,
            float iterations = 1f,
            PlaybackDirection direction = PlaybackDirection.Normal,
            Easing? ease = null,
            Reduced reduced = Reduced.Instant,
            GlintGroup? group = null)
        {
            CheckElement(element);
            if (keyframes == null)
            {
                throw new ArgumentNullException(nameof(keyframes), GlintErrors.Format("GL0121", "Play needs a Keyframes instance."));
            }

            if (!(iterations > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(iterations), GlintErrors.Format("GL0106", "Iterations must be above zero."));
            }

            GlintClock clock = group != null ? group.Clock : element.GetGlintClock();
            KeyframesMotion motion = clock.RentKeyframes();
            motion.Duration = GlintClock.CheckTime(duration, nameof(duration));
            motion.Delay = GlintClock.CheckDelay(delay, nameof(delay));
            motion.Fill = fill;
            motion.Iterations = iterations;
            motion.Direction = direction;
            motion.Ease = ease ?? CubicBezier.Ease;
            motion.Reduced = reduced;
            motion.Group = group;
            motion.Target = element;
            motion.Keyframes = keyframes;
            motion.Channels = keyframes.Channels;
            clock.Add(motion);
            motion.Prime();
            return new MotionHandle(motion, motion.Version);
        }

        /// <summary>
        /// Calls <paramref name="start"/> for each element with its index, delaying the motion it returns by
        /// <c>index * interval</c>. Use a fill of Backwards or Both so later items show their first frame while they wait.
        /// </summary>
        /// <param name="elements">The elements, for example <c>list.Children()</c>.</param>
        /// <param name="interval">Seconds between starts.</param>
        /// <param name="start">Starts one element's motion and returns its handle (it must not have started yet).</param>
        /// <returns>A handle that finishes when every motion has.</returns>
        public static MotionHandle Stagger(this IEnumerable<VisualElement> elements, float interval, Func<VisualElement, int, MotionHandle> start)
        {
            if (elements == null)
            {
                throw new ArgumentNullException(nameof(elements), GlintErrors.Format("GL0101", "Stagger needs elements."));
            }

            if (start == null)
            {
                throw new ArgumentNullException(nameof(start), GlintErrors.Format("GL0130", "Stagger needs a start callback."));
            }

            GlintClock.CheckTime(interval, nameof(interval));
            AllMotion all = new AllMotion();
            GlintClock? clock = null;
            int index = 0;
            foreach (VisualElement element in elements)
            {
                MotionHandle handle = start(element, index);
                Motion? motion = handle.Live;
                if (motion != null)
                {
                    if (motion.State == MotionState.Pending && !motion.Begun)
                    {
                        motion.Delay += index * interval;
                        motion.Prime();
                    }

                    clock ??= motion.Clock;
                    all.Track(handle);
                }

                index++;
            }

            (clock ?? GlintMotion.Clock).Add(all);
            return new MotionHandle(all, all.Version);
        }

        /// <summary>Stops every motion on <paramref name="element"/>, on every clock and group that runs one.</summary>
        /// <param name="element">The element.</param>
        /// <param name="complete">True jumps each motion to its end; false cancels where it is.</param>
        /// <returns>How many motions were stopped.</returns>
        public static int StopAnimations(this VisualElement element, bool complete = false)
        {
            CheckElement(element);
            return ElementTracker.Stop(element, complete);
        }

        /// <summary>True when a motion on any clock targets <paramref name="element"/>.</summary>
        /// <param name="element">The element.</param>
        /// <returns>True while animating.</returns>
        public static bool IsAnimating(this VisualElement element)
        {
            CheckElement(element);
            return ElementTracker.IsAnimating(element);
        }

        /// <summary>Makes motions started on <paramref name="element"/> and its descendants run on <paramref name="clock"/>; null removes the override.</summary>
        /// <param name="element">Root of the tree.</param>
        /// <param name="clock">The clock, or null.</param>
        public static void SetGlintClock(this VisualElement element, GlintClock? clock)
        {
            CheckElement(element);
            if (_clocks.TryGetValue(element, out _))
            {
                _clocks.Remove(element);
                _clockCount--;
            }

            if (clock != null)
            {
                _clocks.Add(element, clock);
                _clockCount++;
            }
        }

        /// <summary>The clock motions on <paramref name="element"/> use: the nearest override on it or an ancestor, else <see cref="GlintMotion.Clock"/>. Resolved when a motion is created.</summary>
        /// <param name="element">The element.</param>
        /// <returns>The clock.</returns>
        public static GlintClock GetGlintClock(this VisualElement element)
        {
            CheckElement(element);
            if (_clockCount > 0)
            {
                for (VisualElement? current = element; current != null; current = current.hierarchy.parent)
                {
                    if (_clocks.TryGetValue(current, out GlintClock? clock) && clock != null)
                    {
                        return clock;
                    }
                }
            }

            return GlintMotion.Clock;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            _clocks = new ConditionalWeakTable<VisualElement, GlintClock>();
            _clockCount = 0;
        }

        private static void CheckElement(VisualElement element)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element), GlintErrors.Format("GL0101", "Motion needs an element, but it was null."));
            }
        }
    }
}

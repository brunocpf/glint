using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// Remembers which clocks have run motions on an element, so <c>StopAnimations</c> and <c>IsAnimating</c> see
    /// every clock, and cancels an element's motions when it leaves its panel, as CSS cancels the animations of an
    /// element that is removed from the document. Elements are held weakly.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class ElementTracker
    {
        private static readonly EventCallback<DetachFromPanelEvent> _onDetach = OnDetach;
        private static ConditionalWeakTable<VisualElement, List<GlintClock>> _clocks = new ConditionalWeakTable<VisualElement, List<GlintClock>>();

        /// <summary>Records that <paramref name="clock"/> runs a motion on <paramref name="element"/>.</summary>
        internal static void Track(VisualElement element, GlintClock clock)
        {
            if (!_clocks.TryGetValue(element, out List<GlintClock>? clocks))
            {
                clocks = new List<GlintClock>(1);
                _clocks.Add(element, clocks);
                element.RegisterCallback(_onDetach);
            }

            if (!clocks.Contains(clock))
            {
                clocks.Add(clock);
            }
        }

        /// <summary>Stops every motion on <paramref name="element"/>, on every clock it has used.</summary>
        internal static int Stop(VisualElement element, bool complete)
        {
            int stopped = GlintMotion.Clock.Stop(element, complete);
            if (_clocks.TryGetValue(element, out List<GlintClock>? clocks))
            {
                // Stopping runs callbacks that may start new motions on other clocks; iterate a stable count.
                int count = clocks.Count;
                for (int i = 0; i < count && i < clocks.Count; i++)
                {
                    if (clocks[i] != GlintMotion.Clock)
                    {
                        stopped += clocks[i].Stop(element, complete);
                    }
                }
            }

            return stopped;
        }

        /// <summary>True when any clock runs a motion on <paramref name="element"/>.</summary>
        internal static bool IsAnimating(VisualElement element)
        {
            if (GlintMotion.Clock.HasMotionOn(element))
            {
                return true;
            }

            if (_clocks.TryGetValue(element, out List<GlintClock>? clocks))
            {
                for (int i = 0; i < clocks.Count; i++)
                {
                    if (clocks[i].HasMotionOn(element))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            _clocks = new ConditionalWeakTable<VisualElement, List<GlintClock>>();
        }

        private static void OnDetach(DetachFromPanelEvent evt)
        {
            if (!(evt.currentTarget is VisualElement element) || evt.target != evt.currentTarget)
            {
                return;
            }

            element.UnregisterCallback(_onDetach);
            if (!_clocks.TryGetValue(element, out List<GlintClock>? clocks))
            {
                return;
            }

            _clocks.Remove(element);
            for (int i = 0; i < clocks.Count; i++)
            {
                clocks[i].Stop(element, false);
            }
        }
    }
}

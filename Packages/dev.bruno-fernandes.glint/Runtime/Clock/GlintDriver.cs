using System;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// Steps <see cref="GlintMotion.Clock"/> with unscaled time. In Play mode and players it runs from the player loop,
    /// just before UI Toolkit repaints its panels, so motion started in Update, LateUpdate or a UI event shows in the
    /// same frame. In Edit mode it runs from <c>EditorApplication.update</c>, so editor windows animate. Each step is
    /// clamped to <see cref="GlintClock.MaxAutoStep"/>.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class GlintDriver
    {
        /// <summary>The player-loop system the driver runs just before.</summary>
        internal const string RepaintSystem = "UIElementsRepaintPanels";

        /// <summary>True when the player loop had no <see cref="RepaintSystem"/> and the driver went to the end of Update.</summary>
        internal static bool UsedFallback { get; private set; }

#if UNITY_EDITOR
        private static double _lastEditorTime = -1d;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Install()
        {
            PlayerLoopSystem root = PlayerLoop.GetCurrentPlayerLoop();
            Remove(ref root);
            PlayerLoopSystem system = new PlayerLoopSystem { type = typeof(GlintDriver), updateDelegate = Tick };
            UsedFallback = !InsertBefore(ref root, typeof(PostLateUpdate), RepaintSystem, system);
            if (UsedFallback)
            {
                InsertBefore(ref root, typeof(Update), null, system);
                Debug.LogWarning(GlintErrors.Format("GL0170", "The player loop has no " + RepaintSystem + " system; Glint steps its shared clock at the end of Update instead, so motion started in LateUpdate shows a frame later."));
            }

            PlayerLoop.SetPlayerLoop(root);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            UsedFallback = false;
#if UNITY_EDITOR
            _lastEditorTime = -1d;
#endif
        }

        private static void Tick()
        {
            if (!Application.isPlaying || !GlintMotion.AutoStep)
            {
                return;
            }

            try
            {
                GlintMotion.Clock.AutoStep(Time.unscaledDeltaTime);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void InstallEditor()
        {
            UnityEditor.EditorApplication.update -= EditorTick;
            UnityEditor.EditorApplication.update += EditorTick;
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        /// <summary>Steps the shared clock in Edit mode by the real time since the last editor update.</summary>
        internal static void EditorTick()
        {
            double now = UnityEditor.EditorApplication.timeSinceStartup;
            double last = _lastEditorTime;
            _lastEditorTime = now;
            if (Application.isPlaying || !GlintMotion.AutoStep || last < 0d)
            {
                return;
            }

            try
            {
                GlintMotion.Clock.AutoStep((float)(now - last));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.EnteredEditMode)
            {
                // Motions started in Play mode target elements of panels that are gone; never run them on in Edit mode.
                GlintMotion.ResetStatics();
                _lastEditorTime = -1d;
            }
        }
#endif

        private static void Remove(ref PlayerLoopSystem system)
        {
            PlayerLoopSystem[]? children = system.subSystemList;
            if (children == null)
            {
                return;
            }

            int kept = 0;
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i].type != typeof(GlintDriver))
                {
                    kept++;
                }
            }

            if (kept != children.Length)
            {
                PlayerLoopSystem[] filtered = new PlayerLoopSystem[kept];
                int write = 0;
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i].type != typeof(GlintDriver))
                    {
                        filtered[write++] = children[i];
                    }
                }

                children = filtered;
                system.subSystemList = children;
            }

            for (int i = 0; i < children.Length; i++)
            {
                Remove(ref children[i]);
            }
        }

        /// <summary>Inserts <paramref name="system"/> in the phase <paramref name="phase"/> before the subsystem named <paramref name="before"/>, or at its end.</summary>
        private static bool InsertBefore(ref PlayerLoopSystem root, Type phase, string? before, PlayerLoopSystem system)
        {
            PlayerLoopSystem[]? phases = root.subSystemList;
            if (phases == null)
            {
                return false;
            }

            for (int p = 0; p < phases.Length; p++)
            {
                if (phases[p].type != phase)
                {
                    continue;
                }

                PlayerLoopSystem[] children = phases[p].subSystemList ?? Array.Empty<PlayerLoopSystem>();
                int index = children.Length;
                if (before != null)
                {
                    index = -1;
                    for (int i = 0; i < children.Length; i++)
                    {
                        if (children[i].type != null && children[i].type.Name == before)
                        {
                            index = i;
                            break;
                        }
                    }

                    if (index < 0)
                    {
                        return false;
                    }
                }

                PlayerLoopSystem[] updated = new PlayerLoopSystem[children.Length + 1];
                Array.Copy(children, 0, updated, 0, index);
                updated[index] = system;
                Array.Copy(children, index, updated, index + 1, children.Length - index);
                phases[p].subSystemList = updated;
                return true;
            }

            return false;
        }
    }
}

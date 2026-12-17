using System;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// Steps <see cref="Glint.Clock"/> from the player loop with unscaled time, just before UI Toolkit repaints its
    /// panels, so motion started in Update, LateUpdate or a UI event shows in the same frame. Play mode and players only.
    /// </summary>
    internal static class GlintDriver
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void Install()
        {
            PlayerLoopSystem root = PlayerLoop.GetCurrentPlayerLoop();
            Remove(ref root);
            PlayerLoopSystem system = new PlayerLoopSystem { type = typeof(GlintDriver), updateDelegate = Tick };
            if (!InsertBefore(ref root, typeof(PostLateUpdate), "UIElementsRepaintPanels", system))
            {
                InsertBefore(ref root, typeof(Update), null, system);
            }

            PlayerLoop.SetPlayerLoop(root);
        }

        private static void Tick()
        {
            if (!Application.isPlaying || !Glint.AutoStep)
            {
                return;
            }

            try
            {
                Glint.Clock.Step(Time.unscaledDeltaTime);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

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

using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.TestTools;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>The shared clock is driven by the player loop in Play mode.</summary>
    public sealed class DefaultClockPlayModeTests
    {
        [UnityTest]
        public IEnumerator SharedClockAdvancesEveryFrame()
        {
            Assert.That(Application.isPlaying, Is.True);
            Assert.That(CountDrivers(PlayerLoop.GetCurrentPlayerLoop()), Is.EqualTo(1), "exactly one Glint driver in the player loop");

            double start = GlintMotion.Clock.Time;
            float value = 0f;
            MotionHandle handle = GlintMotion.Tween(0f, 1f, 0.05f, v => value = v);
            for (int frame = 0; frame < 5; frame++)
            {
                yield return null;
            }

            Assert.That(GlintMotion.Clock.Time, Is.GreaterThan(start));
            Assert.That(value, Is.GreaterThan(0f));

            float timeout = 2f;
            while (handle.IsActive && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.That(handle.IsActive, Is.False);
            Assert.That(value, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator AutoStepOffLeavesTheSharedClockAlone()
        {
            GlintMotion.AutoStep = false;
            try
            {
                double start = GlintMotion.Clock.Time;
                yield return null;
                yield return null;
                Assert.That(GlintMotion.Clock.Time, Is.EqualTo(start));
            }
            finally
            {
                GlintMotion.AutoStep = true;
            }
        }

        private static int CountDrivers(PlayerLoopSystem system)
        {
            int count = system.type == typeof(GlintDriver) ? 1 : 0;
            if (system.subSystemList != null)
            {
                foreach (PlayerLoopSystem child in system.subSystemList)
                {
                    count += CountDrivers(child);
                }
            }

            return count;
        }
    }
}

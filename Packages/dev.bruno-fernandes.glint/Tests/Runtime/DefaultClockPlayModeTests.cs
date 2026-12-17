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

            double start = Glint.Clock.Time;
            float value = 0f;
            MotionHandle handle = Glint.Tween(0f, 1f, 0.05f, v => value = v);
            for (int frame = 0; frame < 5; frame++)
            {
                yield return null;
            }

            Assert.That(Glint.Clock.Time, Is.GreaterThan(start));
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
            Glint.AutoStep = false;
            try
            {
                double start = Glint.Clock.Time;
                yield return null;
                yield return null;
                Assert.That(Glint.Clock.Time, Is.EqualTo(start));
            }
            finally
            {
                Glint.AutoStep = true;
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

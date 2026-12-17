using System.Collections.Generic;
using NUnit.Framework;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Retargetable value transitions.</summary>
    public sealed class TransitionTests
    {
        private const float Tolerance = 1e-3f;

        [Test]
        public void SetRunsFromTheCurrentValueAndRetargets()
        {
            GlintClock clock = GlintClock.Manual();
            float shown = 0f;
            Transition hp = new Transition(1f, Easing.Linear, v => shown = v, 0f) { Clock = clock };
            hp.Set(100f);
            Assert.That(hp.IsRunning, Is.True);
            clock.Advance(0.5f);
            Assert.That(shown, Is.EqualTo(50f).Within(Tolerance));

            hp.Set(0f);
            Assert.That(hp.Target, Is.EqualTo(0f));
            clock.Advance(0.5f);
            Assert.That(shown, Is.EqualTo(25f).Within(Tolerance), "the new run starts at 50, not at the old start");
            clock.Advance(0.5f);
            Assert.That(shown, Is.EqualTo(0f));
            Assert.That(hp.Value, Is.EqualTo(0f));
            Assert.That(hp.IsRunning, Is.False);
        }

        [Test]
        public void SettingTheSameTargetKeepsTheRunningChange()
        {
            GlintClock clock = GlintClock.Manual();
            Transition bar = new Transition(1f, Ease.InOut, _ => { }) { Clock = clock };
            MotionHandle first = bar.Set(10f);
            clock.Advance(0.3f);
            Assert.That(bar.Set(10f), Is.EqualTo(first));
            Assert.That(first.IsActive, Is.True);
        }

        [Test]
        public void JumpAndUnanimatedSetApplyAtOnce()
        {
            GlintClock clock = GlintClock.Manual();
            List<float> applied = new List<float>();
            Transition bar = new Transition(1f, Ease.InOut, applied.Add) { Clock = clock };
            bar.Set(10f);
            bar.Jump(5f);
            Assert.That(applied, Is.EqualTo(new[] { 5f }));
            Assert.That(bar.IsRunning, Is.False);
            bar.Set(7f, animate: false);
            Assert.That(bar.Value, Is.EqualTo(7f));
            Assert.That(clock.ActiveCount, Is.Zero);
        }

        [Test]
        public void DelayLagsTheChange()
        {
            GlintClock clock = GlintClock.Manual();
            float trail = 100f;
            Transition lag = new Transition(0.5f, Easing.Linear, v => trail = v, 100f) { Clock = clock, Delay = 0.4f };
            lag.Set(40f);
            clock.Advance(0.4f);
            Assert.That(trail, Is.EqualTo(100f));
            clock.Advance(0.25f);
            Assert.That(trail, Is.EqualTo(70f).Within(Tolerance));
        }

        [Test]
        public void ReducedMotionJumpsUnlessKept()
        {
            GlintClock clock = GlintClock.Manual();
            clock.ReducedMotion = true;
            float value = 0f;
            Transition instant = new Transition(1f, Easing.Linear, v => value = v) { Clock = clock };
            instant.Set(1f);
            clock.Step(1f / 60f);
            Assert.That(value, Is.EqualTo(1f));

            float kept = 0f;
            Transition keep = new Transition(1f, Easing.Linear, v => kept = v) { Clock = clock, Reduced = Reduced.Keep };
            keep.Set(1f);
            clock.Advance(0.5f);
            Assert.That(kept, Is.EqualTo(0.5f).Within(Tolerance));
        }
    }
}

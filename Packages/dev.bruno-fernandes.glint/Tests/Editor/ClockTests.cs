using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Clock stepping, groups, reduced motion, awaiting, Describe and static reset.</summary>
    public sealed class ClockTests
    {
        private const float Frame = 1f / 60f;
        private const float Tolerance = 1e-3f;

        [Test]
        public void MotionCreatedBetweenStepsGetsTheWholeNextDelta()
        {
            GlintClock clock = GlintClock.Manual();
            float value = -1f;
            clock.Tween(0f, 1f, 1f, v => value = v).Ease(Easing.Linear);
            Assert.That(value, Is.EqualTo(-1f), "nothing runs until a step");
            clock.Step(0.25f);
            Assert.That(value, Is.EqualTo(0.25f).Within(1e-5f));
        }

        [Test]
        public void MotionStartedDuringAStepJoinsTheNextStep()
        {
            GlintClock clock = GlintClock.Manual();
            List<float> values = new List<float>();
            MotionHandle first = clock.Wait(0.1f);
            first.GetAwaiter().OnCompleted(() => clock.Tween(0f, 1f, 1f, values.Add).Ease(Easing.Linear));
            clock.Advance(0.1f);
            Assert.That(first.IsActive, Is.False);
            Assert.That(values, Is.Empty, "the tween started inside a step waits for the next one");
            clock.Step(Frame);
            Assert.That(values, Has.Count.EqualTo(1));
            Assert.That(values[0], Is.EqualTo(Frame).Within(1e-5f));
        }

        [Test]
        public void AdvanceFinishesAMotionOfTheSameLength()
        {
            GlintClock clock = GlintClock.Manual();
            MotionHandle handle = clock.Tween(0f, 1f, 0.25f, _ => { });
            clock.Advance(0.25f);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(clock.Time, Is.EqualTo(0.25).Within(1e-5));
        }

        [Test]
        public void PausedGroupFreezesOnlyItsMotions()
        {
            TestScene scene = new TestScene();
            VisualElement enemy = scene.Add("enemy");
            VisualElement hud = scene.Add("hud");
            GlintGroup battle = scene.Clock.Group("battle");
            Assert.That(scene.Clock.Group("battle"), Is.SameAs(battle));

            enemy.Animate(0.4f).In(battle).Ease(Easing.Linear).Scale(1f, 1.1f).Fill(Fill.Forwards);
            hud.Animate(0.4f).Ease(Easing.Linear).Opacity(0f, 1f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.2f);
            battle.Paused = true;
            scene.Clock.Advance(1f);
            Assert.That(TestScene.ScaleX(enemy), Is.EqualTo(1.05f).Within(Tolerance));
            Assert.That(TestScene.Opacity(hud), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(battle.ActiveCount, Is.EqualTo(1));

            battle.Paused = false;
            scene.Clock.Advance(0.2f);
            Assert.That(TestScene.ScaleX(enemy), Is.EqualTo(1.1f).Within(Tolerance));
            Assert.That(battle.ActiveCount, Is.Zero);
        }

        [Test]
        public void GroupTimeScaleSlowsItsMotions()
        {
            GlintClock clock = GlintClock.Manual();
            GlintGroup slow = clock.Group("slow");
            slow.TimeScale = 0.5f;
            float value = 0f;
            clock.Tween(0f, 1f, 1f, v => value = v).Ease(Easing.Linear).In(slow);
            clock.Advance(1f);
            Assert.That(value, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => slow.TimeScale = -1f).Message, Does.Contain("GL0161"));
        }

        [Test]
        public void InMovesAMotionToTheGroupsClock()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            GlintClock other = GlintClock.Manual();
            card.Animate(0.2f).Opacity(0f, 1f).In(other.Group("ui"));
            Assert.That(scene.Clock.ActiveCount, Is.Zero);
            Assert.That(other.ActiveCount, Is.EqualTo(1));
            Assert.That(other.Settle(), Is.True);
        }

        [Test]
        public void ReducedMotionJumpsInstantMotionToItsEnd()
        {
            TestScene scene = new TestScene();
            scene.Clock.ReducedMotion = true;
            VisualElement card = scene.Add("card");
            bool completed = false;
            MotionHandle handle = card.Animate(1f).Opacity(0f, 0.9f).TranslateY(16f, 0f).Fill(Fill.Forwards).OnComplete(() => completed = true);
            scene.Clock.Step(Frame);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(completed, Is.True);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.9f).Within(Tolerance));
        }

        [Test]
        public void ReducedMotionKeepsDelays()
        {
            TestScene scene = new TestScene();
            scene.Clock.ReducedMotion = true;
            VisualElement toast = scene.Add("toast");
            MotionHandle handle = toast.Animate(0.3f).Opacity(1f, 0f).Delay(0.5f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.25f);
            Assert.That(handle.IsActive, Is.True);
            Assert.That(TestScene.OpacityInline(toast), Is.False);
            scene.Clock.Advance(0.25f);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(TestScene.Opacity(toast), Is.EqualTo(0f));
        }

        /// <summary>
        /// A delay that ends within the clock's rounding tolerance after a step must show the first value, as CSS does. It
        /// showed the last one for a frame: the time since the delay came out just below zero, one iteration back.
        /// </summary>
        [Test]
        public void ADelayedMotionStartsAtItsFirstValueWhateverTheRounding([Values(1, -1)] int loops)
        {
            const float FrameAt50 = 0.02f;
            for (int frames = 1; frames <= 100; frames++)
            {
                GlintClock clock = GlintClock.Manual();
                float first = -1f;
                int seen = 0;
                clock.Tween(0f, 1f, 0.3f, v => first = seen++ == 0 ? v : first).Ease(Easing.Linear).Delay(frames / 50f).Loop(loops);
                for (int i = 0; i < frames + 1; i++)
                {
                    clock.Step(FrameAt50);
                }

                Assert.That(first, Is.InRange(0f, (FrameAt50 / 0.3f) + Tolerance), "delay of " + frames + " frames");
            }
        }

        [Test]
        public void ReducedKeepPlaysNormally()
        {
            TestScene scene = new TestScene();
            scene.Clock.ReducedMotion = true;
            VisualElement hint = scene.Add("hint");
            MotionHandle handle = hint.Animate(1.2f).Ease(Easing.Linear).Opacity(0.4f, 1f).Loop().Reduced(Reduced.Keep);
            scene.Clock.Advance(0.6f);
            Assert.That(TestScene.Opacity(hint), Is.EqualTo(0.7f).Within(Tolerance));
            Assert.That(handle.IsActive, Is.True);
            handle.Cancel();
        }

        [Test]
        public void AwaitResumesOnTheStepThatFinishesTheMotion()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            List<string> log = new List<string>();
            AwaitCard(card, log);
            Assert.That(log, Is.EqualTo(new[] { "started" }));
            scene.Clock.Advance(0.3f);
            Assert.That(log, Is.EqualTo(new[] { "started" }), "still in its delay or running");
            scene.Clock.Advance(0.1f);
            Assert.That(log, Is.EqualTo(new[] { "started", "card done" }));
            scene.Clock.Advance(0.5f);
            Assert.That(log, Is.EqualTo(new[] { "started", "card done", "waited" }));
        }

        [Test]
        public void AwaitingACancelledMotionResumes()
        {
            GlintClock clock = GlintClock.Manual();
            bool resumed = false;
            MotionHandle handle = clock.Wait(10f);
            AwaitHandle(handle, () => resumed = true);
            handle.Cancel();
            Assert.That(resumed, Is.True);
            bool already = false;
            AwaitHandle(handle, () => already = true);
            Assert.That(already, Is.True, "awaiting a finished handle completes synchronously");
        }

        [Test]
        public void SettleStepsUntilIdle()
        {
            GlintClock clock = GlintClock.Manual();
            clock.Wait(0.5f);
            clock.Tween(0f, 1f, 0.75f, _ => { }).Delay(0.25f);
            Assert.That(clock.Settle(), Is.True);
            Assert.That(clock.ActiveCount, Is.Zero);
            Assert.That(clock.Time, Is.EqualTo(1.0).Within(Frame));
        }

        [Test]
        public void DescribeListsActiveMotionsInPlainText()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            GlintGroup battle = scene.Clock.Group("battle");
            card.Animate(0.32f).Opacity(0f, 1f).Delay(0.05f).In(battle);
            battle.Paused = true;
            scene.Clock.Wait(1f);
            string text = scene.Clock.Describe();
            StringAssert.StartsWith("GlintClock t=0s, 2 active", text);
            StringAssert.Contains("Animate #card opacity 0->1", text);
            StringAssert.Contains("0.32s", text);
            StringAssert.Contains("delay 0.05s", text);
            StringAssert.Contains("group battle (paused)", text);
            StringAssert.Contains("Wait", text);
        }

        [Test]
        public void ElementsUseTheNearestClockOverride()
        {
            TestScene scene = new TestScene();
            VisualElement child = scene.Add("child");
            VisualElement grandchild = new VisualElement();
            child.Add(grandchild);
            Assert.That(grandchild.GetGlintClock(), Is.SameAs(scene.Clock));
            GlintClock inner = GlintClock.Manual();
            child.SetGlintClock(inner);
            Assert.That(grandchild.GetGlintClock(), Is.SameAs(inner));
            child.SetGlintClock(null);
            Assert.That(grandchild.GetGlintClock(), Is.SameAs(scene.Clock));
            Assert.That(new VisualElement().GetGlintClock(), Is.SameAs(GlintMotion.Clock));
        }

        [Test]
        public void ShaderTimeFollowsClocksThatSetIt()
        {
            GlintClock clock = GlintClock.Manual();
            Assert.That(clock.SetsShaderTime, Is.False);
            Assert.That(GlintMotion.Clock.SetsShaderTime, Is.True);
            clock.SetsShaderTime = true;
            clock.Advance(0.5f);
            Assert.That(Shader.GetGlobalFloat(GlintClock.ShaderTimeProperty), Is.EqualTo(0.5f).Within(1e-4f));
            clock.Reset();
            Assert.That(Shader.GetGlobalFloat(GlintClock.ShaderTimeProperty), Is.EqualTo(0f));
        }

        [Test]
        public void ResetStaticsReplacesSharedState()
        {
            GlintClock before = GlintMotion.Clock;
            VisualElement element = new VisualElement();
            element.SetGlintClock(GlintClock.Manual());
            GlintMotion.AutoStep = false;
            GlintMotion.ResetStatics();
            Assert.That(GlintMotion.Clock, Is.Not.SameAs(before));
            Assert.That(GlintMotion.AutoStep, Is.True);
            Assert.That(element.GetGlintClock(), Is.SameAs(GlintMotion.Clock));
        }

        [Test]
        public void StepRejectsBadDeltasAndReentry()
        {
            GlintClock clock = GlintClock.Manual();
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => clock.Step(-1f)).Message, Does.Contain("GL0150"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(1f, 0f)).Message, Does.Contain("GL0150"));
            Assert.That(Assert.Throws<ArgumentException>(() => clock.Group("")).Message, Does.Contain("GL0160"));

            clock.Wait(0f).GetAwaiter().OnCompleted(() => clock.Step(Frame));
            LogAssert.Expect(LogType.Error, new Regex("GL0199"));
            clock.Step(Frame);
            Assert.That(clock.ActiveCount, Is.Zero);
        }

        [Test]
        public void ThrowingCallbackIsLoggedAndTheClockContinues()
        {
            GlintClock clock = GlintClock.Manual();
            float value = 0f;
            clock.Tween(0f, 1f, 0.1f, _ => throw new InvalidOperationException("boom"));
            clock.Tween(0f, 1f, 0.1f, v => value = v);
            LogAssert.Expect(LogType.Error, new Regex("GL0199"));
            clock.Advance(0.1f);
            Assert.That(value, Is.EqualTo(1f));
            Assert.That(clock.ActiveCount, Is.Zero);
        }

        [Test]
        public void SteppingRunningMotionsAllocatesNothing()
        {
            TestScene scene = new TestScene();
            float sink = 0f;
            Action<float> apply = v => sink += v;
            for (int i = 0; i < 100; i++)
            {
                VisualElement element = scene.Add("e" + i);
                element.Animate(0.5f).Opacity(0f, 1f).TranslateY(16f, 0f).Scale(0.9f, 1f).Rotate(0f, 5f).Loop().Alternate();
                scene.Clock.Tween(0f, 1f, 0.5f, apply).Loop().Ease(Ease.InOut);
            }

            scene.Clock.Advance(1f);
            Assert.That(() =>
            {
                for (int i = 0; i < 600; i++)
                {
                    scene.Clock.Step(Frame);
                }
            }, UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not), "600 steps of 200 running motions (100 on elements)");
            Assert.That(sink, Is.GreaterThan(0f));
        }

        [Test]
        public void FinishedMotionsAreReusedFromThePool()
        {
            GlintClock clock = GlintClock.Manual();
            Action<float> apply = _ => { };
            clock.Tween(0f, 1f, 0.1f, apply);
            clock.Settle();
            Assert.That(() => { clock.Tween(0f, 1f, 0.1f, apply); }, UnityEngine.TestTools.Constraints.ConstraintExtensions.AllocatingGCMemory(Is.Not), "a pooled tween is reused");
            Assert.That(clock.ActiveCount, Is.EqualTo(1));
        }

        private static async void AwaitCard(VisualElement card, List<string> log)
        {
            log.Add("started");
            await card.Animate(0.32f).Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f)).Opacity(0f, 1f).TranslateY(16f, 0f).Delay(0.05f);
            log.Add("card done");
            await card.GetGlintClock().Wait(0.5f);
            log.Add("waited");
        }

        private static async void AwaitHandle(MotionHandle handle, Action then)
        {
            await handle;
            then();
        }
    }
}

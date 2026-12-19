using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>element.Animate, FadeIn/FadeOut and value tweens.</summary>
    public sealed class TweenTests
    {
        private const float Tolerance = 1e-3f;

        [Test]
        public void OpacityTweenInterpolatesOnTheClock()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            MotionHandle handle = card.Animate(1f).Ease(Easing.Linear).Opacity(0f, 1f).Fill(Fill.Forwards);

            Assert.That(TestScene.Opacity(card), Is.EqualTo(0f), "the first frame is written at creation");
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(handle.IsActive, Is.True);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(handle.IsActive, Is.False);
            Assert.That(scene.Clock.ActiveCount, Is.Zero);
        }

        [Test]
        public void FadeInWritesItsFirstFrameBeforeAnyStep()
        {
            TestScene scene = new TestScene();
            VisualElement panel = scene.Add("panel");
            panel.FadeIn();
            Assert.That(TestScene.OpacityInline(panel), Is.True);
            Assert.That(TestScene.Opacity(panel), Is.EqualTo(0f), "no frame at full opacity before the clock steps");
        }

        [Test]
        public void ChainedOptionsRewriteTheFirstFrame()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(1f).Opacity(0f, 1f).TranslateY(16f, 0f).Ease(new Steps(4, StepPosition.JumpStart));
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.25f), "an easing set after the channels applies to the first frame");
            Assert.That(TestScene.TranslateY(card), Is.EqualTo(12f).Within(Tolerance));
        }

        [Test]
        public void DelayWithFillNoneLeavesStyleUntouchedUntilTheDelayElapses()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            VisualElement styled = scene.Add("styled");
            styled.style.opacity = 0.7f;
            card.Animate(0.5f).Ease(Easing.Linear).Opacity(0f, 1f).TranslateY(16f, 0f).Delay(0.5f);
            styled.Animate(0.5f).Opacity(0f, 1f).Delay(0.5f);
            Assert.That(TestScene.OpacityInline(card), Is.False, "setting a delay undoes the first-frame write");
            Assert.That(card.style.translate.keyword, Is.EqualTo(StyleKeyword.Null));
            Assert.That(TestScene.Opacity(styled), Is.EqualTo(0.7f), "an existing inline value is restored");
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.OpacityInline(card), Is.False);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void BackwardsFillWritesTheFirstFrameAtCreationEvenWithADelay()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(0.5f).Opacity(0.2f, 1f).Delay(0.5f).Fill(Fill.Backwards);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.2f).Within(Tolerance));
        }

        [Test]
        public void ReducedInstantMotionWritesNothingAtCreation()
        {
            TestScene scene = new TestScene();
            scene.Clock.ReducedMotion = true;
            VisualElement card = scene.Add("card");
            card.Animate(1f).TranslateY(16f, 0f).Fill(Fill.Forwards);
            Assert.That(card.style.translate.keyword, Is.EqualTo(StyleKeyword.Null));
            scene.Clock.Step(1f / 60f);
            Assert.That(TestScene.TranslateY(card), Is.EqualTo(0f));
        }

        [Test]
        public void DefaultEasingIsGlintOut()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(1f).Opacity(0f, 1f);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(Ease.Out.Evaluate(0.25f)).Within(Tolerance));
        }

        [Test]
        public void FillNoneClearsInlineStyleAtTheEnd()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(0.2f).Opacity(0f, 1f).TranslateY(16f, 0f);
            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.OpacityInline(card), Is.True);
            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.OpacityInline(card), Is.False);
            Assert.That(card.style.translate.keyword, Is.EqualTo(StyleKeyword.Null));
        }

        [Test]
        public void FillNoneRestoresInlineValuesSetBeforeTheTween()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.style.opacity = 0.6f;
            card.style.scale = new Scale(new Vector2(2f, 3f));
            card.Animate(0.2f).Opacity(0f, 1f).ScaleX(1f, 1.5f);
            scene.Clock.Settle();
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.6f));
            Assert.That(TestScene.ScaleX(card), Is.EqualTo(2f));
            Assert.That(TestScene.ScaleY(card), Is.EqualTo(3f));
        }

        [Test]
        public void FillNoneAfterAForwardsFillReturnsToTheValueFromBeforeIt()
        {
            TestScene scene = new TestScene();
            VisualElement shown = scene.Add("shown");
            shown.FadeOut();
            scene.Clock.Settle();
            shown.FadeIn();
            scene.Clock.Settle();
            Assert.That(TestScene.OpacityInline(shown), Is.False, "a forwards fill's value is not underlying: FadeIn still ends on USS");

            VisualElement dimmed = scene.Add("dimmed");
            dimmed.style.opacity = 0.5f;
            dimmed.FadeOut();
            scene.Clock.Settle();
            dimmed.FadeIn();
            scene.Clock.Settle();
            Assert.That(TestScene.Opacity(dimmed), Is.EqualTo(0.5f), "the inline value from before the FadeOut comes back");

            VisualElement reset = scene.Add("reset");
            reset.FadeOut();
            scene.Clock.Settle();
            reset.style.opacity = 0.7f;
            reset.Animate(0.2f).Opacity(0f, 1f);
            scene.Clock.Settle();
            Assert.That(TestScene.Opacity(reset), Is.EqualTo(0.7f), "a value the code set after the fill is the new underlying one");
        }

        [Test]
        public void FillForwardsKeepsFinalValues()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(0.2f).Opacity(1f, 0.3f).TranslateX(0f, 40f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.3f).Within(Tolerance));
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(40f).Within(Tolerance));
        }

        [Test]
        public void DelayWithoutBackwardsFillLeavesTheElementAlone()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(0.5f).Ease(Easing.Linear).Opacity(0.2f, 1f).Delay(0.5f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.OpacityInline(card), Is.False);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.6f).Within(Tolerance));
        }

        [Test]
        public void BackwardsFillShowsTheFirstFrameDuringTheDelay()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(0.5f).Opacity(0.2f, 1f).Delay(0.5f).Fill(Fill.Backwards);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.2f).Within(Tolerance));
            scene.Clock.Advance(1f);
            Assert.That(TestScene.OpacityInline(card), Is.False, "backwards alone clears at the end");
        }

        [Test]
        public void TransformChannelsWriteTranslateScaleAndRotate()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(1f).Ease(Easing.Linear).Translate(new Vector2(-20f, 10f), new Vector2(20f, 30f)).ScaleX(1f, 2f).ScaleY(1f, 3f).Rotate(0f, 90f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(0f).Within(Tolerance));
            Assert.That(TestScene.TranslateY(card), Is.EqualTo(20f).Within(Tolerance));
            Assert.That(TestScene.ScaleX(card), Is.EqualTo(1.5f).Within(Tolerance));
            Assert.That(TestScene.ScaleY(card), Is.EqualTo(2f).Within(Tolerance));
            Assert.That(TestScene.Rotate(card), Is.EqualTo(45f).Within(Tolerance));
        }

        [Test]
        public void ToOnlyChannelsStartFromTheCurrentValue()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.style.opacity = 0.5f;
            card.style.translate = new Translate(new Length(10f), new Length(0f));
            card.Animate(1f).Ease(Easing.Linear).Opacity(1f).TranslateX(30f).Scale(2f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.75f).Within(Tolerance));
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(20f).Within(Tolerance));
            Assert.That(TestScene.ScaleX(card), Is.EqualTo(1.5f).Within(Tolerance), "unset scale resolves to 1");
        }

        [Test]
        public void AlternatingLoopPlaysBackAndEndsWhereCssDoes()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            MotionHandle handle = card.Animate(1f).Ease(Easing.Linear).Opacity(0f, 1f).Loop(2).Alternate().Fill(Fill.Forwards);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
            scene.Clock.Advance(0.75f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.75f).Within(Tolerance), "second iteration runs backwards");
            scene.Clock.Advance(0.75f);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0f).Within(Tolerance), "an even alternate count ends at the start value");
        }

        [Test]
        public void InfiniteLoopRunsUntilCompleted()
        {
            TestScene scene = new TestScene();
            VisualElement hint = scene.Add("hint");
            MotionBuilder pulse = hint.Animate(1.2f).Opacity(0.4f, 1f).Loop().Alternate().Fill(Fill.Forwards);
            scene.Clock.Advance(30f);
            Assert.That(pulse.IsActive, Is.True);
            Assert.That(scene.Clock.Settle(2f), Is.False, "an infinite loop never settles");
            pulse.Complete();
            Assert.That(pulse.IsActive, Is.False);
        }

        [Test]
        public void ValueTweenCallsApplyWithEasedValues()
        {
            GlintClock clock = GlintClock.Manual();
            List<float> values = new List<float>();
            MotionHandle handle = clock.Tween(0f, 100f, 0.5f, values.Add).Ease(Easing.Linear);
            clock.Advance(0.25f);
            Assert.That(values[values.Count - 1], Is.EqualTo(50f).Within(0.01f));
            clock.Advance(0.25f);
            Assert.That(values[values.Count - 1], Is.EqualTo(100f));
            Assert.That(handle.IsActive, Is.False);
        }

        [Test]
        public void CustomChannelRunsAlongsideStyleChannels()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            float width = 0f;
            card.Animate(1f).Ease(Easing.Linear).Opacity(0f, 1f).Custom(10f, 20f, v => width = v).Fill(Fill.Forwards);
            scene.Clock.Advance(0.5f);
            Assert.That(width, Is.EqualTo(15f).Within(Tolerance));
        }

        [Test]
        public void FadeInStartsFromZeroAndClearsAtTheEnd()
        {
            TestScene scene = new TestScene();
            VisualElement panel = scene.Add("panel");
            MotionHandle handle = panel.FadeIn();
            scene.Clock.Step(1f / 60f);
            Assert.That(TestScene.Opacity(panel), Is.GreaterThan(0f).And.LessThan(0.5f));
            scene.Clock.Advance(GlintMotion.DefaultDuration);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(TestScene.OpacityInline(panel), Is.False);
        }

        [Test]
        public void FadeOutHoldsZeroAndFadeInTakesOverMidway()
        {
            TestScene scene = new TestScene();
            VisualElement panel = scene.Add("panel");
            MotionHandle fadeOut = panel.FadeOut();
            scene.Clock.Advance(0.1f);
            float midway = TestScene.Opacity(panel);
            Assert.That(midway, Is.GreaterThan(0f).And.LessThan(1f));

            panel.FadeIn();
            scene.Clock.Step(0f);
            Assert.That(fadeOut.IsActive, Is.False, "the newer opacity motion overwrites the older one");
            Assert.That(TestScene.Opacity(panel), Is.EqualTo(midway).Within(Tolerance), "FadeIn continues from the inline opacity");
            scene.Clock.Settle();
            Assert.That(TestScene.OpacityInline(panel), Is.False);

            panel.FadeOut();
            scene.Clock.Settle();
            Assert.That(TestScene.Opacity(panel), Is.EqualTo(0f));
        }

        [Test]
        public void OverwriteOnlyTakesTheOverlappingChannels()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            MotionHandle first = card.Animate(1f).Ease(Easing.Linear).Opacity(0f, 1f).TranslateX(0f, 100f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.25f);
            card.Animate(1f).Ease(Easing.Linear).Opacity(0.5f, 0.5f).Fill(Fill.Forwards);
            scene.Clock.Advance(0.25f);
            Assert.That(first.IsActive, Is.True);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(50f).Within(Tolerance));
        }

        [Test]
        public void CancelStopsWhereItIsAndSkipsOnComplete()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            bool completed = false;
            MotionBuilder motion = card.Animate(1f).Ease(Easing.Linear).Opacity(0f, 1f).OnComplete(() => completed = true);
            scene.Clock.Advance(0.5f);
            motion.Cancel();
            scene.Clock.Advance(1f);
            Assert.That(completed, Is.False);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void CompleteJumpsToTheEndAndRunsOnComplete()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            int completed = 0;
            MotionBuilder motion = card.Animate(1f).Opacity(0f, 0.8f).Fill(Fill.Forwards).OnComplete(() => completed++);
            motion.Complete();
            Assert.That(completed, Is.EqualTo(1));
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.8f).Within(Tolerance));
            motion.Complete();
            Assert.That(completed, Is.EqualTo(1), "a finished handle does nothing");
        }

        [Test]
        public void StopAnimationsCompletesOrCancelsEveryMotionOnTheElement()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(1f).Opacity(0f, 1f).Fill(Fill.Forwards);
            card.Animate(1f).Rotate(0f, 30f).Fill(Fill.Forwards);
            Assert.That(card.IsAnimating(), Is.True);
            Assert.That(card.StopAnimations(complete: true), Is.EqualTo(2));
            Assert.That(card.IsAnimating(), Is.False);
            Assert.That(TestScene.Rotate(card), Is.EqualTo(30f).Within(Tolerance));
        }

        [Test]
        public void DetachedElementsStillAnimate()
        {
            GlintClock clock = GlintClock.Manual();
            VisualElement loose = new VisualElement();
            loose.SetGlintClock(clock);
            loose.Animate(0.2f).Opacity(0f, 0.5f).Fill(Fill.Forwards);
            clock.Settle();
            Assert.That(TestScene.Opacity(loose), Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void ConfiguringAStartedMotionThrowsCodedError()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            MotionBuilder motion = card.Animate(1f).Opacity(0f, 1f);
            scene.Clock.Step(0.1f);
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => motion.Delay(1f));
            Assert.That(error.Message, Does.Contain("GL0103"));
        }

        [Test]
        public void InvalidArgumentsThrowCodedErrors()
        {
            GlintClock clock = GlintClock.Manual();
            VisualElement? nothing = null;
            Assert.That(Assert.Throws<ArgumentNullException>(() => nothing!.Animate(1f)).Message, Does.Contain("GL0101"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new VisualElement().Animate(-1f)).Message, Does.Contain("GL0105"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => clock.Tween(0f, 1f, 1f, _ => { }).Delay(float.NaN)).Message, Does.Contain("GL0105"));
            Assert.That(Assert.Throws<InvalidOperationException>(() => clock.Tween(0f, 1f, 1f, _ => { }).Opacity(0f, 1f)).Message, Does.Contain("GL0104"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => clock.Tween(0f, 1f, 1f, _ => { }).Loop(0)).Message, Does.Contain("GL0106"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => clock.Tween(0f, 1f, 1f, null!)).Message, Does.Contain("GL0130"));
        }
    }
}

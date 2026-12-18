using System;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Negative delays (starting partway), playback rate changes, and several animations on one element.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class AnimationControlTests
    {
        private const float Tolerance = 1e-3f;

        private static readonly Keyframes FadeUp = new Keyframes().At(0f, f => f.Opacity(0f)).At(1f, f => f.Opacity(1f));

        private static readonly Keyframes Breathe = new Keyframes().At(0f, f => f.Opacity(0.5f)).At(1f, f => f.Opacity(1f));

        private static readonly Keyframes Pop = new Keyframes().At(0f, f => f.Opacity(0f).Scale(0.5f)).At(1f, f => f.Opacity(1f).Scale(1f));

        private static readonly Keyframes Pulse = new Keyframes().At(0f, f => f.Scale(1f).Opacity(0.2f)).At(1f, f => f.Scale(2f).Opacity(0.6f));

        [Test]
        public void NegativeDelayStartsPartwayWithNoWait()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            MotionHandle handle = card.Play(FadeUp, 1f, delay: -0.25f, ease: Easing.Linear);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.25f).Within(Tolerance), "the first frame is written a quarter in");
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
            scene.Clock.Advance(0.5f);
            Assert.That(handle.IsActive, Is.False, "it ends 0.75 s after it starts");
            Assert.That(handle.ToString(), Does.Contain("inactive"));
        }

        [Test]
        public void NegativeDelayPicksTheIterationAndDirectionOfALoop()
        {
            TestScene scene = new TestScene();
            VisualElement star = scene.Add("star");
            MotionHandle handle = star.Play(FadeUp, 1f, delay: -1.25f, iterations: GlintMotion.Infinite, direction: PlaybackDirection.Alternate, ease: Easing.Linear);
            Assert.That(TestScene.Opacity(star), Is.EqualTo(0.75f).Within(Tolerance), "second iteration, played backwards, a quarter in");
            Assert.That(handle.ToString(), Does.Contain("starts 1.25s in"));
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(star), Is.EqualTo(0.25f).Within(Tolerance));
        }

        [Test]
        public void NegativeDelayPastTheEndFinishesOnTheFirstStep()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            MotionHandle handle = card.Play(FadeUp, 1f, delay: -3f, fill: Fill.Forwards, ease: Easing.Linear);
            scene.Clock.Step(0f);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void NegativeDelayOnATween()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(1f).Ease(Easing.Linear).TranslateX(0f, 100f).Delay(-0.4f);
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(40f).Within(Tolerance));
            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(50f).Within(Tolerance));
        }

        [Test]
        public void DelaysMustBeFinite()
        {
            VisualElement element = new VisualElement();
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => element.Play(FadeUp, 1f, delay: float.NaN)).Message, Does.Contain("GL0105"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => element.Play(FadeUp, 1f, delay: float.NegativeInfinity)).Message, Does.Contain("GL0105"));
        }

        [Test]
        public void TimeScaleChangesSpeedWithoutRestarting()
        {
            TestScene scene = new TestScene();
            VisualElement chevron = scene.Add("chevron");
            MotionHandle handle = chevron.Play(FadeUp, 1f, iterations: GlintMotion.Infinite, ease: Easing.Linear);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(chevron), Is.EqualTo(0.25f).Within(Tolerance));

            handle.TimeScale = 2f;
            Assert.That(handle.TimeScale, Is.EqualTo(2f));
            Assert.That(handle.ToString(), Does.Contain("rate 2"));
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(chevron), Is.EqualTo(0.75f).Within(Tolerance), "keeps its place and runs at double speed");

            handle.TimeScale = 0f;
            scene.Clock.Advance(1f);
            Assert.That(TestScene.Opacity(chevron), Is.EqualTo(0.75f).Within(Tolerance), "zero holds it");

            handle.TimeScale = 1f;
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(chevron), Is.EqualTo(0.25f).Within(Tolerance), "wraps into the next iteration");
        }

        [Test]
        public void TimeScaleOnTheBuilderAndOnInactiveHandles()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            MotionHandle handle = card.Animate(1f).Ease(Easing.Linear).Opacity(0f, 1f).TimeScale(4f);
            scene.Clock.Advance(0.125f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
            scene.Clock.Advance(0.125f);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(handle.TimeScale, Is.EqualTo(1f), "an inactive handle reads 1");
            handle.TimeScale = 3f;
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => handle.TimeScale = -1f).Message, Does.Contain("GL0152"));
        }

        [Test]
        public void TimeScaleCombinesWithTheGroup()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            GlintGroup group = scene.Clock.Group("ui");
            group.TimeScale = 0.5f;
            MotionHandle handle = card.Play(FadeUp, 1f, ease: Easing.Linear, group: group);
            handle.TimeScale = 4f;
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void ALaterAnimationCoversASharedChannelAndTheLoopShowsAgainAfter()
        {
            TestScene scene = new TestScene();
            VisualElement icon = scene.Add("icon");
            MotionHandle loop = icon.Play(Breathe, 1f, iterations: GlintMotion.Infinite, ease: Easing.Linear);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(icon), Is.EqualTo(0.75f).Within(Tolerance));

            MotionHandle pop = icon.Play(Pop, 0.4f, ease: Easing.Linear);
            Assert.That(TestScene.Opacity(icon), Is.EqualTo(0f).Within(Tolerance), "the pop's first frame shows at once");
            scene.Clock.Advance(0.2f);
            Assert.That(TestScene.Opacity(icon), Is.EqualTo(0.5f).Within(Tolerance), "the pop shows on the shared channel");
            Assert.That(loop.IsActive, Is.True, "the loop keeps running underneath");
            Assert.That(loop.ToString(), Does.Contain("covered"));

            scene.Clock.Advance(0.2f);
            Assert.That(pop.IsActive, Is.False);
            Assert.That(TestScene.Opacity(icon), Is.EqualTo(0.95f).Within(Tolerance), "the loop shows again in the frame the pop ends, at its own place");
            Assert.That(TestScene.ScaleX(icon), Is.EqualTo(1f).Within(Tolerance), "the pop's own channel returns to its underlying value");
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(icon), Is.EqualTo(0.575f).Within(Tolerance));
        }

        [Test]
        public void CancellingTheUpperAnimationRevealsTheLowerOne()
        {
            TestScene scene = new TestScene();
            VisualElement icon = scene.Add("icon");
            icon.Play(Breathe, 1f, iterations: GlintMotion.Infinite, ease: Easing.Linear);
            scene.Clock.Advance(0.5f);
            MotionHandle pop = icon.Play(Pop, 1f, ease: Easing.Linear);
            scene.Clock.Advance(0.1f);
            pop.Cancel();
            Assert.That(TestScene.Opacity(icon), Is.EqualTo(0.8f).Within(Tolerance));
        }

        [Test]
        public void FadeInThenBreathe()
        {
            TestScene scene = new TestScene();
            VisualElement hot = scene.Add("hot");
            hot.Play(FadeUp, 0.5f, fill: Fill.Both, ease: Easing.Linear);
            hot.Play(Breathe, 1f, delay: 0.5f, iterations: GlintMotion.Infinite, direction: PlaybackDirection.Alternate, ease: Easing.Linear);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(hot), Is.EqualTo(0.5f).Within(Tolerance), "the fade shows while the breathe waits");
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(hot), Is.EqualTo(0.625f).Within(Tolerance), "then the breathe takes over");
            scene.Clock.Advance(1f);
            Assert.That(TestScene.Opacity(hot), Is.EqualTo(0.875f).Within(Tolerance), "and keeps alternating");
        }

        [Test]
        public void PopThenBlinkKeepTheirOwnChannels()
        {
            TestScene scene = new TestScene();
            VisualElement core = scene.Add("core");
            Keyframes blink = new Keyframes().At(0f, f => f.Opacity(1f)).At(0.5f, f => f.Opacity(0.25f)).At(1f, f => f.Opacity(1f));
            MotionHandle pop = core.Play(Pop, 0.4f, fill: Fill.Backwards, ease: Easing.Linear);
            MotionHandle blinking = core.Play(blink, 1f, delay: 0.2f, iterations: GlintMotion.Infinite, ease: new Steps(1, StepPosition.JumpEnd));
            scene.Clock.Advance(0.3f);
            Assert.That(TestScene.ScaleX(core), Is.EqualTo(0.875f).Within(Tolerance), "the pop keeps scaling");
            Assert.That(TestScene.Opacity(core), Is.EqualTo(1f).Within(Tolerance), "the blink owns opacity");
            scene.Clock.Advance(0.5f);
            Assert.That(pop.IsActive, Is.False);
            Assert.That(blinking.IsActive, Is.True);
            Assert.That(TestScene.Opacity(core), Is.EqualTo(0.25f).Within(Tolerance));
        }

        [Test]
        public void ATweenCoversALoopUntilItEnds()
        {
            TestScene scene = new TestScene();
            VisualElement wing = scene.Add("wing");
            MotionHandle loop = wing.Play(Pulse, 1f, iterations: GlintMotion.Infinite, ease: Easing.Linear);
            scene.Clock.Advance(0.5f);
            wing.Animate(0.2f).Ease(Easing.Linear).Scale(3f, 3f);
            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.ScaleX(wing), Is.EqualTo(3f).Within(Tolerance));
            Assert.That(TestScene.Opacity(wing), Is.EqualTo(0.44f).Within(Tolerance), "the loop still drives the channel the tween leaves alone");
            scene.Clock.Advance(0.1f);
            Assert.That(loop.IsActive, Is.True);
            Assert.That(TestScene.ScaleX(wing), Is.EqualTo(1.7f).Within(Tolerance), "the loop shows again on scale");
        }

        [Test]
        public void AForwardsFillKeepsCoveringTheLoopBelow()
        {
            TestScene scene = new TestScene();
            VisualElement pip = scene.Add("pip");
            MotionHandle loop = pip.Play(Pulse, 1f, iterations: GlintMotion.Infinite, ease: Easing.Linear);
            scene.Clock.Advance(0.25f);
            pip.FadeOut(0.1f);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(pip), Is.EqualTo(0f), "the faded-out element stays hidden");
            Assert.That(loop.IsActive, Is.True, "the loop keeps scale");
            Assert.That(TestScene.ScaleX(pip), Is.EqualTo(1.75f).Within(Tolerance));

            VisualElement dot = scene.Add("dot");
            MotionHandle blink = dot.Play(Breathe, 1f, iterations: GlintMotion.Infinite);
            scene.Clock.Advance(0.1f);
            dot.FadeOut(0.1f);
            scene.Clock.Advance(0.2f);
            Assert.That(blink.IsActive, Is.False, "a loop left with no channel is cancelled");
            Assert.That(TestScene.Opacity(dot), Is.EqualTo(0f));
        }

        [Test]
        public void PlayingTheSameKeyframesAgainRestartsInsteadOfLayering()
        {
            TestScene scene = new TestScene();
            VisualElement tick = scene.Add("tick");
            MotionHandle first = tick.Play(Pop, 1f, ease: Easing.Linear);
            scene.Clock.Advance(0.5f);
            tick.Play(Pop, 1f, ease: Easing.Linear);
            scene.Clock.Step(0f);
            Assert.That(first.IsActive, Is.False);
        }

        [Test]
        public void LayeringAllocatesNothingPerFrame()
        {
            TestScene scene = new TestScene();
            VisualElement icon = scene.Add("icon");
            icon.Play(Breathe, 1f, iterations: GlintMotion.Infinite);
            icon.Play(Pulse, 0.7f, iterations: GlintMotion.Infinite, delay: -0.2f).TimeScale = 1.5f;
            // Warm up past both loops' iteration boundaries first: Unity 7's CoreCLR can count a one-time runtime
            // allocation (first use, tiered compilation) in the first window when the whole suite runs.
            for (int i = 0; i < 150; i++)
            {
                scene.Clock.Step(1f / 60f);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++)
            {
                scene.Clock.Step(1f / 60f);
            }

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.EqualTo(0));
        }
    }
}

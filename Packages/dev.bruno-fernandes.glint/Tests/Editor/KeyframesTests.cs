using System;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>CSS-style keyframes: per-channel tracks, per-segment easing, missing ends, iterations and direction.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class KeyframesTests
    {
        private const float Tolerance = 1e-3f;

        private static readonly Keyframes Pop = new Keyframes()
            .At(0.0f, f => f.Scale(0.8f).Opacity(0f))
            .At(0.6f, f => f.Scale(1.06f), Ease.Out)
            .At(1.0f, f => f.Scale(1f).Opacity(1f));

        [Test]
        public void PopInterpolatesEachChannelOnItsOwnKeys()
        {
            TestScene scene = new TestScene();
            VisualElement badge = scene.Add("badge");
            badge.Play(Pop, 1f, fill: Fill.Both, ease: Easing.Linear);

            scene.Clock.Advance(0.3f);
            Assert.That(TestScene.ScaleX(badge), Is.EqualTo(0.93f).Within(Tolerance), "0..0.6 segment, linear default");
            Assert.That(TestScene.Opacity(badge), Is.EqualTo(0.3f).Within(Tolerance), "opacity has no 0.6 key");

            scene.Clock.Advance(0.5f);
            float expected = 1.06f + ((1f - 1.06f) * Ease.Out.Evaluate(0.5f));
            Assert.That(TestScene.ScaleY(badge), Is.EqualTo(expected).Within(Tolerance), "0.6..1 segment uses the key's easing");
            Assert.That(TestScene.Opacity(badge), Is.EqualTo(0.8f).Within(Tolerance), "opacity's 0..1 segment ignores the 0.6 key's easing");

            scene.Clock.Settle();
            Assert.That(TestScene.ScaleX(badge), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(TestScene.Opacity(badge), Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void PlayWritesTheFirstFrameAtCreationUnlessDelayedWithoutBackwardsFill()
        {
            TestScene scene = new TestScene();
            VisualElement now = scene.Add("now");
            VisualElement later = scene.Add("later");
            VisualElement waiting = scene.Add("waiting");
            now.Play(Pop, 0.4f);
            later.Play(Pop, 0.4f, delay: 0.2f);
            waiting.Play(Pop, 0.4f, delay: 0.2f, fill: Fill.Backwards);
            Assert.That(TestScene.Opacity(now), Is.EqualTo(0f));
            Assert.That(TestScene.ScaleX(now), Is.EqualTo(0.8f).Within(Tolerance));
            Assert.That(TestScene.OpacityInline(later), Is.False);
            Assert.That(TestScene.Opacity(waiting), Is.EqualTo(0f));
        }

        [Test]
        public void MissingEndKeyKeepsTheValueFromBeforeTheFirstFrame()
        {
            TestScene scene = new TestScene();
            VisualElement element = scene.Add("e");
            element.style.opacity = 0.4f;
            Keyframes fadeFromZero = new Keyframes().At(0f, f => f.Opacity(0f));
            element.Play(fadeFromZero, 1f, ease: Easing.Linear, fill: Fill.Forwards);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0f));
            scene.Clock.Settle();
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0.4f).Within(Tolerance), "the 100% value is the element's value before the animation");
        }

        [Test]
        public void DefaultSegmentEasingIsCssEase()
        {
            TestScene scene = new TestScene();
            VisualElement element = scene.Add("e");
            Keyframes fade = new Keyframes().At(0f, f => f.Opacity(0f)).At(1f, f => f.Opacity(1f));
            element.Play(fade, 1f, fill: Fill.Forwards);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(CubicBezier.Ease.Evaluate(0.25f)).Within(Tolerance));
        }

        [Test]
        public void KeyEasingOnlyShapesChannelsSetAtThatKey()
        {
            TestScene scene = new TestScene();
            VisualElement element = scene.Add("e");
            Keyframes frames = new Keyframes()
                .At(0f, f => f.Opacity(0f), new Steps(1))
                .At(0f, f => f.TranslateX(0f))
                .At(1f, f => f.Opacity(1f).TranslateX(100f));
            element.Play(frames, 1f, fill: Fill.Forwards, ease: Easing.Linear);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0f), "steps(1) holds the start value");
            Assert.That(TestScene.TranslateX(element), Is.EqualTo(50f).Within(Tolerance), "a later At at the same offset without easing keeps the earlier key's easing only for its own channels");
        }

        [Test]
        public void MissingEndKeysUseTheElementsCurrentValue()
        {
            TestScene scene = new TestScene();
            VisualElement element = scene.Add("e");
            element.style.opacity = 0.4f;
            Keyframes blink = new Keyframes().At(0.5f, f => f.Opacity(1f));
            element.Play(blink, 1f, ease: Easing.Linear);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0.7f).Within(Tolerance));
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0.7f).Within(Tolerance));
        }

        [Test]
        public void ApplyUsesNeutralValuesForMissingEnds()
        {
            VisualElement element = new VisualElement();
            Keyframes grow = new Keyframes().At(0.5f, f => f.Scale(2f).Rotate(90f));
            grow.Apply(element, 0.25f, Easing.Linear);
            Assert.That(TestScene.ScaleX(element), Is.EqualTo(1.5f).Within(Tolerance));
            Assert.That(TestScene.Rotate(element), Is.EqualTo(45f).Within(Tolerance));
        }

        [Test]
        public void ReverseDirectionPlaysBackwards()
        {
            TestScene scene = new TestScene();
            VisualElement element = scene.Add("e");
            Keyframes slide = new Keyframes().At(0f, f => f.TranslateX(0f)).At(1f, f => f.TranslateX(100f));
            element.Play(slide, 1f, direction: PlaybackDirection.Reverse, fill: Fill.Forwards, ease: Easing.Linear);
            scene.Clock.Advance(0.25f);
            Assert.That(TestScene.TranslateX(element), Is.EqualTo(75f).Within(Tolerance));
            scene.Clock.Settle();
            Assert.That(TestScene.TranslateX(element), Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void FractionalIterationsEndPartWay()
        {
            TestScene scene = new TestScene();
            VisualElement element = scene.Add("e");
            Keyframes fade = new Keyframes().At(0f, f => f.Opacity(0f)).At(1f, f => f.Opacity(1f));
            MotionHandle handle = fade.Play(element, 0.4f, iterations: 2.5f, fill: Fill.Forwards, ease: Easing.Linear);
            scene.Clock.Advance(0.5f);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0.25f).Within(Tolerance));
            scene.Clock.Advance(0.5f);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void InfiniteAlternateKeyframesKeepRunning()
        {
            TestScene scene = new TestScene();
            VisualElement element = scene.Add("e");
            Keyframes fade = new Keyframes().At(0f, f => f.Opacity(0.4f)).At(1f, f => f.Opacity(1f));
            MotionHandle handle = element.Play(fade, 1f, iterations: GlintMotion.Infinite, direction: PlaybackDirection.Alternate, ease: Easing.Linear);
            scene.Clock.Advance(1.5f);
            Assert.That(TestScene.Opacity(element), Is.EqualTo(0.7f).Within(Tolerance));
            Assert.That(handle.IsActive, Is.True);
            handle.Cancel();
        }

        [Test]
        public void InvalidKeyframesThrowCodedErrors()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new Keyframes().At(1.5f, f => f.Opacity(0f))).Message, Does.Contain("GL0120"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => new VisualElement().Play(null!, 1f)).Message, Does.Contain("GL0121"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => new VisualElement().Play(Pop, 1f, iterations: 0f)).Message, Does.Contain("GL0106"));
        }

        [Test]
        public void FillNoneRestoresInlineValuesSetBeforeTheAnimation()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.style.opacity = 0.5f;
            card.style.translate = new Translate(new Length(10f), new Length(20f));
            card.style.rotate = new Rotate(new Angle(15f, AngleUnit.Degree));
            Keyframes nudge = new Keyframes()
                .At(0f, f => f.Opacity(0f).TranslateX(-30f))
                .At(1f, f => f.Opacity(1f).TranslateX(0f));
            card.Play(nudge, 0.4f);
            scene.Clock.Advance(0.2f);
            Assert.That(TestScene.Opacity(card), Is.Not.EqualTo(0.5f), "the animation drives opacity while it runs");

            scene.Clock.Settle();
            Assert.That(card.style.opacity.keyword, Is.EqualTo(StyleKeyword.Undefined), "fill none must not wipe an inline opacity");
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f));
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(10f));
            Assert.That(TestScene.TranslateY(card), Is.EqualTo(20f));
            Assert.That(TestScene.Rotate(card), Is.EqualTo(15f).Within(Tolerance), "channels the animation does not drive are untouched");
        }

        [Test]
        public void FillNoneAfterAnOverwrittenAnimationRestoresTheValueFromBeforeBoth()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.style.opacity = 0.4f;
            Keyframes blink = new Keyframes().At(0f, f => f.Opacity(0f)).At(1f, f => f.Opacity(1f));
            card.Play(blink, 1f);
            scene.Clock.Advance(0.5f);
            card.Play(blink, 0.4f);
            scene.Clock.Settle();
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.4f), "the second animation's start value was the first one's frame, not the underlying value");

            VisualElement plain = scene.Add("plain");
            plain.Play(blink, 0.4f);
            scene.Clock.Settle();
            Assert.That(TestScene.OpacityInline(plain), Is.False, "with no inline value the element returns to its USS");
        }

        [TestCase(0.0, 0f)]
        [TestCase(0.25, 0.5f)]
        [TestCase(0.5, 1f)]
        [TestCase(0.75, 0.5f)]
        [TestCase(1.0, 0f)]
        [TestCase(2.25, 0.5f)]
        public void PulseGoesUpAndBackDownEachPeriod(double time, float expected)
        {
            Assert.That(Keyframes.Pulse(time, 1f, Easing.Linear), Is.EqualTo(expected).Within(1e-4f));
        }
    }
}

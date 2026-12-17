using System;
using System.Collections;
using System.Globalization;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Edit-mode stepping, per-channel clearing, cancel before the first step, parsing and culture.</summary>
    public sealed class ReviewFixTests
    {
        private const float Tolerance = 1e-3f;

        [UnityTest]
        public IEnumerator SharedClockStepsInEditMode()
        {
            Assert.That(Application.isPlaying, Is.False);
            VisualElement panel = new VisualElement { name = "panel" };
            float value = 0f;
            MotionHandle tween = GlintMotion.Tween(0f, 1f, 0.05f, v => value = v);
            MotionHandle fade = panel.FadeIn(0.05f);
            Assert.That(TestScene.Opacity(panel), Is.EqualTo(0f), "first frame written at creation");

            double deadline = EditorApplication.timeSinceStartup + 5d;
            while ((tween.IsActive || fade.IsActive) && EditorApplication.timeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(tween.IsActive, Is.False, "the editor update steps the shared clock");
            Assert.That(value, Is.EqualTo(1f));
            Assert.That(fade.IsActive, Is.False);
            Assert.That(TestScene.OpacityInline(panel), Is.False, "FadeIn ends with its inline opacity cleared");
        }

        [UnityTest]
        public IEnumerator AwaitResumesInEditMode()
        {
            bool resumed = false;
            Await();
            double deadline = EditorApplication.timeSinceStartup + 5d;
            while (!resumed && EditorApplication.timeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(resumed, Is.True);

            async void Await()
            {
                await GlintMotion.Wait(0.02f);
                resumed = true;
            }
        }

        [UnityTest]
        public IEnumerator AutoStepOffStopsEditModeStepping()
        {
            GlintMotion.AutoStep = false;
            try
            {
                double start = GlintMotion.Clock.Time;
                for (int i = 0; i < 5; i++)
                {
                    yield return null;
                }

                Assert.That(GlintMotion.Clock.Time, Is.EqualTo(start));
            }
            finally
            {
                GlintMotion.AutoStep = true;
            }
        }

        [Test]
        public void AutoStepIsClampedToMaxAutoStep()
        {
            GlintClock clock = GlintClock.Manual();
            clock.AutoStep(5f);
            Assert.That(clock.Time, Is.EqualTo(GlintClock.DefaultMaxAutoStep).Within(1e-6));
            clock.MaxAutoStep = 0.25f;
            clock.AutoStep(5f);
            Assert.That(clock.Time, Is.EqualTo(0.35f).Within(1e-6));
            clock.Step(5f);
            Assert.That(clock.Time, Is.EqualTo(5.35f).Within(1e-6), "explicit steps are never clamped");
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.MaxAutoStep = 0f);
        }

        [Test]
        public void ShaderTimeWrapsKeepingPrecision()
        {
            double twoDays = 2d * 24d * 3600d;
            Assert.That(GlintClock.ShaderTime(twoDays + 1.25d), Is.EqualTo(1.25f));
            Assert.That(GlintClock.ShaderTime(GlintClock.ShaderTimePeriod - 0.5d), Is.EqualTo(3599.5f));
        }

        [Test]
        public void EndingMotionKeepsTheOtherAxisOfANewerMotion()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(1f).Ease(Easing.Linear).Translate(Vector2.zero, new Vector2(10f, 20f));
            scene.Clock.Advance(0.5f);
            card.Animate(2f).Ease(Easing.Linear).TranslateX(0f, 100f);
            scene.Clock.Advance(0.75f);

            Assert.That(card.style.translate.keyword, Is.EqualTo(StyleKeyword.Undefined), "the first motion's end must not wipe translate");
            Assert.That(TestScene.TranslateX(card), Is.EqualTo(37.5f).Within(0.5f), "translateX still follows the second motion");
            Assert.That(TestScene.TranslateY(card), Is.EqualTo(0f), "the ended axis returns to neutral");

            scene.Clock.Settle();
            Assert.That(card.style.translate.keyword, Is.EqualTo(StyleKeyword.Null), "cleared once no motion drives translate");
        }

        [Test]
        public void EndingMotionKeepsTheOtherScaleAxis()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            card.Animate(1f).Ease(Easing.Linear).Scale(0.5f, 1f);
            scene.Clock.Advance(0.5f);
            card.Animate(2f).Ease(Easing.Linear).ScaleY(1f, 2f);
            scene.Clock.Advance(0.75f);

            Assert.That(card.style.scale.keyword, Is.EqualTo(StyleKeyword.Undefined));
            Assert.That(TestScene.ScaleY(card), Is.GreaterThan(1.3f));
            Assert.That(TestScene.ScaleX(card), Is.EqualTo(1f));
        }

        [Test]
        public void CancelBeforeTheFirstStepRestoresTheStyle()
        {
            TestScene scene = new TestScene();
            VisualElement styled = scene.Add("styled");
            VisualElement plain = scene.Add("plain");
            styled.style.opacity = 0.5f;

            MotionHandle styledHandle = styled.Animate(1f).Opacity(0.2f, 1f);
            MotionHandle plainHandle = plain.FadeIn();
            Assert.That(TestScene.Opacity(styled), Is.EqualTo(0.2f), "primed");
            Assert.That(TestScene.Opacity(plain), Is.EqualTo(0f), "primed");

            styledHandle.Cancel();
            plainHandle.Cancel();
            Assert.That(TestScene.Opacity(styled), Is.EqualTo(0.5f), "the inline value from before the motion is back");
            Assert.That(TestScene.OpacityInline(plain), Is.False, "no inline opacity left behind");
        }

        [Test]
        public void StopAnimationsReachesEveryClock()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            GlintClock other = GlintClock.Manual();
            MotionHandle onOther = card.Animate(1f).In(other.Group("fx")).Opacity(0f, 1f);
            MotionHandle onScene = card.Animate(1f).TranslateX(0f, 10f);

            Assert.That(card.IsAnimating(), Is.True);
            Assert.That(card.StopAnimations(), Is.EqualTo(2));
            Assert.That(onOther.IsActive, Is.False);
            Assert.That(onScene.IsActive, Is.False);
            Assert.That(card.IsAnimating(), Is.False);
        }

        [Test]
        public void PercentTranslateIsReadInPixels()
        {
            Assert.That(StyleChannels.Pixels(Length.Percent(50f), 200f), Is.EqualTo(100f));
            Assert.That(StyleChannels.Pixels(Length.Percent(50f), float.NaN), Is.EqualTo(0f), "no layout yet");
            Assert.That(StyleChannels.Pixels(new Length(12f), 200f), Is.EqualTo(12f));

            VisualElement card = new VisualElement();
            card.style.translate = new Translate(Length.Percent(50f), new Length(4f));
            Assert.That(StyleChannels.Read(card, StyleChannels.TranslateXIndex), Is.EqualTo(0f), "50% of an element with no layout, not 50 px");
            Assert.That(StyleChannels.Read(card, StyleChannels.TranslateYIndex), Is.EqualTo(4f));
        }

        [TestCase("cubic-bezier(0, 1e999, 1, 1)")]
        [TestCase("cubic-bezier(0, -1e999, 1, 1)")]
        [TestCase("cubic-bezier(0, 0, 1, infinity)")]
        [TestCase("cubic-bezier(0, nan, 1, 1)")]
        public void TryParseRejectsNonFiniteNumbers(string css)
        {
            Assert.That(Easing.TryParse(css, out _), Is.False);
            Assert.Throws<FormatException>(() => Easing.Parse(css));
        }

        [Test]
        public void ParsingAndTextIgnoreTheCurrentCulture()
        {
            CultureInfo previous = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                Assert.That(Easing.Parse("cubic-bezier(0.25, 0.1, 0.25, 1)"), Is.EqualTo((Easing)CubicBezier.Ease));
                Assert.That(Easing.Parse("steps(4, jump-end)").ToString(), Is.EqualTo("steps(4, jump-end)"));
                Assert.That(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f).ToString(), Is.EqualTo("cubic-bezier(0.2, 0.8, 0.2, 1)"));

                TestScene scene = new TestScene();
                VisualElement card = scene.Add("card");
                MotionHandle handle = card.Animate(1.5f).Ease(Easing.Linear).Opacity(0f, 0.5f).Delay(0.25f);
                scene.Clock.Step(0.75f);
                string text = scene.Clock.Describe();
                StringAssert.Contains("t=0.75s", text);
                StringAssert.Contains("1.5s", text);
                StringAssert.Contains("delay 0.25s", text);
                StringAssert.Contains("opacity 0->0.5", handle.ToString());
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = previous;
            }
        }
    }
}

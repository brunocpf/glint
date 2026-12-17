using System;
using NUnit.Framework;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Timing functions against CSS reference values.</summary>
    public sealed class EasingTests
    {
        private const float Tolerance = 1e-3f;

        [TestCase(0.1f, 0.0948f)]
        [TestCase(0.25f, 0.4085f)]
        [TestCase(0.5f, 0.8024f)]
        [TestCase(0.75f, 0.9605f)]
        public void CssEaseMatchesBrowserCurve(float t, float expected)
        {
            Assert.That(CubicBezier.Ease.Evaluate(t), Is.EqualTo(expected).Within(Tolerance));
        }

        [Test]
        public void CssKeywordCurvesMatchReferenceSamples()
        {
            Assert.That(CubicBezier.EaseIn.Evaluate(0.5f), Is.EqualTo(0.3154f).Within(Tolerance));
            Assert.That(CubicBezier.EaseOut.Evaluate(0.5f), Is.EqualTo(0.6846f).Within(Tolerance));
            Assert.That(CubicBezier.EaseInOut.Evaluate(0.5f), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(CubicBezier.EaseInOut.Evaluate(0.25f), Is.EqualTo(0.1292f).Within(Tolerance));
            Assert.That(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f).Evaluate(0.25f), Is.EqualTo(0.7673f).Within(Tolerance));
        }

        [Test]
        public void OvershootingCurveLeavesZeroToOne()
        {
            Assert.That(Ease.OutBack.Evaluate(0.5f), Is.EqualTo(1.0874f).Within(Tolerance));
        }

        [Test]
        public void EndpointsAreExactAndLinearIsIdentity()
        {
            foreach (Easing easing in new[] { Ease.Css, Ease.Out, Ease.In, Ease.InOut, Ease.OutBack, Ease.OutBounce, Ease.OutElastic })
            {
                Assert.That(easing.Evaluate(0f), Is.EqualTo(0f).Within(1e-5f), easing.ToString());
                Assert.That(easing.Evaluate(1f), Is.EqualTo(1f).Within(1e-5f), easing.ToString());
            }

            Assert.That(Easing.Linear.Evaluate(0.37f), Is.EqualTo(0.37f));
            Assert.That(default(Easing).IsLinear, Is.True);
            Assert.That(CubicBezier.Linear.Evaluate(0.37f), Is.EqualTo(0.37f).Within(1e-6f));
        }

        [Test]
        public void BezierXOutsideUnitRangeThrowsCodedError()
        {
            ArgumentOutOfRangeException error = Assert.Throws<ArgumentOutOfRangeException>(() => CubicBezier.Css(1.2f, 0f, 0.5f, 1f));
            Assert.That(error.Message, Does.Contain("GL0110"));
        }

        [TestCase(StepPosition.JumpEnd, 4, 0f, 0f)]
        [TestCase(StepPosition.JumpEnd, 4, 0.24f, 0f)]
        [TestCase(StepPosition.JumpEnd, 4, 0.25f, 0.25f)]
        [TestCase(StepPosition.JumpEnd, 4, 0.99f, 0.75f)]
        [TestCase(StepPosition.JumpEnd, 4, 1f, 1f)]
        [TestCase(StepPosition.JumpStart, 4, 0f, 0.25f)]
        [TestCase(StepPosition.JumpStart, 4, 0.5f, 0.75f)]
        [TestCase(StepPosition.JumpStart, 4, 1f, 1f)]
        [TestCase(StepPosition.JumpNone, 5, 0f, 0f)]
        [TestCase(StepPosition.JumpNone, 5, 0.2f, 0.25f)]
        [TestCase(StepPosition.JumpNone, 5, 0.99f, 1f)]
        [TestCase(StepPosition.JumpNone, 5, 1f, 1f)]
        [TestCase(StepPosition.JumpBoth, 3, 0f, 0.25f)]
        [TestCase(StepPosition.JumpBoth, 3, 0.34f, 0.5f)]
        [TestCase(StepPosition.JumpBoth, 3, 0.99f, 0.75f)]
        [TestCase(StepPosition.JumpBoth, 3, 1f, 1f)]
        public void StepsFollowCssStepPositions(StepPosition position, int count, float t, float expected)
        {
            Assert.That(new Steps(count, position).Evaluate(t), Is.EqualTo(expected).Within(1e-6f));
        }

        [Test]
        public void StepsRejectCountsCssRejects()
        {
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Steps(0)).Message, Does.Contain("GL0111"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => _ = new Steps(1, StepPosition.JumpNone)).Message, Does.Contain("GL0111"));
        }

        [Test]
        public void ParseReadsCssKeywordsAndFunctions()
        {
            Assert.That(Easing.Parse("linear"), Is.EqualTo(Easing.Linear));
            Assert.That(Easing.Parse("ease"), Is.EqualTo((Easing)CubicBezier.Ease));
            Assert.That(Easing.Parse(" Ease-In-Out "), Is.EqualTo((Easing)CubicBezier.EaseInOut));
            Assert.That(Easing.Parse("ease-in"), Is.EqualTo((Easing)CubicBezier.EaseIn));
            Assert.That(Easing.Parse("ease-out"), Is.EqualTo((Easing)CubicBezier.EaseOut));
            Assert.That(Easing.Parse("cubic-bezier(.2,.8,.2,1)"), Is.EqualTo((Easing)CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f)));
            Assert.That(Easing.Parse("cubic-bezier( 0.34 , 1.56, 0.64, 1 )"), Is.EqualTo((Easing)CubicBezier.Css(0.34f, 1.56f, 0.64f, 1f)));
            Assert.That(Easing.Parse("steps(4, jump-end)"), Is.EqualTo((Easing)new Steps(4)));
            Assert.That(Easing.Parse("STEPS(3)"), Is.EqualTo((Easing)new Steps(3, StepPosition.JumpEnd)));
            Assert.That(Easing.Parse("steps(2, start)"), Is.EqualTo((Easing)new Steps(2, StepPosition.JumpStart)));
            Assert.That(Easing.Parse("steps(3, jump-both)"), Is.EqualTo((Easing)new Steps(3, StepPosition.JumpBoth)));
            Assert.That(Easing.Parse("step-start").Evaluate(0f), Is.EqualTo(1f));
            Assert.That(Easing.Parse("step-end").Evaluate(0.99f), Is.EqualTo(0f));
        }

        [TestCase("bogus")]
        [TestCase("")]
        [TestCase("cubic-bezier(2, 0, 0, 1)")]
        [TestCase("cubic-bezier(0.1, 0.2, 0.3)")]
        [TestCase("steps(1, jump-none)")]
        [TestCase("steps(0)")]
        [TestCase("steps(2, sideways)")]
        [TestCase("linear(0, 0.5, 1)")]
        public void ParseRejectsUnsupportedText(string css)
        {
            Assert.That(Easing.TryParse(css, out _), Is.False);
            Assert.That(Assert.Throws<FormatException>(() => Easing.Parse(css)).Message, Does.Contain("GL0112"));
        }

        [Test]
        public void ToStringRoundTripsThroughParse()
        {
            foreach (Easing easing in new Easing[] { Easing.Linear, CubicBezier.Ease, CubicBezier.EaseInOut, CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f), new Steps(5, StepPosition.JumpNone), Ease.OutBack })
            {
                Assert.That(Easing.Parse(easing.ToString()), Is.EqualTo(easing), easing.ToString());
            }

            Assert.That(Ease.OutBounce.ToString(), Is.EqualTo("out-bounce"));
        }

        [Test]
        public void CustomEasingCallsTheFunction()
        {
            Easing square = Easing.Custom(t => t * t, "square");
            Assert.That(square.Evaluate(0.5f), Is.EqualTo(0.25f));
            Assert.That(square.ToString(), Is.EqualTo("square"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => Easing.Custom(null!)).Message, Does.Contain("GL0130"));
        }
    }
}

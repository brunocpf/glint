using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Clock-wide pause and time scale, group time, seeking and scrubbing groups and sequences.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class ScrubTests
    {
        private const float Frame = 1f / 60f;
        private const float Tolerance = 1e-3f;

        private static readonly Keyframes Fade = new Keyframes()
            .At(0f, f => f.Opacity(0f))
            .At(1f, f => f.Opacity(1f));

        [Test]
        public void PausedClockFreezesEverythingAndResumesWhereItWas()
        {
            TestScene scene = new TestScene();
            VisualElement card = scene.Add("card");
            GlintGroup ui = scene.Clock.Group("ui");
            float tween = 0f;
            scene.Clock.Tween(0f, 1f, 1f, v => tween = v).Ease(Easing.Linear);
            card.Play(Fade, 1f, ease: Easing.Linear, group: ui);
            scene.Clock.Advance(0.25f);
            scene.Clock.Paused = true;
            scene.Clock.Advance(0.5f);
            Assert.That(scene.Clock.Time, Is.EqualTo(0.25).Within(1e-5), "no time passes while paused");
            Assert.That(ui.Time, Is.EqualTo(0.25).Within(1e-5));
            Assert.That(tween, Is.EqualTo(0.25f).Within(Tolerance));
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.25f).Within(Tolerance));
            Assert.That(scene.Clock.Settle(1f), Is.False, "a paused clock never settles");
            Assert.That(scene.Clock.Describe(), Does.Contain("paused"));

            scene.Clock.Paused = false;
            scene.Clock.Advance(0.25f);
            Assert.That(tween, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(TestScene.Opacity(card), Is.EqualTo(0.5f).Within(Tolerance));
        }

        [Test]
        public void ClockTimeScaleScalesTimeAndCombinesWithGroups()
        {
            GlintClock clock = GlintClock.Manual();
            GlintGroup slow = clock.Group("slow");
            slow.TimeScale = 0.5f;
            float plain = 0f;
            float grouped = 0f;
            clock.Tween(0f, 1f, 1f, v => plain = v).Ease(Easing.Linear);
            clock.Tween(0f, 1f, 1f, v => grouped = v).Ease(Easing.Linear).In(slow);
            clock.TimeScale = 2f;
            clock.Advance(0.25f);
            Assert.That(clock.Time, Is.EqualTo(0.5).Within(1e-5));
            Assert.That(plain, Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(grouped, Is.EqualTo(0.25f).Within(Tolerance));
            Assert.That(slow.Time, Is.EqualTo(0.25).Within(1e-5));
            clock.TimeScale = 0f;
            clock.Advance(0.25f);
            Assert.That(plain, Is.EqualTo(0.5f).Within(Tolerance), "time scale 0 holds still");
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => clock.TimeScale = -1f).Message, Does.Contain("GL0152"));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => clock.TimeScale = float.NaN).Message, Does.Contain("GL0152"));
        }

        [Test]
        public void SeekForwardPlaysOnlyTheGroupEvenWhilePaused()
        {
            TestScene scene = new TestScene();
            VisualElement intro = scene.Add("intro");
            VisualElement hud = scene.Add("hud");
            GlintGroup timeline = scene.Clock.Group("timeline");
            intro.Play(Fade, 1f, ease: Easing.Linear, group: timeline);
            hud.Play(Fade, 1f, ease: Easing.Linear);
            scene.Clock.Paused = true;
            timeline.Seek(0.6f);
            Assert.That(timeline.Time, Is.EqualTo(0.6).Within(1e-5));
            Assert.That(TestScene.Opacity(intro), Is.EqualTo(0.6f).Within(Tolerance));
            Assert.That(scene.Clock.Time, Is.EqualTo(0d), "the clock's time doesn't move");
            Assert.That(TestScene.Opacity(hud), Is.EqualTo(0f).Within(Tolerance), "motions outside the group stay put");

            timeline.Advance(Frame);
            Assert.That(TestScene.Opacity(intro), Is.EqualTo(0.6f + Frame).Within(Tolerance), "frame stepping");
        }

        [Test]
        public void SeekBackwardNeedsRebuildAndReplaysFromZero()
        {
            TestScene scene = new TestScene();
            VisualElement intro = scene.Add("intro");
            GlintGroup timeline = scene.Clock.Group("timeline");
            int builds = 0;
            void Build()
            {
                builds++;
                intro.Play(Fade, 1f, ease: Easing.Linear, fill: Fill.Both, group: timeline);
            }

            Build();
            timeline.Seek(0.8f);
            Assert.That(Assert.Throws<InvalidOperationException>(() => timeline.Seek(0.2f)).Message, Does.Contain("GL0162"));

            timeline.Rebuild = Build;
            timeline.Seek(0.2f);
            Assert.That(builds, Is.EqualTo(2));
            Assert.That(timeline.Time, Is.EqualTo(0.2).Within(1e-5));
            Assert.That(TestScene.Opacity(intro), Is.EqualTo(0.2f).Within(Tolerance));
            timeline.Seek(1.5f);
            Assert.That(TestScene.Opacity(intro), Is.EqualTo(1f).Within(Tolerance));
            timeline.Seek(0.5f);
            Assert.That(TestScene.Opacity(intro), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(Assert.Throws<ArgumentOutOfRangeException>(() => timeline.Seek(-1f)).Message, Does.Contain("GL0105"));
        }

        [Test]
        public void SequenceInAGroupPausesAndSeeksAsAWhole()
        {
            TestScene scene = new TestScene();
            VisualElement title = scene.Add("title");
            VisualElement button = scene.Add("button");
            GlintGroup timeline = scene.Clock.Group("timeline");
            var log = new List<string>();
            scene.Clock.Sequence()
                .Then(title.Play(Fade, 0.5f, fill: Fill.Forwards, ease: Easing.Linear))
                .Then(0.25f)
                .Then(() => log.Add("pop"))
                .Then(() => button.Play(Fade, 0.5f, ease: Easing.Linear))
                .In(timeline);

            timeline.Paused = true;
            scene.Clock.Advance(1f);
            Assert.That(timeline.Time, Is.EqualTo(0d));
            Assert.That(log, Is.Empty, "the paused group holds the whole sequence");

            timeline.Seek(1f);
            Assert.That(TestScene.Opacity(title), Is.EqualTo(1f).Within(Tolerance));
            Assert.That(log, Is.EqualTo(new[] { "pop" }));
            Assert.That(TestScene.Opacity(button), Is.EqualTo(0.5f).Within(2 * Frame / 0.5f), "button started at 0.75 s, half way at 1 s");

            timeline.Paused = false;
            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.Opacity(button), Is.EqualTo(0.7f).Within(2 * Frame / 0.5f));
        }

        [Test]
        public void SequenceInChecksItsArguments()
        {
            GlintClock clock = GlintClock.Manual();
            Sequence sequence = clock.Sequence().Then(0.1f);
            Assert.That(Assert.Throws<ArgumentNullException>(() => sequence.In(null!)).Message, Does.Contain("GL0160"));
            clock.Step(Frame);
            Assert.That(Assert.Throws<InvalidOperationException>(() => sequence.In(clock.Group("late"))).Message, Does.Contain("GL0163"));
        }

        [Test]
        public void ResetZeroesGroupTimes()
        {
            GlintClock clock = GlintClock.Manual();
            GlintGroup group = clock.Group("g");
            clock.Advance(0.5f);
            Assert.That(group.Time, Is.EqualTo(0.5).Within(1e-5));
            clock.Reset();
            Assert.That(group.Time, Is.EqualTo(0d));
        }
    }
}

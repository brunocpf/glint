using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Sequences and staggers.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class SequenceTests
    {
        private const float Tolerance = 1e-3f;

        private static readonly Keyframes Pop = new Keyframes()
            .At(0f, f => f.Scale(0.8f).Opacity(0f))
            .At(1f, f => f.Scale(1f).Opacity(1f));

        [Test]
        public void StagesRunInOrderWithParallelWithAndPauses()
        {
            TestScene scene = new TestScene();
            VisualElement title = scene.Add("title");
            VisualElement subtitle = scene.Add("subtitle");
            VisualElement buttons = scene.Add("buttons");
            List<string> log = new List<string>();

            scene.Clock.Sequence()
                .Then(title.Animate(0.2f).Ease(Easing.Linear).Opacity(0f, 1f).Fill(Fill.Forwards))
                .With(subtitle.Animate(0.3f).Ease(Easing.Linear).TranslateX(-24f, 0f).Fill(Fill.Forwards))
                .Then(0.1f)
                .Then(() => log.Add("before buttons"))
                .Then(() => buttons.Animate(0.2f).Ease(Easing.Linear).Opacity(0f, 1f).Fill(Fill.Forwards))
                .OnComplete(() => log.Add("done"));

            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.Opacity(title), Is.EqualTo(0.5f).Within(Tolerance), "the first stage starts on the sequence's first step");
            Assert.That(TestScene.TranslateX(subtitle), Is.EqualTo(-16f).Within(Tolerance));
            Assert.That(TestScene.OpacityInline(buttons), Is.False);

            scene.Clock.Advance(0.25f);
            Assert.That(log, Is.Empty, "the pause runs until 0.4 s");
            scene.Clock.Advance(0.05f);
            Assert.That(log, Is.EqualTo(new[] { "before buttons" }));

            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.Opacity(buttons), Is.EqualTo(0.5f).Within(Tolerance));
            scene.Clock.Advance(0.1f);
            Assert.That(log, Is.EqualTo(new[] { "before buttons", "done" }));
            Assert.That(scene.Clock.ActiveCount, Is.Zero);
        }

        [Test]
        public void HeldMotionsWaitForTheirStage()
        {
            TestScene scene = new TestScene();
            VisualElement a = scene.Add("a");
            VisualElement b = scene.Add("b");
            scene.Clock.Sequence().Then(a.Animate(0.2f).Opacity(0f, 1f).Fill(Fill.Forwards)).Then(b.Animate(0.2f).Opacity(0f, 1f).Fill(Fill.Forwards));
            scene.Clock.Advance(0.1f);
            Assert.That(TestScene.OpacityInline(b), Is.False);
            StringAssert.Contains("held", scene.Clock.Describe());
            scene.Clock.Settle();
            Assert.That(TestScene.Opacity(b), Is.EqualTo(1f));
        }

        [Test]
        public void SequenceIsAwaitable()
        {
            GlintClock clock = GlintClock.Manual();
            bool done = false;
            Sequence sequence = clock.Sequence().Then(clock.Wait(0.2f)).Then(0.2f);
            Await(sequence, () => done = true);
            clock.Advance(0.3f);
            Assert.That(done, Is.False);
            clock.Advance(0.1f);
            Assert.That(done, Is.True);
        }

        [Test]
        public void CancelStopsTheRunningStageAndHeldMotions()
        {
            GlintClock clock = GlintClock.Manual();
            MotionHandle first = clock.Wait(1f);
            MotionHandle later = clock.Wait(1f);
            Sequence sequence = clock.Sequence().Then(first).Then(later);
            clock.Advance(0.5f);
            sequence.Cancel();
            Assert.That(first.IsActive, Is.False);
            Assert.That(later.IsActive, Is.False);
            Assert.That(sequence.IsActive, Is.False);
            Assert.That(clock.ActiveCount, Is.Zero);
        }

        [Test]
        public void CompleteRunsEveryRemainingStageInOrder()
        {
            TestScene scene = new TestScene();
            VisualElement a = scene.Add("a");
            VisualElement b = scene.Add("b");
            List<string> log = new List<string>();
            Sequence sequence = scene.Clock.Sequence()
                .Then(a.Animate(1f).Opacity(0f, 1f).Fill(Fill.Forwards))
                .Then(5f)
                .Then(() => log.Add("action"))
                .Then(() => b.Animate(1f).Opacity(0f, 0.6f).Fill(Fill.Forwards));
            sequence.Complete();
            Assert.That(TestScene.Opacity(a), Is.EqualTo(1f));
            Assert.That(TestScene.Opacity(b), Is.EqualTo(0.6f).Within(Tolerance));
            Assert.That(log, Is.EqualTo(new[] { "action" }));
            Assert.That(sequence.IsActive, Is.False);
            Assert.That(Assert.Throws<InvalidOperationException>(() => sequence.Then(1f)).Message, Does.Contain("GL0140"));
        }

        [Test]
        public void StaggerOffsetsEachStartByTheInterval()
        {
            TestScene scene = new TestScene();
            VisualElement list = scene.Add("list");
            for (int i = 0; i < 3; i++)
            {
                list.Add(new VisualElement { name = "item" + i });
            }

            MotionHandle all = list.Children().Stagger(0.1f, (element, index) => element.Play(Pop, 0.3f, fill: Fill.Both, ease: Easing.Linear));
            VisualElement[] items = list.Children().ToArray();
            scene.Clock.Advance(0.15f);
            Assert.That(TestScene.Opacity(items[0]), Is.EqualTo(0.5f).Within(Tolerance));
            Assert.That(TestScene.Opacity(items[1]), Is.EqualTo(1f / 6f).Within(Tolerance));
            Assert.That(TestScene.Opacity(items[2]), Is.EqualTo(0f), "backwards fill holds the first frame while waiting");
            Assert.That(all.IsActive, Is.True);
            scene.Clock.Advance(0.35f);
            Assert.That(all.IsActive, Is.False);
            Assert.That(TestScene.Opacity(items[2]), Is.EqualTo(1f));
        }

        private static async void Await(Sequence sequence, Action then)
        {
            await sequence;
            then();
        }
    }
}

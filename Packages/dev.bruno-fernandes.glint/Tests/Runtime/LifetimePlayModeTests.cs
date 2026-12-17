using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>Motions on elements that leave their panel are cancelled, as CSS does for removed elements.</summary>
    public sealed class LifetimePlayModeTests
    {
        private readonly Keyframes _pulse = new Keyframes()
            .At(0f, f => f.Opacity(1f))
            .At(0.5f, f => f.Opacity(0.5f))
            .At(1f, f => f.Opacity(1f));

        private GameObject? _host;
        private PanelSettings? _settings;

        private VisualElement Root => _host!.GetComponent<UIDocument>().rootVisualElement;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _host = new GameObject("Glint lifetime test");
            _host.AddComponent<UIDocument>().panelSettings = _settings;
            yield return null;
            Assert.That(Root.panel, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
            {
                Object.Destroy(_host);
            }

            if (_settings != null)
            {
                Object.Destroy(_settings);
            }
        }

        [Test]
        public void InfiniteMotionOnARemovedElementIsCancelled()
        {
            GlintClock clock = GlintClock.Manual();
            VisualElement card = new VisualElement { name = "card" };
            Root.Add(card);
            card.SetGlintClock(clock);
            MotionHandle handle = card.Play(_pulse, 1f, iterations: GlintMotion.Infinite);
            clock.Step(0.25f);
            Assert.That(handle.IsActive, Is.True);

            card.RemoveFromHierarchy();
            Assert.That(handle.IsActive, Is.False, "removed from its panel: cancelled");
            Assert.That(clock.ActiveCount, Is.Zero);
            Assert.That(clock.Settle(), Is.True, "nothing left to run");
        }

        [Test]
        public void RemovingAnAncestorCancelsDescendantMotionsOnEveryClock()
        {
            VisualElement list = new VisualElement { name = "list" };
            VisualElement item = new VisualElement { name = "item" };
            list.Add(item);
            Root.Add(list);
            GlintClock clock = GlintClock.Manual();
            MotionHandle shared = item.Animate(1f).Opacity(0f, 1f).Loop();
            MotionHandle grouped = item.Animate(1f).In(clock.Group("fx")).TranslateX(0f, 10f).Loop();

            list.RemoveFromHierarchy();
            Assert.That(shared.IsActive, Is.False);
            Assert.That(grouped.IsActive, Is.False);
            Assert.That(item.IsAnimating(), Is.False);
        }

        [Test]
        public void AReattachedElementAnimatesAgain()
        {
            GlintClock clock = GlintClock.Manual();
            VisualElement card = new VisualElement { name = "card" };
            card.SetGlintClock(clock);
            Root.Add(card);
            MotionHandle first = card.Animate(1f).Opacity(0f, 1f);
            card.RemoveFromHierarchy();
            Root.Add(card);
            Assert.That(first.IsActive, Is.False, "a removed element's motions stay cancelled when it comes back");

            MotionHandle second = card.Animate(0.5f).Ease(Easing.Linear).Opacity(0f, 1f).Fill(Fill.Forwards);
            clock.Advance(0.25f);
            Assert.That(card.style.opacity.value, Is.EqualTo(0.5f).Within(1e-3f));
            card.RemoveFromHierarchy();
            Assert.That(second.IsActive, Is.False, "detach is watched again after reattaching");
        }

        [UnityTest]
        public IEnumerator DestroyingThePanelCancelsMotionOnTheSharedClock()
        {
            VisualElement card = new VisualElement { name = "card" };
            Root.Add(card);
            MotionHandle handle = card.Animate(1f).Opacity(0f, 1f).Loop();
            yield return null;
            Assert.That(handle.IsActive, Is.True);

            Object.Destroy(_host);
            _host = null;
            yield return null;
            Assert.That(handle.IsActive, Is.False);
        }

        [Test]
        public void AwaitResumesWhenTheElementIsRemoved()
        {
            VisualElement card = new VisualElement { name = "card" };
            Root.Add(card);
            bool resumed = false;
            Await();
            card.RemoveFromHierarchy();
            Assert.That(resumed, Is.True);

            async void Await()
            {
                await card.Animate(5f).Opacity(0f, 1f);
                resumed = true;
            }
        }

        [UnityTest]
        public IEnumerator PercentTranslateResolvesAgainstLayout()
        {
            VisualElement card = new VisualElement { name = "card" };
            card.style.width = 200f;
            card.style.height = 40f;
            card.style.translate = new Translate(Length.Percent(50f), Length.Percent(25f));
            Root.Add(card);
            yield return null;
            yield return null;
            Assert.That(card.layout.width, Is.EqualTo(200f).Within(1f), "laid out (the panel may round to device pixels)");
            Assert.That(StyleChannels.Read(card, StyleChannels.TranslateXIndex), Is.EqualTo(card.layout.width * 0.5f).Within(1e-3f), "50% of the width, not 50 px");
            Assert.That(StyleChannels.Read(card, StyleChannels.TranslateYIndex), Is.EqualTo(card.layout.height * 0.25f).Within(1e-3f));
        }

        [Test]
        public void DriverRunsJustBeforeUIToolkitRepaints()
        {
            Assert.That(GlintDriver.UsedFallback, Is.False);
            PlayerLoopSystem[] phases = PlayerLoop.GetCurrentPlayerLoop().subSystemList;
            foreach (PlayerLoopSystem phase in phases)
            {
                if (phase.type != typeof(UnityEngine.PlayerLoop.PostLateUpdate))
                {
                    continue;
                }

                PlayerLoopSystem[] systems = phase.subSystemList;
                for (int i = 0; i < systems.Length - 1; i++)
                {
                    if (systems[i].type == typeof(GlintDriver))
                    {
                        Assert.That(systems[i + 1].type.Name, Is.EqualTo(GlintDriver.RepaintSystem));
                        return;
                    }
                }
            }

            Assert.Fail("GlintDriver not found in PostLateUpdate");
        }
    }
}

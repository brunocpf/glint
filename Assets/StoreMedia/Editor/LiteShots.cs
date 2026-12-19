using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.StoreMedia
{
    /// <summary>One README GIF: a scene built in plain USS-style inline styles, and what happens when.</summary>
    internal sealed class LiteShot
    {
        public LiteShot(string name, float duration, Func<VisualElement, Action<float>> build, int width = 640, int height = 360)
        {
            Name = name;
            Duration = duration;
            Build = build;
            Width = width;
            Height = height;
        }

        public string Name { get; }

        /// <summary>Loop length, seconds. The scene starts and ends in the same state, so the GIF loops cleanly.</summary>
        public float Duration { get; }

        /// <summary>Builds the scene under the panel root and returns a callback run with the clock time every frame.</summary>
        public Func<VisualElement, Action<float>> Build { get; }

        /// <summary>Panel size in points (rendered at 2x).</summary>
        public int Width { get; }

        /// <summary>Panel size in points (rendered at 2x).</summary>
        public int Height { get; }
    }

    /// <summary>
    /// The recipe scenes. Each runs the recipe's own code from Documentation~/recipes on the scene's manual clock. The look
    /// follows the Gallery sample's palette (dark slate, one blue accent, plain USS, no art files).
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal static class LiteShots
    {
        private static readonly Color Back = new Color32(16, 18, 24, 255);
        private static readonly Color Card = new Color32(31, 35, 48, 255);
        private static readonly Color Edge = new Color32(52, 58, 78, 255);
        private static readonly Color Text = new Color32(236, 239, 247, 255);
        private static readonly Color Muted = new Color32(140, 148, 168, 255);
        private static readonly Color Accent = new Color32(122, 162, 255, 255);
        private static readonly Color Good = new Color32(92, 214, 150, 255);
        private static readonly Color Hurt = new Color32(255, 96, 112, 255);
        private static readonly Color Trail = new Color32(255, 214, 120, 255);

        public static IReadOnlyList<LiteShot> All { get; } = new[]
        {
            new LiteShot("toast", 3.6f, Toast),
            new LiteShot("hp-bar-trail", 4.4f, HpBar),
            new LiteShot("staggered-list", 3.8f, StaggeredList),
            new LiteShot("number-counter", 3.6f, Counter),
            new LiteShot("gallery", 4.6f, Gallery, 960, 540),
        };

        private const string GalleryUxml = "Assets/Samples/Gallery/Gallery.uxml";

        // The Gallery sample's screen (its own UXML and USS), running the calls GlintGallery makes, on the shot's clock:
        // the opening sequence (card slides up, badge pops, list staggers in, glow breathes), then Damage, Damage, Heal
        // on the HP bar's two Transitions at 1.6, 2.4 and 3.6 s. GlintGallery itself runs on the default clock.
        private static Action<float> Gallery(VisualElement root)
        {
            var tree = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GalleryUxml)
                ?? throw new InvalidOperationException("Link the Gallery sample first (tools/readme_gifs.sh does).");
            tree.CloneTree(root);
            foreach (VisualElement child in root.Children())
            {
                child.style.flexGrow = 1;
            }

            GlintClock clock = root.GetGlintClock();
            VisualElement card = root.Q("card");
            VisualElement badge = root.Q("badge");
            VisualElement list = root.Q("list");
            VisualElement fillBar = root.Q("bar-fill");
            VisualElement trailBar = root.Q("bar-trail");
            Label value = root.Q<Label>("bar-value");
            Keyframes pop = new Keyframes()
                .At(0f, f => f.Scale(0.6f).Opacity(0f))
                .At(0.6f, f => f.Scale(1.12f).Opacity(1f), Ease.Out)
                .At(1f, f => f.Scale(1f));
            Keyframes breathe = new Keyframes()
                .At(0f, f => f.Scale(1f).Opacity(0.7f))
                .At(1f, f => f.Scale(1.08f).Opacity(1f));
            Keyframes rise = new Keyframes()
                .At(0f, f => f.TranslateX(-32f).Opacity(0f))
                .At(1f, f => f.TranslateX(0f).Opacity(1f));
            float health = 100f;
            var fill = new Transition(0.2f, Ease.Out, v =>
            {
                fillBar.style.width = Length.Percent(v);
                value.text = Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture);
            }, health) { Clock = clock };
            var trail = new Transition(0.5f, Ease.InOut, v => trailBar.style.width = Length.Percent(v), health) { Clock = clock, Delay = 0.35f };
            fill.Jump(health);
            trail.Jump(health);
            // Like the sample, the card and badge start as laid out: with Fill.None (the default) a motion returns its element
            // to the inline value set before it, so hiding them here would hide them again once their motions end.
            foreach (VisualElement item in list.Children())
            {
                item.style.opacity = 0;
            }

            void SetHealth(float h)
            {
                health = Mathf.Clamp(h, 0f, 100f);
                fill.Set(health);
                if (health >= trail.Value)
                {
                    trail.Jump(health);
                }
                else
                {
                    trail.Set(health);
                }
            }

            var beats = new List<(float At, Action Run)>
            {
                (0.15f, () =>
                {
                    root.Q("glow").Play(breathe, 0.9f, iterations: GlintMotion.Infinite, direction: PlaybackDirection.Alternate, ease: Ease.InOutSine);
                    card.Animate(0.45f).Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f)).Opacity(0f, 1f).TranslateY(24f, 0f);
                }),
                (0.6f, () =>
                {
                    badge.Play(pop, 0.4f);
                    list.Children().Stagger(0.06f, (item, index) => item.Play(rise, 0.35f, fill: Fill.Both, ease: CubicBezier.EaseOut));
                }),
                (1.6f, () => SetHealth(health - 25f)),
                (2.4f, () => SetHealth(health - 25f)),
                (3.6f, () => SetHealth(100f)),
            };
            int next = 0;
            return t =>
            {
                while (next < beats.Count && t >= beats[next].At)
                {
                    beats[next].Run();
                    next++;
                }
            };
        }

        public static LiteShot Named(string name) =>
            All.FirstOrDefault(s => s.Name == name.Trim()) ?? throw new ArgumentException("No shot named " + name);

        // Toast: enter, wait, exit (Documentation~/recipes/toast.md), shown once at 0.3 s over a quiet game screen.
        private static Action<float> Toast(VisualElement root)
        {
            VisualElement stage = Stage(root);
            Panel(stage, "INVENTORY", 40, 3);
            Panel(stage, "QUEST", 360, 2);

            VisualElement host = new VisualElement { name = "toast-host" };
            host.style.position = Position.Absolute;
            host.style.left = 0;
            host.style.right = 0;
            host.style.bottom = 36;
            host.style.alignItems = Align.Center;
            stage.Add(host);

            bool shown = false;
            return t =>
            {
                if (!shown && t >= 0.3f)
                {
                    shown = true;
                    Show(host, "Progress saved", "Checkpoint reached · Slot 2");
                }
            };
        }

        // A quiet stand-in for a game screen behind the toast.
        private static void Panel(VisualElement stage, string caption, float left, int lines)
        {
            VisualElement panel = Box(stage, Card, 14);
            panel.style.position = Position.Absolute;
            panel.style.left = left;
            panel.style.top = 40;
            panel.style.width = 240;
            panel.style.paddingLeft = 18;
            panel.style.paddingTop = 16;
            panel.style.paddingBottom = 18;
            Border(panel, Edge);
            Label(panel, caption, 11, Accent, true).style.letterSpacing = 20;
            for (int i = 0; i < lines; i++)
            {
                VisualElement line = Box(panel, Edge, 4);
                line.style.height = 10;
                line.style.width = 180 - (i * 40);
                line.style.marginTop = 12;
            }
        }

        // The recipe, with a two-line card in place of the bare Label.
        private static async void Show(VisualElement host, string title, string detail, float seconds = 2.5f)
        {
            VisualElement toast = Box(host, Card, 12);
            toast.style.flexDirection = FlexDirection.Row;
            toast.style.alignItems = Align.Center;
            toast.style.paddingLeft = 16;
            toast.style.paddingRight = 22;
            toast.style.paddingTop = 12;
            toast.style.paddingBottom = 12;
            Border(toast, Edge);
            VisualElement icon = Box(toast, Good, 13);
            icon.style.width = 26;
            icon.style.height = 26;
            icon.style.marginRight = 14;
            icon.style.alignItems = Align.Center;
            icon.style.justifyContent = Justify.Center;
            VisualElement dot = Box(icon, Card, 5);
            dot.style.width = 10;
            dot.style.height = 10;
            VisualElement copy = new VisualElement();
            toast.Add(copy);
            Label(copy, title, 15, Text, true);
            Label(copy, detail, 12, Muted, false);

            await toast.Animate(0.24f)
                .Opacity(0f, 1f)
                .TranslateY(12f, 0f);

            await toast.GetGlintClock().Wait(seconds);
            await toast.FadeOut(0.2f);
            toast.RemoveFromHierarchy();
        }

        // HP bar with a lagging trail (Documentation~/recipes/hp-bar-trail.md): two hits, then a heal.
        private static Action<float> HpBar(VisualElement root)
        {
            VisualElement stage = Stage(root);
            VisualElement card = Box(stage, Card, 14);
            card.style.width = 420;
            card.style.paddingLeft = 24;
            card.style.paddingRight = 24;
            card.style.paddingTop = 20;
            card.style.paddingBottom = 24;
            Border(card, Edge);
            Label(card, "HP", 12, Accent, true).style.letterSpacing = 20;
            VisualElement track = Box(card, Back, 7);
            track.style.height = 18;
            track.style.marginTop = 10;
            track.style.overflow = Overflow.Hidden;
            VisualElement trail = Box(track, Trail, 7);
            trail.style.position = Position.Absolute;
            trail.style.top = 0;
            trail.style.bottom = 0;
            VisualElement fill = Box(track, Good, 7);
            fill.style.position = Position.Absolute;
            fill.style.top = 0;
            fill.style.bottom = 0;
            var bar = new HpBarRecipe(fill, trail);

            var beats = new List<(float At, float Hp)> { (0.5f, 62f), (1.7f, 28f), (3.2f, 100f) };
            int next = 0;
            return t =>
            {
                while (next < beats.Count && t >= beats[next].At)
                {
                    bar.Set(beats[next].Hp);
                    fill.style.backgroundColor = beats[next].Hp < 40 ? Hurt : Good;
                    next++;
                }
            };
        }

        // Staggered list (Documentation~/recipes/staggered-list.md): rows reveal, hold, then fade together for the loop.
        private static Action<float> StaggeredList(VisualElement root)
        {
            VisualElement stage = Stage(root);
            VisualElement list = new VisualElement();
            list.style.width = 360;
            stage.Add(list);
            string[] rows = { "New Game", "Continue", "Load", "Options", "Credits", "Quit" };
            foreach (string row in rows)
            {
                VisualElement item = Box(list, Card, 10);
                item.style.height = 38;
                item.style.marginBottom = 8;
                item.style.paddingLeft = 16;
                item.style.justifyContent = Justify.Center;
                Border(item, Edge);
                Label(item, row, 15, Text, true);
                item.style.opacity = 0;
            }

            bool revealed = false;
            bool hidden = false;
            return t =>
            {
                if (!revealed && t >= 0.25f)
                {
                    revealed = true;
                    ListMotion.Reveal(list);
                }

                if (!hidden && t >= 3.2f)
                {
                    hidden = true;
                    list.Animate(0.4f).Opacity(1f, 0f);
                }
            };
        }

        // Number counter (Documentation~/recipes/number-counter.md): two rewards counting up, then a reset for the loop.
        private static Action<float> Counter(VisualElement root)
        {
            VisualElement stage = Stage(root);
            stage.style.flexDirection = FlexDirection.Row;
            Label gems = Pill(stage, "GEMS", Accent);
            Label coins = Pill(stage, "COINS", Trail);
            var gemCounter = new CounterRecipe(gems, 1240);
            var coinCounter = new CounterRecipe(coins, 48500);
            var beats = new List<(float At, Action Beat)>
            {
                (0.4f, () => gemCounter.Set(12780)),
                (1.2f, () => coinCounter.Set(489800)),
                (2.6f, () => { gemCounter.Set(1240); coinCounter.Set(48500); }),
            };
            int next = 0;
            return t =>
            {
                while (next < beats.Count && t >= beats[next].At)
                {
                    beats[next++].Beat();
                }
            };
        }

        private static Label Pill(VisualElement parent, string caption, Color accent)
        {
            VisualElement pill = Box(parent, Card, 14);
            pill.style.width = 220;
            pill.style.marginLeft = 12;
            pill.style.marginRight = 12;
            pill.style.paddingLeft = 20;
            pill.style.paddingTop = 14;
            pill.style.paddingBottom = 14;
            Border(pill, Edge);
            Label(pill, caption, 11, accent, true).style.letterSpacing = 20;
            return Label(pill, "0", 30, Text, true);
        }

        private static VisualElement Stage(VisualElement root)
        {
            var stage = new VisualElement { name = "stage" };
            stage.style.flexGrow = 1;
            stage.style.backgroundColor = Back;
            stage.style.alignItems = Align.Center;
            stage.style.justifyContent = Justify.Center;
            root.Add(stage);
            return stage;
        }

        private static VisualElement Box(VisualElement parent, Color color, float radius)
        {
            var box = new VisualElement();
            box.style.backgroundColor = color;
            box.style.borderTopLeftRadius = radius;
            box.style.borderTopRightRadius = radius;
            box.style.borderBottomLeftRadius = radius;
            box.style.borderBottomRightRadius = radius;
            parent.Add(box);
            return box;
        }

        private static void Border(VisualElement e, Color color)
        {
            e.style.borderTopWidth = 1;
            e.style.borderBottomWidth = 1;
            e.style.borderLeftWidth = 1;
            e.style.borderRightWidth = 1;
            e.style.borderTopColor = color;
            e.style.borderBottomColor = color;
            e.style.borderLeftColor = color;
            e.style.borderRightColor = color;
        }

        private static Label Label(VisualElement parent, string text, float size, Color color, bool bold)
        {
            var label = new Label(text);
            label.style.fontSize = size;
            label.style.color = color;
            label.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            label.style.marginLeft = 0;
            label.style.paddingLeft = 0;
            parent.Add(label);
            return label;
        }

        // The recipes' classes, as printed in Documentation~/recipes.
        private sealed class HpBarRecipe
        {
            private readonly Transition _fill;
            private readonly Transition _trail;

            public HpBarRecipe(VisualElement fill, VisualElement trail, float percent = 100f)
            {
                _fill = new Transition(0.15f, Ease.Out, v => fill.style.width = Length.Percent(v), percent);
                _trail = new Transition(0.5f, Ease.InOut, v => trail.style.width = Length.Percent(v), percent) { Delay = 0.35f };
                _fill.Jump(percent);
                _trail.Jump(percent);
            }

            public void Set(float percent)
            {
                _fill.Set(percent);
                if (percent >= _trail.Value)
                {
                    _trail.Jump(percent);
                }
                else
                {
                    _trail.Set(percent);
                }
            }
        }

        private sealed class CounterRecipe
        {
            private readonly Label _label;
            private readonly Transition _value;
            private int _shown = int.MinValue;

            public CounterRecipe(Label label, int start = 0)
            {
                _label = label;
                _value = new Transition(0.6f, Ease.OutQuart, Show, start);
                Show(start);
            }

            public MotionHandle Set(int value) => _value.Set(value);

            private void Show(float value)
            {
                int rounded = (int)Math.Round(value);
                if (rounded == _shown)
                {
                    return;
                }

                _shown = rounded;
                _label.text = rounded.ToString("N0", CultureInfo.InvariantCulture);
            }
        }

#if UNITY_6000_7_OR_NEWER
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
        private static class ListMotion
        {
            private static readonly Keyframes RowIn = new Keyframes()
                .At(0f, f => f.Opacity(0f).TranslateY(10f).Scale(0.98f))
                .At(1f, f => f.Opacity(1f).TranslateY(0f).Scale(1f));

            public static MotionHandle Reveal(VisualElement list) =>
                list.Children().Stagger(0.04f, (row, i) => row.Play(RowIn, 0.3f, fill: Fill.Both, ease: Ease.Out));
        }
    }
}

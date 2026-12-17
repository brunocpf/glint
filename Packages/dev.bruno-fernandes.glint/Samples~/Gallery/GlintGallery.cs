using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Samples
{
    /// <summary>
    /// The Glint Motion gallery: one screen that shows <c>FadeIn</c>, <c>Animate</c>, <c>Keyframes</c>,
    /// <c>Stagger</c> and <c>Transition</c>. Put it on the GameObject that holds the <see cref="UIDocument"/> showing
    /// <c>Gallery.uxml</c>, or open the Gallery scene.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class GlintGallery : MonoBehaviour
    {
        // A CSS-style pop: scale overshoots on the way in, per-segment easing on the 0.6 key.
        private readonly Keyframes _pop = new Keyframes()
            .At(0f, f => f.Scale(0.6f).Opacity(0f))
            .At(0.6f, f => f.Scale(1.12f).Opacity(1f), Ease.Out)
            .At(1f, f => f.Scale(1f));

        // A gentle breathing loop, played forever with alternate direction.
        private readonly Keyframes _breathe = new Keyframes()
            .At(0f, f => f.Scale(1f).Opacity(0.7f))
            .At(1f, f => f.Scale(1.08f).Opacity(1f));

        // Each list item rises into place; Fill.Both shows the first frame while it waits for its turn.
        private readonly Keyframes _rise = new Keyframes()
            .At(0f, f => f.TranslateX(-32f).Opacity(0f))
            .At(1f, f => f.TranslateX(0f).Opacity(1f));

        private readonly List<(Button Button, System.Action Action)> _buttons = new List<(Button, System.Action)>();
        private VisualElement? _list;
        private Transition? _fill;
        private Transition? _trail;
        private float _health = 100f;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            VisualElement card = root.Q("card");
            VisualElement badge = root.Q("badge");
            _list = root.Q("list");
            VisualElement fill = root.Q("bar-fill");
            VisualElement trail = root.Q("bar-trail");
            Label value = root.Q<Label>("bar-value");

            _fill = new Transition(0.2f, Ease.Out, v =>
            {
                fill.style.width = Length.Percent(v);
                value.text = Mathf.RoundToInt(v).ToString(CultureInfo.InvariantCulture);
            }, _health);
            _trail = new Transition(0.5f, Ease.InOut, v => trail.style.width = Length.Percent(v), _health) { Delay = 0.35f };
            _fill.Jump(_health);
            _trail.Jump(_health);

            Bind(root, "fade", () => card.FadeIn(0.4f));
            Bind(root, "slide", () => card.Animate(0.45f).Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f)).Opacity(0f, 1f).TranslateY(24f, 0f));
            Bind(root, "pop", () => badge.Play(_pop, 0.4f));
            Bind(root, "stagger", () => Stagger());
            Bind(root, "damage", () => SetHealth(_health - 25f));
            Bind(root, "heal", () => SetHealth(100f));

            // Looping motion is cancelled automatically when the document is disabled and the element leaves its panel.
            root.Q("glow").Play(_breathe, 0.9f, iterations: GlintMotion.Infinite, direction: PlaybackDirection.Alternate, ease: Ease.InOutSine);

            // Opening sequence: the card, then the badge, then the list.
            GlintMotion.Sequence()
                .Then(card.Animate(0.45f).Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f)).Opacity(0f, 1f).TranslateY(24f, 0f))
                .Then(() => badge.Play(_pop, 0.4f))
                .With(Stagger);
        }

        private void OnDisable()
        {
            foreach ((Button button, System.Action action) in _buttons)
            {
                button.clicked -= action;
            }

            _buttons.Clear();
            _fill?.Jump(_health);
            _trail?.Jump(_health);
        }

        private void Bind(VisualElement root, string name, System.Action action)
        {
            Button button = root.Q<Button>(name);
            button.clicked += action;
            _buttons.Add((button, action));
        }

        private MotionHandle Stagger() =>
            _list!.Children().Stagger(0.06f, (item, index) => item.Play(_rise, 0.35f, fill: Fill.Both, ease: CubicBezier.EaseOut));

        private void SetHealth(float health)
        {
            _health = Mathf.Clamp(health, 0f, 100f);
            _fill!.Set(_health);
            if (_health >= _trail!.Value)
            {
                _trail.Jump(_health);
            }
            else
            {
                _trail.Set(_health);
            }
        }
    }
}

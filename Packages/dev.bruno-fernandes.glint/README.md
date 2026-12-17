# Glint Motion

Deterministic motion for Unity UI Toolkit: a steppable clock, tweens, CSS-style
keyframes with `cubic-bezier` easing and fill modes, transitions, sequences and
reduced motion. It's the free, MIT-licensed core of **Glint FX**.

```csharp
using BrunoCPF.Glint;

panel.FadeIn(); // one line, no setup

await card.Animate(0.32f)
    .Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f))
    .Opacity(0f, 1f)
    .TranslateY(16f, 0f);

static readonly Keyframes Pop = new Keyframes()
    .At(0.0f, f => f.Scale(0.8f).Opacity(0f))
    .At(0.6f, f => f.Scale(1.06f), Ease.Out)
    .At(1.0f, f => f.Scale(1f).Opacity(1f));

list.Children().Stagger(0.04f, (el, i) => el.Play(Pop, 0.3f, fill: Fill.Both));

// Tests and captures: a clock that only moves when you step it.
var clock = GlintClock.Manual();
root.SetGlintClock(clock);
clock.Advance(0.25f);
```

- Requires Unity 6000.0 or newer. No dependencies.
- Works with Domain Reload disabled (Enter Play Mode Options).
- Running motion allocates nothing per frame.
- Docs: [Documentation~/index.md](Documentation~/index.md). Agents: [llms.txt](llms.txt).

Glint FX (paid) adds filters, text effects, shapes, shadows, particles, spatial
focus and browser-matched blending on top of this exact package.

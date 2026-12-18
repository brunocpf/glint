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

- Requires Unity 6000.7 (6.7) or newer, and compiles on Unity 7. Unity 6.7 is the oldest editor it has been built
  and tested on; it may work on earlier Unity 6 releases but they are not supported. Its only dependency is the
  built-in UI Toolkit module.
- Shared-clock motion runs in Play mode, players and Edit mode (editor windows animate).
- Motions on an element that leaves its panel are cancelled, as in CSS.
- Works with Domain Reload disabled (Enter Play Mode Options).
- Start loops partway with a negative delay, change a running motion's speed with `handle.TimeScale` without a
  jump, and layer several animations on one element like a CSS `animation` list.
- Running motion allocates nothing per frame.
- Docs: [Documentation~/index.md](Documentation~/index.md). Agents: [llms.txt](llms.txt).
- Sample: **Gallery** (Package Manager > Samples), one screen showing each feature with no art files.

Glint FX (paid) adds filters, text effects, shapes, shadows, particles, spatial
focus and browser-matched blending on top of this exact package.

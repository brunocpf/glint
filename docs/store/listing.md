# Asset Store listing: Glint Motion 1.0.0

Copy for the publisher portal. This file is outside the package folder, so it doesn't ship. Every feature claim is
checked against `Packages/dev.bruno-fernandes.glint/Documentation~` (index.md, AGENTS.md, errors.md, recipes) and the
CHANGELOG.

## Title

Glint Motion: UI Toolkit Tweens & Keyframes

## Short description

Free, MIT-licensed motion for UI Toolkit: tweens, CSS-style keyframes, cubic-bezier easing and a steppable clock. The core of Glint FX.

(135 characters.)

## Full description

**Next-level effects and motion for UI Toolkit starts here.** Glint Motion is the free motion core of Glint: tweens,
CSS-style keyframes and transitions for UI Toolkit, written in plain C#, on a clock you can step frame by frame.
One line gets you started; every option has a name you already know from CSS.

```csharp
using BrunoCPF.Glint;

panel.FadeIn();

await card.Animate(0.32f)
    .Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f))
    .Opacity(0f, 1f)
    .TranslateY(16f, 0f);
```

### Tweens with a fluent API
- `element.Animate(seconds)` over opacity, translate, scale, rotate, or any value through `Custom`.
- `FadeIn` and `FadeOut` with no setup.
- Fill modes, delays, loops, alternate and reverse directions, as in CSS.
- Every motion returns a handle you can `await`, cancel, complete or speed up (`TimeScale`) without a restart.

### Keyframes, as in CSS
- `@keyframes` in C#: each channel is its own track, with easing per segment.
- `cubic-bezier()`, `steps()` with all four jump positions, a CSS timing-function parser, and a named easing set
  (Sine, Quad, Cubic, Back, Bounce, Elastic and more).
- Negative delays start a loop partway through, so a row of icons pulses out of step.
- Several animations on one element layer like a CSS `animation` list.

### Transitions, sequences and stagger
- `Transition` retargets from wherever the value is, like a browser transition: ideal for HP bars and counters.
- `Sequence` runs stages one after another; `Stagger` reveals a list item by item.

### A clock you control
- The shared clock runs by itself in Play mode, in players and in Edit mode (editor windows animate too).
- Pause or slow everything at once, or only a named group (pause the battle, keep the menu moving).
- Scrub a group to any time with `Seek`, forward or backward.
- A manual clock steps exact frames, so tests and screenshots are deterministic.
- Reduced motion: one flag jumps motion to its end state (plain fades keep playing unless you say otherwise).

### Built for production
- Running motion allocates nothing per frame.
- Works with Domain Reload disabled (Enter Play Mode Options).
- Motions on an element that leaves its panel are cancelled, as in CSS, and their awaiters resume.
- Coded, actionable errors (GL01xx) with a reference page.
- No dependencies beyond Unity's built-in UI Toolkit module.

### Made for AI coding agents too
The package ships an `llms.txt` entry point and an agent guide (`Documentation~/AGENTS.md`) with the full API table and
the rules that keep motion deterministic, so coding assistants use it correctly the first time.

### Want effects as well?
**Glint FX** (paid) builds on this exact package and adds filters, gradient text, shapes, shadows and glows,
particles, screen transitions, spatial focus navigation and CSS authoring in USS. Glint FX includes Glint Motion, so
you never need both.

## Compatibility

| | |
| --- | --- |
| Unity | 6000.7 (Unity 6.7) or newer; also compiles on Unity 7. Earlier Unity 6 releases are not supported. |
| Render pipelines | No pipeline-specific code: Glint Motion only writes UI Toolkit style properties and draws nothing itself. Its own tests run on the Built-in pipeline; Glint FX's tests exercise the same runtime on URP. HDRP isn't in the test matrix, but nothing in the package depends on the pipeline. |
| Platforms | Plain C# with no native or platform-specific code. |
| Dependencies | `com.unity.modules.uielements` (built in). |
| Scripting | C# 9, .NET Standard 2.1. |

## What's included

- The `dev.bruno-fernandes.glint` package: runtime, EditMode and PlayMode tests.
- **Gallery** sample (Package Manager > Samples): one screen showing `FadeIn`, `Animate`, `Keyframes`, `Stagger`,
  `Sequence` and `Transition`. No art files.
- Offline documentation (`Documentation~/index.md`), an error-code reference and seven recipes (toast, staggered list,
  number counter, HP bar with a lagging trail, out-of-step loops, speeding up a loop, layered animations).
- `llms.txt` and `Documentation~/AGENTS.md` for AI coding agents.
- MIT licence.

## AI disclosure

Code and documentation were written with AI assistance (Anthropic's Claude) under the author's direction, and the
author reviewed them. The package contains no art files and no generative-AI images, icons, fonts or audio. (Source:
`Documentation~/ai-disclosure.md`.)

## Links

- Source and issues: https://github.com/brunocpf/glint
- Documentation: https://github.com/brunocpf/glint/tree/main/Packages/dev.bruno-fernandes.glint/Documentation~
- Install from git: `https://github.com/brunocpf/glint.git?path=/Packages/dev.bruno-fernandes.glint`

## Price

Free. MIT licence on GitHub. (Open question from the plan: the Asset Store needs Unity's written agreement to list
under OSS terms; otherwise the store copy ships under the Standard EULA and the listing points to the MIT source.)

## Publisher

BF Software Ltda

## Keywords

ui toolkit, uitk, tween, tweening, animation, motion, keyframes, easing, cubic-bezier, css, transitions, ui animation

## Release notes (version field)

1.0.0, first release. Tweens, CSS-style keyframes with cubic-bezier and steps() easing, fill modes, negative delays,
transitions, sequences and stagger for UI Toolkit, on a steppable clock with groups, pause, time scale, scrubbing and
reduced motion. Allocation-free while running; works with Domain Reload disabled. Includes the Gallery sample,
offline docs, recipes and an agent guide. Requires Unity 6.7 or newer.

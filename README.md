![Glint Motion: free, deterministic motion for UI Toolkit](docs/media/banner.png)

# Glint Motion

Free, open-source animation for Unity UI Toolkit: tweens, CSS-style keyframes, transitions, staggers and sequences,
all in C# and all running on a clock you can pause, slow down, scrub or step by hand.

![An HP bar taking damage, counters counting up, a toast appearing and a menu revealing row by row](docs/media/overview.gif)

```csharp
using BrunoCPF.Glint;

panel.FadeIn();   // one line, no setup

await card.Animate(0.32f)
    .Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f))
    .Opacity(0f, 1f)
    .TranslateY(16f, 0f);
```

## Why use it

- **Works like CSS.** Keyframes, `cubic-bezier` and `steps()` easing, fill modes, negative delays and layered
  animations follow the CSS rules, so what you know from the web carries over.
- **Testable.** Swap in a manual clock and step it exactly, so UI tests and captures give the same frames every time.
- **Made for games.** Pause or slow one group of motions, such as `"battle"`, while menus keep moving. Runs on
  unscaled time by default.
- **Light.** Running motion allocates nothing per frame, and the only dependency is Unity's built-in UI Toolkit module.
- **Respects players.** One switch turns on reduced motion.
- **Works in the Editor too.** Editor windows and inspectors animate without entering Play mode.

## Install

In Unity, open **Window > Package Manager**, choose **+ > Install package from git URL** and paste:

```
https://github.com/brunocpf/glint.git?path=/Packages/dev.bruno-fernandes.glint#v1.0.0
```

Requires Unity 6000.7 (6.7) or newer. It also compiles on Unity 7.

To see everything running, import the **Gallery** sample from the package's **Samples** tab.

## Examples

| | |
| --- | --- |
| ![An HP bar with a delayed damage trail](docs/media/hp-bar-trail.gif)<br>[HP bar with a lagging trail](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/hp-bar-trail.md) | ![A menu revealed row by row](docs/media/staggered-list.gif)<br>[Staggered list](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/staggered-list.md) |
| ![Two counters counting up](docs/media/number-counter.gif)<br>[Number counter](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/number-counter.md) | ![A toast sliding in and fading out](docs/media/toast.gif)<br>[Toast](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/toast.md) |

Keyframes and a stagger, for a list that pops in:

```csharp
static readonly Keyframes Pop = new Keyframes()
    .At(0.0f, f => f.Scale(0.8f).Opacity(0f))
    .At(0.6f, f => f.Scale(1.06f), Ease.Out)
    .At(1.0f, f => f.Scale(1f).Opacity(1f));

list.Children().Stagger(0.04f, (el, i) => el.Play(Pop, 0.3f, fill: Fill.Both));
```

A transition that picks up from wherever the value is now, for an HP bar that can be hit mid-animation:

```csharp
var hp = new Transition(0.25f, Ease.InOut, v => fill.style.width = Length.Percent(v), 100f);
hp.Set(42f);
```

Pausing part of the game's UI:

```csharp
var battle = GlintMotion.Clock.Group("battle");
enemy.Animate(0.4f).In(battle).Scale(1f, 1.1f);
battle.Paused = true;
```

Stepping motion exactly in a test:

```csharp
var clock = GlintClock.Manual();
root.SetGlintClock(clock);
panel.FadeIn();
clock.Advance(0.25f);
```

## Documentation

- [Guide](Packages/dev.bruno-fernandes.glint/Documentation~/index.md)
- [Recipes](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/README.md)
- [Error codes](Packages/dev.bruno-fernandes.glint/Documentation~/errors.md)
- [Changelog](Packages/dev.bruno-fernandes.glint/CHANGELOG.md)
- For AI coding agents: [llms.txt](Packages/dev.bruno-fernandes.glint/llms.txt) and the
  [agent guide](Packages/dev.bruno-fernandes.glint/Documentation~/AGENTS.md)

## Glint FX

Glint Motion is the free core of **Glint FX**, a paid package that adds filters, text effects, shapes, shadows,
particles and more. It's coming to the Unity Asset Store. Glint Motion works on its own and stays MIT-licensed.

## Contributing

Found a bug or missing something? [Open an issue](https://github.com/brunocpf/glint/issues). Before sending a pull
request, read [AGENTS.md](AGENTS.md) for the project's rules and checks.

- `Packages/dev.bruno-fernandes.glint/`: the package.
- `Packages/manifest.json`, `Assets/`, `ProjectSettings/`: the Unity 6.7 project used to develop and test it.
- `tooling/dotnet/`, `tools/`: checks that run without Unity.

## License

[MIT](LICENSE). Code and documentation were written with AI assistance; see the
[disclosure](Packages/dev.bruno-fernandes.glint/Documentation~/ai-disclosure.md).

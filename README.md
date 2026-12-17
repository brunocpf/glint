# Glint Motion

Deterministic motion for Unity UI Toolkit: a steppable clock, tweens, CSS-style keyframes with `cubic-bezier`
easing and fill modes, transitions, sequences and reduced motion. MIT-licensed. The free core of **Glint FX**.

> Status: pre-release scaffold. Not ready for use.

![The Gallery sample: a card slides up, a badge pops, a list staggers in, and the HP bar takes two hits and heals](docs/media/gallery.gif)

| | |
| --- | --- |
| ![HP bar with a delayed damage trail](docs/media/hp-bar-trail.gif)<br>[HP bar trail](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/hp-bar-trail.md) | ![A menu list revealed row by row](docs/media/staggered-list.gif)<br>[Staggered list](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/staggered-list.md) |
| ![A score counting up](docs/media/number-counter.gif)<br>[Number counter](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/number-counter.md) | ![A toast sliding in and out](docs/media/toast.gif)<br>[Toast](Packages/dev.bruno-fernandes.glint/Documentation~/recipes/toast.md) |

Every frame is rendered by the package on a manual clock, stepped 1/60 s at a time (`tools/readme_gifs.sh`).

## Install (once released)
Package Manager › Add package from git URL:

```
https://github.com/brunocpf/glint.git?path=/Packages/dev.bruno-fernandes.glint
```

## Repository layout
- `Packages/dev.bruno-fernandes.glint/`: the package.
- `Packages/manifest.json`, `Assets/`, `ProjectSettings/`: the Unity 6.7 project used to develop and test it.
- `tooling/dotnet/`, `tools/`: checks that run without Unity.

See [AGENTS.md](AGENTS.md) for contribution rules.

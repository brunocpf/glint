# Changelog

All notable changes to this package are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the package uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- 0.1.0 motion core (milestone M1):
  - `GlintClock`: deterministic, steppable clock; `Glint.Clock` stepped from the player loop with unscaled time
    in Play mode and players; `GlintClock.Manual()`; `Step`, `Advance`, `Settle`, `Describe`; named groups with
    `Paused` and `TimeScale`; `ReducedMotion`; global shader time `_GlintTime`; per-tree clocks via
    `SetGlintClock`.
  - `element.Animate(seconds)` fluent tweens over opacity, translate, scale, rotate and custom values; `FadeIn`,
    `FadeOut`; CSS fill modes, delay, loops, direction; awaitable `MotionHandle` with `Cancel` and `Complete`;
    automatic per-channel overwrite of older motions on the same element.
  - `Keyframes` with per-channel tracks, per-segment easing, CSS missing-end semantics, iterations and
    direction; `Keyframes.Pulse`.
  - `Easing` with `CubicBezier`, CSS `steps()` and a CSS timing-function parser; named `Ease` set.
  - `Transition`, `Sequence`, `Stagger`, `Glint.Tween`, `Glint.Wait`.
  - Coded errors (GL01xx), documentation, agent guide and four recipes.
  - Running motion allocates nothing per step (pooled per clock).
  - Element motions and keyframes write their first frame at creation (re-written after each chained option),
    so a motion started after the clock's step in a frame never flashes the element's un-animated style.
- Package scaffold: assemblies, documentation stubs and checks.

### Notes on the planned API

- `Translate` takes `Vector2` values (`Translate(from, to)` / `Translate(to)`); per-axis `TranslateX/Y` take floats.
- `Loop(count)` counts total plays; `Loop()` (count -1) is infinite.
- The alternate direction is `Alternate()` (CSS naming); `Direction(PlaybackDirection)` covers all four CSS values.
- Keyframes play through `element.Play(...)` / `keyframes.Play(element, ...)` with optional arguments rather than a
  builder; the keyframe callback receives a `KeyframeBuilder` (avoids clashing with `UnityEngine.Keyframe`).
- Elements not yet in a panel are animated directly; there is no deferral (GL0102 is reserved).

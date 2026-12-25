# Changelog

All notable changes to this package are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the package uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Fixed

- A delayed motion could show its last value for one frame when its delay ended, before starting from the first, if
  frame times added up to just short of the delay (common at 50 or 100 fps and with uneven frames).

## [1.0.0] - 2026-12-18

First release. Deterministic, code-first motion for UI Toolkit with CSS semantics. Requires Unity 6000.7 or newer
(also compiles on Unity 7); depends only on the built-in UI Toolkit module.

### Added

- Clocks: the shared `GlintMotion.Clock`, stepped with unscaled time from the player loop in Play mode and players
  and from the editor update in Edit mode (each step clamped to `MaxAutoStep`); `GlintClock.Manual()` with `Step`,
  `Advance` and `Settle` for tests and captures; per-tree clocks (`SetGlintClock`); clock-wide `Paused` and
  `TimeScale`; named groups (`Group(name)`) with their own `Paused`, `TimeScale` and time; scrubbing with
  `GlintGroup.Seek`, `Advance` and `Rebuild` (backward seeks), and `Sequence.In(group)`; `ReducedMotion`; the global
  shader time `_GlintTime`; `Describe()` for plain-text debugging.
- Tweens: `element.Animate(seconds)`, a fluent builder over opacity, translate, scale, rotate and custom values;
  `FadeIn` and `FadeOut`; CSS fill modes, delays (a negative delay starts partway, as CSS `animation-delay`), loops
  and directions; awaitable `MotionHandle` with `Cancel`, `Complete` and `TimeScale` (change a running motion's speed
  without restarting it); `StopAnimations` and `IsAnimating` across every clock and group.
- `Keyframes`: CSS `@keyframes` in C#, with per-channel tracks, per-segment easing, CSS missing-end semantics,
  iterations and direction; `element.Play(keyframes, ...)`; `Keyframes.Pulse`. Several animations on one element
  layer like a CSS `animation` list.
- Easing: `CubicBezier`, CSS `steps()` with all four jump positions, a CSS timing-function parser
  (`Easing.Parse`) and the named `Ease` set.
- `Transition` (retargets from the current value, like a CSS transition), `Sequence`, `Stagger`,
  `GlintMotion.Tween` and `GlintMotion.Wait`.
- CSS behaviour: element motions write their first frame when created, so nothing flashes; with `Fill.None` an
  element returns to its underlying inline or USS value; motions on an element that leaves its panel are cancelled
  and their awaiters resume; translate and scale axes end independently; percentage translates resolve against the
  element's size.
- Running motion allocates nothing per frame. Works with Domain Reload disabled (Enter Play Mode Options).
- Coded errors (GL01xx), documentation, an agent guide (`Documentation~/AGENTS.md`, `llms.txt`) and seven recipes.
- Gallery sample: one UXML/USS screen showing `FadeIn`, `Animate`, `Keyframes`, `Stagger`, `Sequence` and
  `Transition`, with no art files.

### Notes

- A public channel-extension API, so other packages can add animatable channels, is planned. Until then Glint FX
  uses the internal motion API through `InternalsVisibleTo` (it is the same publisher's assembly).

# Changelog

All notable changes to this package are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the package uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- Clock-wide `GlintClock.Paused` and `GlintClock.TimeScale` (error GL0152): pause or slow everything on a clock,
  `Time` and `_GlintTime` included.
- Scrubbing: `GlintGroup.Time`, `Seek(time)` (forward plays the gap in frames, even while paused; backward replays
  through `GlintGroup.Rebuild`, else GL0162) and `Advance(seconds)` for frame stepping.
- `Sequence.In(group)` puts a sequence and every motion it starts in a group, so the group pauses, scales and seeks
  the whole sequence (GL0163 once it has started).
- Negative delays, as CSS `animation-delay`: `Play(..., delay: -0.5f)` and `MotionBuilder.Delay(-0.5f)` start the
  motion that many seconds in with no wait, on the right iteration and direction, so loops can start out of step.
- `MotionHandle.TimeScale` (and `MotionBuilder.TimeScale(rate)`): a motion's playback rate, changed at any time
  without restarting it or losing its place (GL0152 when negative or not finite).
- Recipes: out-of-step loops, speeding up a loop, layered animations.

### Changed

- Several animations on one element now layer like a CSS `animation` list. On a shared channel the motion that
  started writing last shows, and a keyframes animation (or a tween) below it keeps running and shows again, in the
  same frame, when the upper one ends with `Fill.None` or is cancelled. Before, any newer motion took the channel
  for good and cancelled an older motion left with none; that still happens to older tweens, to an older run of the
  same `Keyframes`, and below a motion that ends with a forwards fill. `Describe()` marks covered motions.
- GL0105 no longer applies to negative delays (only NaN or infinite ones).

### Fixed

- A motion with `Fill.None` (CSS `animation-fill-mode: none`) no longer wipes inline opacity, translate, scale or
  rotate that the element's code or UXML set before it started: at its end the element returns to that underlying
  value, as in CSS, or to its USS when there was none. A motion that replaces another returns to the value from before
  both, and a forwards fill's end value is not taken as underlying (`FadeIn` after `FadeOut` still ends on USS).

### Planned

- A public channel-extension API, so other packages can add animatable channels that join overwrite, fill,
  `StopAnimations`, `IsAnimating` and first-frame writes. Additive, so deferred past 0.1.0. Until then Glint FX
  uses the internal motion API through `InternalsVisibleTo` (it is the same publisher's assembly).

## [0.1.0] - unreleased

### Added

- Motion core (milestone M1):
  - `GlintClock`: deterministic, steppable clock; `GlintMotion.Clock` stepped with unscaled time from the player
    loop in Play mode and players and from the editor update in Edit mode, each step clamped to `MaxAutoStep`
    (0.1 s); `GlintClock.Manual()`; `Step`, `Advance`, `Settle`, `Describe`; named groups with
    `Paused` and `TimeScale`; `ReducedMotion`; global shader time `_GlintTime` (wrapped every
    `ShaderTimePeriod`, one hour); per-tree clocks via `SetGlintClock`.
  - Element lifetime follows CSS: motions on an element that leaves its panel are cancelled on every clock and
    their awaiters resume. The shared clock's motions are cancelled when Play mode starts and ends.
  - `element.Animate(seconds)` fluent tweens over opacity, translate, scale, rotate and custom values; `FadeIn`,
    `FadeOut`; CSS fill modes, delay, loops, direction; awaitable `MotionHandle` with `Cancel` and `Complete`;
    automatic per-channel overwrite of older motions on the same element.
  - `Keyframes` with per-channel tracks, per-segment easing, CSS missing-end semantics, iterations and
    direction; `Keyframes.Pulse`.
  - `Easing` with `CubicBezier`, CSS `steps()` and a CSS timing-function parser; named `Ease` set.
  - `Transition`, `Sequence`, `Stagger`, `GlintMotion.Tween`, `GlintMotion.Wait`.
  - Coded errors (GL01xx), documentation, agent guide and four recipes.
  - Running motion allocates nothing per step (pooled per clock).
  - Element motions and keyframes write their first frame at creation (re-written after each chained option),
    so a motion started after the clock's step in a frame never flashes the element's un-animated style.
    Cancelling one before its first step restores the inline style it replaced.
  - `StopAnimations` and `IsAnimating` cover every clock and group that ran a motion on the element.
  - Translate and scale axes end independently: a motion ending on one axis keeps the other axis of a newer
    motion. Percentage translates are read in pixels of the element's size.
- Gallery sample: one UXML/USS screen and a MonoBehaviour showing `FadeIn`, `Animate`, `Keyframes`, `Stagger`,
  `Sequence` and `Transition`, with no art files.
- Package scaffold: assemblies, documentation, checks. Requires Unity 6000.7 or newer; depends only on the built-in
  UI Toolkit module.

### Notes on the planned API

- The static entry class is `GlintMotion` (`GlintMotion.Clock`, `GlintMotion.Tween`, `GlintMotion.Infinite`). A
  class named `Glint` beside the `BrunoCPF.Glint` namespace could not be reached as `Glint.Clock` from other
  `BrunoCPF.*` namespaces.
- `Translate` takes `Vector2` values (`Translate(from, to)` / `Translate(to)`); per-axis `TranslateX/Y` take floats.
- `Loop(count)` counts total plays; `Loop()` (count -1) is infinite.
- The alternate direction is `Alternate()` (CSS naming); `Direction(PlaybackDirection)` covers all four CSS values.
- Keyframes play through `element.Play(...)` / `keyframes.Play(element, ...)` with optional arguments rather than a
  builder; the keyframe callback receives a `KeyframeBuilder` (avoids clashing with `UnityEngine.Keyframe`).
- Elements not yet in a panel are animated directly; there is no deferral (GL0102 is reserved). Once in a panel,
  leaving it cancels their motions.

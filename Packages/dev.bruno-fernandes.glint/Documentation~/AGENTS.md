# Glint Motion: guide for coding agents

Read this before writing code that uses `dev.bruno-fernandes.glint`. One namespace: `using BrunoCPF.Glint;`.

## Rules

- Drive all UI motion from a Glint clock; never read `Time.deltaTime` in UI code.
- In tests and captures use `GlintClock.Manual()`, `root.SetGlintClock(clock)` and `clock.Advance(seconds)`
  or `clock.Settle()`. The shared clock also steps in Edit mode (editor windows animate), clamped to `MaxAutoStep`.
- The static entry class is `GlintMotion` (`GlintMotion.Clock`, `GlintMotion.Tween`), not `Glint`.
- Motions on an element that leaves its panel are cancelled (CSS semantics); awaiters resume. Restart motion after
  re-adding a moved element.
- Configure a `MotionBuilder` in the statement that creates it; it starts on the next step (GL0103 otherwise).
- Default `Fill.None` returns to the underlying value at the end (inline style set before the motion, else USS). Use `Fill.Forwards` to keep an end state (exits).
- Respect reduced motion: movement defaults to `Reduced.Instant`; use `Reduced.Keep` only where the design keeps it.
- Debug with `clock.Describe()` (plain text, one active motion per line) and `handle.ToString()`.
- Errors carry codes `GL01xx`; see [errors.md](errors.md).

## API

| Type | Members |
| --- | --- |
| `GlintExtensions` (on `VisualElement`) | `Animate(seconds)`, `FadeIn(seconds = 0.2)`, `FadeOut(seconds = 0.2)`, `Play(keyframes, duration, delay, fill, iterations, direction, ease, reduced, group)`, `StopAnimations(complete)`, `IsAnimating()`, `SetGlintClock(clock)`, `GetGlintClock()`; on `IEnumerable<VisualElement>`: `Stagger(interval, (el, i) => handle)` |
| `MotionBuilder` (struct) | channels `Opacity`, `TranslateX`, `TranslateY`, `Translate(Vector2, Vector2)`, `Scale`, `ScaleX`, `ScaleY`, `Rotate` (each also to-only), `Custom(from, to, apply)`; options `Ease`, `Duration`, `Delay` (negative starts partway), `Loop(count = -1)`, `Alternate`, `Direction`, `Fill`, `Reduced`, `TimeScale(rate)`, `In(group)`, `OnComplete`; `Handle`, `IsActive`, `Cancel`, `Complete`, `GetAwaiter`; converts to `MotionHandle` |
| `MotionHandle` (struct) | `IsActive`, `TimeScale` (playback rate; keeps its place), `Cancel()`, `Complete()`, `GetAwaiter()`, `None`, `ToString()` |
| `GlintMotion` (static) | `Clock`, `AutoStep`, `Tween(from, to, seconds, apply)`, `Wait(seconds)`, `Sequence()`, `DefaultDuration`, `Infinite` |
| `GlintClock` | `Manual()`, `Time`, `Paused`, `TimeScale`, `ReducedMotion`, `SetsShaderTime`, `MaxAutoStep`, `DefaultMaxAutoStep`, `ShaderTimePeriod`, `ActiveCount`, `Group(name)`, `Step(delta)`, `Advance(seconds, frame = 1/60)`, `Settle(maxSeconds = 10, frame)`, `Tween`, `Wait`, `Sequence`, `CancelAll`, `Reset`, `Describe()`, `ShaderTimeProperty` (`_GlintTime`) |
| `GlintGroup` | `Name`, `Clock`, `Paused`, `TimeScale`, `Time`, `Seek(time, frame = 1/60)`, `Advance(seconds, frame)`, `Rebuild` (replays for backward seeks), `ActiveCount`, `CancelAll()` |
| `Keyframes` | `At(offset, f => f.Opacity(..).Scale(..), ease?)`, `Play(element, ...)`, `Apply(element, progress, ease?)`, static `Pulse(time, period, ease)` |
| `KeyframeBuilder` (struct) | `Opacity`, `TranslateX`, `TranslateY`, `Translate`, `Scale`, `ScaleX`, `ScaleY`, `Rotate` |
| `Transition` | `new Transition(seconds, ease, apply, initial = 0)`, `Set(target, animate = true)`, `Jump(value)`, `Value`, `Target`, `IsRunning`, `Duration`, `Delay`, `Ease`, `Reduced`, `Clock`, `Group` |
| `Sequence` | `Then(handle | seconds | Action | Func<MotionHandle>)`, `With(handle | Action | Func<MotionHandle>)`, `In(group)`, `OnComplete`, `Cancel`, `Complete`, `IsActive`, `Handle`, `GetAwaiter`; converts to `MotionHandle` |
| `Easing` (struct) | `Evaluate(t)`, `Parse(css)`, `TryParse`, `Custom(func, name)`, `Linear`, `IsLinear`; implicit from `CubicBezier` and `Steps` |
| `CubicBezier` (struct) | `new(x1, y1, x2, y2)`, `Css(...)`, `Linear`, `Ease`, `EaseIn`, `EaseOut`, `EaseInOut`, `Evaluate(t)` |
| `Steps` (struct), `StepPosition` | `new Steps(count, position = JumpEnd)`, `Evaluate(t)`; `JumpStart`, `JumpEnd`, `JumpNone`, `JumpBoth`, `Start`, `End` |
| `Ease` (static) | `Linear`, `Css`, `Out`, `In`, `InOut`, `In/Out/InOut` + `Sine`, `Quad`, `Cubic`, `Quart`, `Quint`, `Expo`, `Circ`, `Back`; `OutBounce`, `InBounce`, `OutElastic`; `Steps(n, position)` |
| Enums | `Fill { None, Forwards, Backwards, Both }`, `Reduced { Instant, Keep }`, `PlaybackDirection { Normal, Reverse, Alternate, AlternateReverse }` |

## Timing rules

A motion created between steps joins the next step with its whole delta; one created during a step joins the
step after. Element motions write their first frame at creation (not when delayed without backwards fill), so
there is no one-frame flash. Awaiters and `OnComplete` run on the finishing step. Delays are kept under reduced motion.
A negative delay starts the motion that many seconds in (CSS `animation-delay`); use it for out-of-phase loops
instead of driving `Keyframes.Apply` from a custom tween. Several motions on one element layer per channel: the one
that started writing last shows, the one below shows again when it ends; a new tween replaces older tweens, the same
`Keyframes` replayed restarts, and a forwards fill keeps covering (lower layers lose the channel). Don't split
animations across wrapper elements to stop them fighting.

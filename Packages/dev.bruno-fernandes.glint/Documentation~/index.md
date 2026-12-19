# Glint Motion documentation

Deterministic motion for UI Toolkit. Everything lives in `using BrunoCPF.Glint;`.

## 1. Getting started

```csharp
using BrunoCPF.Glint;

panel.FadeIn();   // 0.2 s, Ease.Out, from 0 to 1, on the shared clock
panel.FadeOut();  // 0.2 s, Ease.Out, from the current opacity to 0, and stays at 0
```

No setup: in Play mode and in players, `GlintMotion.Clock` is stepped once a frame from the player loop with
unscaled time, just before UI Toolkit repaints its panels, so motion started in `Update`, `LateUpdate` or a UI
event shows in the same frame. In Edit mode it is stepped from `EditorApplication.update`, so editor windows and
inspectors animate too. Each automatic step is clamped to `GlintMotion.Clock.MaxAutoStep` (0.1 s by default), so
motion resumes smoothly after a hitch, a breakpoint or an unfocused editor instead of jumping ahead.

> The static entry class is `GlintMotion` (not `Glint`), so `GlintMotion.Clock` resolves the same way from any
> namespace, including other `BrunoCPF.*` namespaces where `Glint` would name the namespace.

## 2. Tweens and the fluent API

`element.Animate(seconds)` returns a `MotionBuilder`. Chain channels and options in the same statement; the
motion starts on its clock's next step without a terminal call.

```csharp
await card.Animate(0.32f)
    .Ease(CubicBezier.Css(0.2f, 0.8f, 0.2f, 1f))
    .Opacity(0f, 1f)
    .TranslateY(16f, 0f)
    .Delay(0.05f);
```

| Channels (style written inline) | Options |
| --- | --- |
| `Opacity`, `TranslateX`, `TranslateY`, `Translate(Vector2, Vector2)`, `Scale`, `ScaleX`, `ScaleY`, `Rotate` (degrees) | `Ease`, `Duration`, `Delay` (negative starts partway), `Loop(count = infinite)`, `Alternate`, `Direction`, `Fill`, `Reduced`, `TimeScale`, `In(group)`, `OnComplete` |
| Each also has a to-only form, `Opacity(1f)`, that starts from the current value | `Custom(from, to, v => ...)` animates anything |

Values follow CSS: `from`/`to` are written as inline style each step. With the default `Fill.None` the element
returns to its underlying value at the end: the inline value its code or UXML set before the motion started, or its
USS when there was none. Values Glint wrote (a running or cancelled motion's frame, a forwards fill) don't count as
underlying, so a motion that replaces another still returns to the value from before both. Use `Fill.Forwards` for
exits (`FadeOut` does).
When a tween starts on an element, older tweens on the same element lose the channels it drives (a motion
left with none is cancelled), so `FadeIn` during a `FadeOut` just takes over, as a new CSS transition replaces the
running one. Keyframes animations underneath are layered instead; see
[Several animations on one element](#several-animations-on-one-element).

Value tweens need no element:

```csharp
GlintMotion.Tween(0f, 100f, 0.5f, v => bar.style.width = Length.Percent(v)).Ease(Ease.InOut);
```

Every motion gives a `MotionHandle` (builders convert implicitly): `IsActive`, `Cancel()` (stop where it is),
`Complete()` (jump to the end, apply fill, run `OnComplete`), `TimeScale` (playback rate, see
[Playback control](#playback-control)), and `await`. A motion cancelled before its first step
puts back the inline style its first-frame write replaced. `card.StopAnimations(complete: true)` stops every
motion on an element, on every clock and group, and `card.IsAnimating()` checks them all.

Translate channels animate in pixels. A percentage translate already on the element (inline or from USS) is read
as pixels of the element's own size, as CSS resolves it; before the element's first layout it counts as zero.
Translate X/Y and scale X/Y share one style property each: when a motion on one axis ends while another motion
still drives the other axis, the ended axis goes to its neutral value (0 or 1) and the property is cleared once no
motion drives either axis.

## 3. Keyframes, easing and fill modes

```csharp
static readonly Keyframes Pop = new Keyframes()
    .At(0.0f, f => f.Scale(0.8f).Opacity(0f))
    .At(0.6f, f => f.Scale(1.06f), Ease.Out)   // shapes 0.6 -> next key for the channels set here
    .At(1.0f, f => f.Scale(1f).Opacity(1f));

badge.Play(Pop, 0.4f, fill: Fill.Both);
badge.Play(Pop, 0.4f, delay: 0.1f, iterations: GlintMotion.Infinite, direction: PlaybackDirection.Alternate);
```

Keyframes work like CSS `@keyframes`: each channel is its own track, a track missing its 0 or 1 key uses the
element's value when the animation starts, and the easing given to `At` applies from that key to the channel's
next key. Segments without one use the `ease` argument of `Play` (CSS `ease` by default).

Easing is one type, `Easing`, accepted everywhere:

- `CubicBezier.Css(x1, y1, x2, y2)` and the CSS presets `CubicBezier.Linear/Ease/EaseIn/EaseOut/EaseInOut`.
- `new Steps(4, StepPosition.JumpEnd)` or `Ease.Steps(4)`: CSS `steps()` with all four jump positions.
- `Ease.Out`, `Ease.In`, `Ease.InOut` (Glint's UI defaults), the Sine/Quad/Cubic/Quart/Quint/Expo/Circ/Back
  families, `Ease.OutBounce`, `Ease.OutElastic`, and `Easing.Custom(t => ...)`.
- `Easing.Parse("cubic-bezier(.2,.8,.2,1)")`, `"ease-in-out"`, `"steps(4, jump-end)"`, `"linear"`.

Fill modes are CSS `animation-fill-mode`: `None` (back to the underlying inline or USS value at the end), `Forwards` (keep the last frame),
`Backwards` (show the first frame during the delay), `Both`.

`Keyframes.Pulse(clock.Time, period, ease)` gives a 0 → 1 → 0 loop value for glows and breathing effects.

### Playback control

**Start partway: negative delay.** As with CSS `animation-delay`, a negative delay starts the animation that many
seconds in, with no wait, on the right iteration and direction. Use it to start a row of identical loops at
different phases so they don't pulse in step:

```csharp
for (int i = 0; i < stars.Count; i++)
    stars[i].Play(Twinkle, 3.4f, delay: -i * 0.7f, iterations: GlintMotion.Infinite, direction: PlaybackDirection.Alternate);

card.Animate(1f).TranslateX(0f, 100f).Delay(-0.4f);   // tweens too: the first frame is 40% in
```

A delay past the end finishes the motion on its first step (with its fill applied). `Stagger` adds its offsets to a
negative delay like any other.

**Change speed without restarting: `TimeScale`.** A handle's `TimeScale` is its playback rate (the Web Animations
`playbackRate`): 2 is twice as fast, 0 holds it. Changing it keeps the motion's place, where changing a CSS
animation's duration would restart it. It multiplies the group's and the clock's `TimeScale`.

```csharp
MotionHandle chevrons = wing.Play(Chase, 1f, iterations: GlintMotion.Infinite);
void OnHover(bool on) => chevrons.TimeScale = on ? 2.5f : 1f;   // speeds up from where it is
```

`.TimeScale(rate)` on the builder sets it at creation. A sequence or `Stagger` handle ignores it (it follows its
children); put those in a `GlintGroup` and scale the group.

### Several animations on one element

Motions on one element run together like a CSS `animation: a 1s, b 2s` list. Each channel (opacity, translate X
and Y, scale X and Y, rotate) goes to the motion that started writing it last, while the others keep running
underneath:

- A channel only one motion drives is never touched by the others, so a scale pop and an opacity blink compose.
- On a shared channel the newer motion shows. When it ends with `Fill.None`, or is cancelled, the one below shows
  again in the same frame, at its own place: a pop played over a looping breathe hands opacity back to the loop.
- A forwards fill keeps showing over the motions below it, as in CSS: they lose that channel for good, and one left
  with no channel is cancelled (a `FadeOut` on a blinking icon stays hidden and stops the blink).
- Playing the same `Keyframes` again on the element restarts it instead of stacking a second copy, and a new tween
  replaces older tweens (see section 2). A tween over a keyframes loop covers it only while it runs.
- A motion waiting out a positive delay with no backwards fill doesn't cover anything until it starts.

```csharp
hot.Play(FadeIn, 0.7f, delay: 3.9f, fill: Fill.Both);                          // fade in ...
hot.Play(Breathe, 2.6f, delay: 4.6f, iterations: GlintMotion.Infinite,       // ... then breathe, on the same opacity
    direction: PlaybackDirection.Alternate);

core.Play(Pop, 0.3f, delay: 4.95f, fill: Fill.Backwards);                      // pop (scale and opacity) ...
core.Play(Blink, 0.9f, delay: 5.2f, iterations: GlintMotion.Infinite);         // ... then blink over its opacity
```

`clock.Describe()` marks a motion that a newer one covers with `covered`. Layers are per clock: two motions on one
element on different clocks still write over each other.

## 4. Transitions, sequences and stagger

A `Transition` retargets from wherever the value is now:

```csharp
var hp = new Transition(0.25f, Ease.InOut, v => fill.style.width = Length.Percent(v));
hp.Set(42f);       // animates; calling Set again mid-way continues from the current value
hp.Jump(100f);     // no animation
```

A `Sequence` runs stages one after another. Motions passed in are held until their stage starts:

```csharp
GlintMotion.Sequence()
    .Then(title.FadeIn())
    .With(subtitle.Animate(0.3f).TranslateX(-24f, 0f))
    .Then(0.1f)                                   // pause
    .Then(() => buttons.Play(Pop, 0.3f));         // started when reached
```

`Stagger` delays each element's motion by `index * interval` and returns a handle for the whole set:

```csharp
list.Children().Stagger(0.04f, (el, i) => el.Play(Pop, 0.3f, fill: Fill.Both));
```

Use `Fill.Backwards` or `Fill.Both` in staggers so waiting items show their first frame.

## 5. Clocks and groups

```csharp
var battle = GlintMotion.Clock.Group("battle");
enemy.Animate(0.4f).In(battle).Scale(1f, 1.1f);
battle.Paused = true;            // freezes battle motion only; battle.TimeScale = 0.5f slows it

GlintMotion.Clock.Paused = true;   // freezes everything on the clock (Time and _GlintTime too); resumes where it was
GlintMotion.Clock.TimeScale = 0.5f; // slow motion for the whole clock; combines with group scales

var clock = GlintClock.Manual(); // never steps by itself
root.SetGlintClock(clock);       // motions on root and its descendants use it
clock.Advance(0.25f);            // steps 1/60 s frames
clock.Settle();                  // steps until nothing is active (false if something loops forever)
Debug.Log(clock.Describe());     // plain-text list of active motions
```

### Scrubbing a timeline

A group has its own time (`group.Time`: seconds it has advanced). `Seek(time)` moves it there, even while the group
or the clock is paused: forward, its motions play the gap in 1/60 s frames, so sequence stages and callbacks run in
order; backward, it replays from 0 through `Rebuild`. Put a sequence in the group with `.In(group)` so everything it
starts belongs to it.

```csharp
var intro = GlintMotion.Clock.Group("intro");
void BuildIntro() =>
    GlintMotion.Sequence()
        .Then(title.Play(TitleIn, 0.6f, fill: Fill.Both))
        .Then(() => menu.Play(MenuIn, 0.4f, fill: Fill.Both))
        .In(intro);
BuildIntro();
intro.Rebuild = BuildIntro;   // lets Seek go backward
intro.Paused = true;
intro.Seek(slider.value);     // scrub; intro.Advance(1f / 60f) steps one frame
```

`Rebuild` must restart every motion the group had at time 0 and give each property its start value (`from` values,
`Fill.Backwards`/`Both`), because cancelled motions keep their last values. Without `Rebuild`, seeking backward throws
GL0162. Seeking moves only the group's motions, not `clock.Time`, so things that read the clock's time (shader time,
particles) don't follow a seek; they do follow `clock.Paused` and `TimeScale`.

Rules that make stepping exact:

- A motion created between steps joins the next step and receives that step's whole delta, so
  `Advance(duration)` finishes a motion of that duration.
- A motion created during a step (in a callback or continuation) joins the step after.
- Element motions (`Animate`, `FadeIn`, `Play`) write their first frame as soon as they are created and after
  every chained option, so starting one anywhere in a frame never shows the element's un-animated style. A
  delay without `Fill.Backwards`/`Both`, a sequence holding the motion, or reduced motion that will jump it
  leaves the style untouched until the motion starts.
- Awaiters and `OnComplete` run on the step that finishes the motion (or immediately on `Cancel`/`Complete`).
- `GlintMotion.Clock` also sets the global shader float `_GlintTime` every step (`SetsShaderTime`). It carries
  `Time % GlintClock.ShaderTimePeriod` (one hour), because a float loses sub-millisecond precision after a few
  hours; loops whose period divides an hour (1, 2, 3, 4, 5, 6, 10, 12, 15, 30, 60 s...) stay seamless.
- `GlintMotion.AutoStep = false` stops the player loop and the editor update from stepping the shared clock.
- `MaxAutoStep` only clamps automatic steps; `Step`, `Advance` and `Settle` always use the delta you pass.

Elements resolve their clock when a motion is created, by walking up to the nearest `SetGlintClock`. Elements
do not need to be attached to a panel: style writes work on detached elements.

### Element lifetime

Motion follows CSS: when an element leaves its panel (it, or an ancestor, is removed from the hierarchy, or its
`UIDocument` or window closes), every motion on it is cancelled, on every clock. Cancelled motions leave the
inline style as last written, skip `OnComplete` and resume their awaiters, so `await card.FadeIn()` never hangs on
a removed card. Moving an element to another parent detaches it too, so its motions stop; start them again after
adding it if you need them. Reordering children (`BringToFront`, `PlaceBehind`, `Sort`) keeps the element in its
panel and its motions running. Elements that were never in a panel are not watched until they are added to one.

## 6. Reduced motion

```csharp
GlintMotion.Clock.ReducedMotion = true;
hint.Animate(1.2f).Opacity(0.4f, 1f).Loop().Reduced(Reduced.Keep);
```

With `ReducedMotion` on, motions with `Reduced.Instant` (the default) jump to their end state once their delay
has passed; delays and `Then(seconds)` pauses keep their time so toasts still wait. `FadeIn` and `FadeOut`
default to `Reduced.Keep`, since a plain fade is usually allowed. Wire the flag to your settings or OS
preference.

## 7. Domain Reload disabled

Glint works with Enter Play Mode Options. Its static state (the shared clock, `AutoStep`, element clock
overrides) resets in `RuntimeInitializeLoadType.SubsystemRegistration`, and the player-loop driver removes any
earlier copy of itself before inserting, so it never runs twice. The shared clock's motions are cancelled when
Play mode starts and again when it ends, so motions started in Play mode never keep running in Edit mode.

## 8. Recipes and reference

- [Recipes](recipes/): toast, staggered list, number counter, HP bar with lagging trail, out-of-step loops,
  speeding up a loop, layered animations.
- Gallery sample (**Package Manager > Samples**): one screen showing `FadeIn`, `Animate`, `Keyframes`, `Stagger`,
  `Sequence` and `Transition`, with no art files.
- [Error codes](errors.md).
- [Agent guide](AGENTS.md).

AI assistance: see [ai-disclosure.md](ai-disclosure.md).

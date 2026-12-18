# Error codes

Glint errors start with a code. Exceptions are thrown at the call that caused them; `GL0199` is logged.

| Code | Thrown as | Meaning and fix |
| --- | --- | --- |
| <a id="gl0101"></a>GL0101 | `ArgumentNullException` | A motion API got a null element (or `Stagger` got null elements). |
| <a id="gl0102"></a>GL0102 | not used | Reserved. Elements that are not in a panel yet are **not** an error: motion runs and writes style on detached elements. The clock is resolved from the element's ancestors when the motion is created, so call `SetGlintClock` on the root before animating its children. |
| <a id="gl0103"></a>GL0103 | `InvalidOperationException` | A `MotionBuilder` option was set after the motion started or finished. Configure it in the statement that creates it. |
| <a id="gl0104"></a>GL0104 | `InvalidOperationException` | A style channel (`Opacity`, `Translate...`) was added to `GlintMotion.Tween`, which has no element. Use `element.Animate`, or `Custom`. |
| <a id="gl0105"></a>GL0105 | `ArgumentOutOfRangeException` | A duration, interval or period was negative, NaN or infinite, or a delay was NaN or infinite (delays may be negative; `Pulse` needs a period above zero). |
| <a id="gl0106"></a>GL0106 | `ArgumentOutOfRangeException` | `Loop(0)` or a non-positive `iterations`. Use a positive count, or `Loop()` / `GlintMotion.Infinite`. |
| <a id="gl0110"></a>GL0110 | `ArgumentOutOfRangeException` | A `cubic-bezier` X value is outside 0..1, or a value is not finite. |
| <a id="gl0111"></a>GL0111 | `ArgumentOutOfRangeException` | `steps()` count below 1, or below 2 with `jump-none`. |
| <a id="gl0112"></a>GL0112 | `FormatException` | `Easing.Parse` got text it does not support, or a number that is not finite (such as `1e999`). Supported: `linear`, `ease`, `ease-in`, `ease-out`, `ease-in-out`, `step-start`, `step-end`, `cubic-bezier()`, `steps()`. CSS `linear()` point lists are not supported. |
| <a id="gl0120"></a>GL0120 | `ArgumentOutOfRangeException` | A keyframe offset is outside 0..1. |
| <a id="gl0121"></a>GL0121 | `ArgumentNullException` | `Play` got null keyframes. |
| <a id="gl0130"></a>GL0130 | `ArgumentNullException` | A required callback (apply, frame, start, easing function) was null. |
| <a id="gl0140"></a>GL0140 | `InvalidOperationException` | A stage was added to a sequence that already finished. Start a new `GlintMotion.Sequence()`. |
| <a id="gl0150"></a>GL0150 | `ArgumentOutOfRangeException` | `Step` got a negative or non-finite delta, `Advance`/`Settle` a frame length that is not above zero, or `MaxAutoStep` a value that is not a finite number above zero. |
| <a id="gl0151"></a>GL0151 | `InvalidOperationException` | `Step` was called from inside a step (from a motion callback). Step clocks from outside callbacks. |
| <a id="gl0152"></a>GL0152 | `ArgumentOutOfRangeException` | `GlintClock.TimeScale` or `MotionHandle.TimeScale` was negative or not finite. |
| <a id="gl0160"></a>GL0160 | `ArgumentException` / `ArgumentNullException` | A group name was null or empty, or `In` got a null group. |
| <a id="gl0161"></a>GL0161 | `ArgumentOutOfRangeException` | `GlintGroup.TimeScale` was negative or not finite. |
| <a id="gl0162"></a>GL0162 | `InvalidOperationException` | `GlintGroup.Seek` went backward on a group without `Rebuild`. Set `Rebuild` to replay the group from 0, or seek forward only. |
| <a id="gl0163"></a>GL0163 | `InvalidOperationException` | `Sequence.In` was called after the sequence started (it starts on the clock's next step). |
| <a id="gl0170"></a>GL0170 | logged with `Debug.LogWarning` | The player loop has no `UIElementsRepaintPanels` system (a custom player loop, or a Unity version that renamed it), so the shared clock steps at the end of `Update` instead. Motion started in `LateUpdate` then shows a frame later. |
| <a id="gl0199"></a>GL0199 | logged with `Debug.LogError` | A callback you passed (apply, `OnComplete`, a sequence step, an await continuation) threw. The exception text follows the code; the clock keeps running, and a motion whose apply threw is cancelled. |

# Speeding up a loop without a jump

Changing a CSS animation's duration restarts it, so a loop that should run faster on hover or while a button is
held jumps. A Glint handle's `TimeScale` is a playback rate: change it any time and the loop carries on from where it
is.

```csharp
using BrunoCPF.Glint;
using UnityEngine.UIElements;

public sealed class ChargeButton
{
    static readonly Keyframes Chase = new Keyframes()
        .At(0f, f => f.Opacity(0.22f))
        .At(0.3f, f => f.Opacity(1f))
        .At(0.6f, f => f.Opacity(1f))
        .At(1f, f => f.Opacity(0.22f));

    readonly MotionHandle _chevrons;

    public ChargeButton(VisualElement chevrons)
    {
        _chevrons = chevrons.Play(Chase, 1.2f, iterations: GlintMotion.Infinite);
        chevrons.RegisterCallback<PointerEnterEvent>(_ => _chevrons.TimeScale = 2f);
        chevrons.RegisterCallback<PointerLeaveEvent>(_ => _chevrons.TimeScale = 1f);
    }

    public void SetCharging(bool on) => _chevrons.TimeScale = on ? 4f : 1f;
}
```

`TimeScale = 0` holds the loop where it is. To ease the rate itself, tween it:
`GlintMotion.Tween(1f, 4f, 0.3f, r => handle.TimeScale = r)`. The rate multiplies the group's and the clock's
`TimeScale`, so pausing or slowing a whole screen still works.

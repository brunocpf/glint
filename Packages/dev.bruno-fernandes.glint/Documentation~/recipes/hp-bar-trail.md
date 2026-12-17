# HP bar with a lagging trail

The fill snaps quickly to the new value; a pale trail behind it waits, then drains slowly, showing how much
was lost.

```csharp
using BrunoCPF.Glint;
using UnityEngine.UIElements;

public sealed class HpBar
{
    readonly Transition _fill;
    readonly Transition _trail;

    public HpBar(VisualElement fill, VisualElement trail, float percent = 100f)
    {
        _fill = new Transition(0.15f, Ease.Out, v => fill.style.width = Length.Percent(v), percent);
        _trail = new Transition(0.5f, Ease.InOut, v => trail.style.width = Length.Percent(v), percent)
        {
            Delay = 0.35f,
        };
        _fill.Jump(percent);
        _trail.Jump(percent);
    }

    public void Set(float percent)
    {
        _fill.Set(percent);
        if (percent >= _trail.Value)
        {
            _trail.Jump(percent);   // healing: no trail
        }
        else
        {
            _trail.Set(percent);    // damage: lag, then drain
        }
    }
}
```

USS: put `trail` behind `fill` in the same track (`position: absolute; left: 0; top: 0; bottom: 0;`), with a
lighter colour. In a battle, pass `Group = GlintMotion.Clock.Group("battle")` to both transitions so pausing the
battle also pauses the bar.

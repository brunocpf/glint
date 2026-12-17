# Number counter

Counts a label up to a new value and retargets smoothly if the value changes mid-way.

```csharp
using BrunoCPF.Glint;
using UnityEngine.UIElements;

public sealed class Counter
{
    readonly Label _label;
    readonly Transition _value;
    int _shown = int.MinValue;

    public Counter(Label label, int start = 0)
    {
        _label = label;
        _value = new Transition(0.6f, Ease.OutQuart, Show, start);
        Show(start);
    }

    public MotionHandle Set(int value) => _value.Set(value);

    void Show(float value)
    {
        int rounded = (int)System.MathF.Round(value);
        if (rounded == _shown)
        {
            return;   // avoid rebuilding the string every frame
        }

        _shown = rounded;
        _label.text = rounded.ToString("N0");
    }
}
```

`Transition` runs from the value shown now, so calling `Set` repeatedly (score ticking up) never jumps back.
With reduced motion on, it jumps straight to the target.

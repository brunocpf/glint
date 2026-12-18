# Out-of-step loops (negative delay)

A row of identical loops started together pulses in step, which reads as one blinking block. Start each one at a
different place in its loop with a negative delay, as CSS does with `animation-delay: -1.2s`: there is no wait, the
loop simply begins partway through.

```csharp
using BrunoCPF.Glint;
using UnityEngine.UIElements;

public static class Starfield
{
    static readonly Keyframes Twinkle = new Keyframes()
        .At(0f, f => f.Opacity(0.25f).Scale(0.8f))
        .At(1f, f => f.Opacity(1f).Scale(1f));

    public static void Start(VisualElement sky)
    {
        int i = 0;
        foreach (VisualElement star in sky.Children())
        {
            // Spread the phases over the loop; the golden ratio avoids visible patterns.
            float phase = (i++ * 0.618f % 1f) * 3.4f;
            star.Play(Twinkle, 3.4f, delay: -phase, iterations: GlintMotion.Infinite,
                direction: PlaybackDirection.Alternate, ease: CubicBezier.EaseInOut);
        }
    }
}
```

The first frame is written at once at that phase, on the right iteration and direction. Tweens take the same
option: `el.Animate(2f).Rotate(0f, 360f).Loop().Delay(-0.5f)`. A delay longer than the whole animation finishes it
on its first step.

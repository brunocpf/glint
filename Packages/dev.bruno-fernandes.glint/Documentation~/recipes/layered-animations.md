# Layered animations: fade in then breathe, pop then blink

CSS lets one element run several animations (`animation: fade-in .7s 3.9s both, breathe 2.6s 4.6s infinite alternate`).
Glint does the same with several `Play` calls on the element: on a channel two of them drive, the one that started
last shows, and the one below takes over again when it ends. No wrapper elements are needed.

```csharp
using BrunoCPF.Glint;
using UnityEngine.UIElements;

public static class Beacon
{
    static readonly Keyframes FadeIn = new Keyframes().At(0f, f => f.Opacity(0f)).At(1f, f => f.Opacity(1f));
    static readonly Keyframes Breathe = new Keyframes().At(0f, f => f.Opacity(0.55f)).At(1f, f => f.Opacity(1f));
    static readonly Keyframes Pop = new Keyframes().At(0f, f => f.Opacity(0f).Scale(0.2f)).At(1f, f => f.Opacity(1f).Scale(1f));
    static readonly Keyframes Blink = new Keyframes()
        .At(0f, f => f.Opacity(1f)).At(0.5f, f => f.Opacity(0.25f)).At(1f, f => f.Opacity(1f));

    public static void Intro(VisualElement halo, VisualElement core)
    {
        // Fade in, then breathe on the same opacity; the breathe covers the fade's forwards fill once it starts.
        halo.Play(FadeIn, 0.7f, delay: 0.4f, fill: Fill.Both, ease: CubicBezier.EaseOut);
        halo.Play(Breathe, 2.6f, delay: 1.1f, iterations: GlintMotion.Infinite,
            direction: PlaybackDirection.Alternate, ease: CubicBezier.EaseInOut);

        // Pop (scale and opacity), then blink: the blink takes opacity, the pop finishes its scale.
        core.Play(Pop, 0.3f, delay: 0.6f, fill: Fill.Backwards);
        core.Play(Blink, 0.9f, delay: 0.85f, iterations: GlintMotion.Infinite, ease: new Steps(1, StepPosition.JumpEnd));
    }

    // A one-shot over a running loop: the loop is covered while the pop plays and shows again after it.
    public static void Ping(VisualElement core) => core.Play(Pop, 0.25f);
}
```

The rules, in short: the latest motion to start writing a channel shows it; a `Fill.None` or cancelled motion hands
the channel back; a forwards fill keeps it (the motions below lose it, and one left with nothing is cancelled);
replaying the same `Keyframes` restarts it; a new tween replaces older tweens. `clock.Describe()` marks covered
motions.

# Toast: enter, wait, exit

Slides up and fades in, waits, fades out, then removes itself. The wait keeps its time under reduced motion;
the slide does not run.

```csharp
using BrunoCPF.Glint;
using UnityEngine.UIElements;

public static class Toasts
{
    public static async void Show(VisualElement host, string message, float seconds = 2.5f)
    {
        var toast = new Label(message);
        toast.AddToClassList("toast");
        host.Add(toast);

        await toast.Animate(0.24f)
            .Opacity(0f, 1f)
            .TranslateY(12f, 0f);

        await toast.GetGlintClock().Wait(seconds);
        await toast.FadeOut(0.2f);      // Fill.Forwards: stays invisible
        toast.RemoveFromHierarchy();
    }
}
```

To dismiss early, keep the element and call `toast.StopAnimations()` before fading it out; the newer
opacity motion also takes over from any running one on its own.

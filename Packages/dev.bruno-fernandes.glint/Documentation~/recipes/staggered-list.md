# Staggered list

Each row pops in 40 ms after the previous one. `Fill.Both` keeps waiting rows at their first frame (invisible)
and keeps the final frame afterwards.

```csharp
using BrunoCPF.Glint;
using UnityEngine.UIElements;

public static class ListMotion
{
    static readonly Keyframes RowIn = new Keyframes()
        .At(0f, f => f.Opacity(0f).TranslateY(10f).Scale(0.98f))
        .At(1f, f => f.Opacity(1f).TranslateY(0f).Scale(1f));

    public static MotionHandle Reveal(VisualElement list) =>
        list.Children().Stagger(0.04f, (row, i) => row.Play(RowIn, 0.3f, fill: Fill.Both, ease: Ease.Out));
}
```

`await ListMotion.Reveal(list);` resumes when the last row has finished. To leave inline styles clean
afterwards, play with `Fill.Backwards` instead: values return to USS at the end of each row.

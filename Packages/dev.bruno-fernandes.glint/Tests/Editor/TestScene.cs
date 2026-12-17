using UnityEngine.UIElements;

namespace BrunoCPF.Glint.Tests
{
    /// <summary>A manual clock and a root element that uses it, for deterministic motion tests.</summary>
    internal sealed class TestScene
    {
        internal TestScene()
        {
            Clock = GlintClock.Manual();
            Root = new VisualElement { name = "root" };
            Root.SetGlintClock(Clock);
        }

        internal GlintClock Clock { get; }

        internal VisualElement Root { get; }

        internal VisualElement Add(string name)
        {
            VisualElement element = new VisualElement { name = name };
            Root.Add(element);
            return element;
        }

        internal static float Opacity(VisualElement element) => element.style.opacity.value;

        internal static bool OpacityInline(VisualElement element) => element.style.opacity.keyword == StyleKeyword.Undefined;

        internal static float TranslateX(VisualElement element) => element.style.translate.value.x.value;

        internal static float TranslateY(VisualElement element) => element.style.translate.value.y.value;

        internal static float ScaleX(VisualElement element) => element.style.scale.value.value.x;

        internal static float ScaleY(VisualElement element) => element.style.scale.value.value.y;

        internal static float Rotate(VisualElement element) => element.style.rotate.value.angle.ToDegrees();
    }
}

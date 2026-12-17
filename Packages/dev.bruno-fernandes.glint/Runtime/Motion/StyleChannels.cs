using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>Reads and writes the inline transform and opacity channels that Glint animates.</summary>
    internal static class StyleChannels
    {
        internal const int Count = 6;
        internal const int OpacityIndex = 0;
        internal const int TranslateXIndex = 1;
        internal const int TranslateYIndex = 2;
        internal const int ScaleXIndex = 3;
        internal const int ScaleYIndex = 4;
        internal const int RotateIndex = 5;
        internal const int TranslateMask = (1 << TranslateXIndex) | (1 << TranslateYIndex);
        internal const int ScaleMask = (1 << ScaleXIndex) | (1 << ScaleYIndex);

        internal static string Name(int index) => index switch
        {
            OpacityIndex => "opacity",
            TranslateXIndex => "translateX",
            TranslateYIndex => "translateY",
            ScaleXIndex => "scaleX",
            ScaleYIndex => "scaleY",
            _ => "rotate",
        };

        internal static float Neutral(int index) => index == OpacityIndex || index == ScaleXIndex || index == ScaleYIndex ? 1f : 0f;

        /// <summary>The value now: the inline style if set, else the resolved style.</summary>
        internal static float Read(VisualElement element, int index)
        {
            IStyle style = element.style;
            switch (index)
            {
                case OpacityIndex:
                {
                    StyleFloat inline = style.opacity;
                    return inline.keyword == StyleKeyword.Undefined ? inline.value : element.resolvedStyle.opacity;
                }

                case TranslateXIndex:
                case TranslateYIndex:
                {
                    StyleTranslate inline = style.translate;
                    if (inline.keyword == StyleKeyword.Undefined)
                    {
                        return index == TranslateXIndex
                            ? Pixels(inline.value.x, element.layout.width)
                            : Pixels(inline.value.y, element.layout.height);
                    }

                    Vector3 resolved = element.resolvedStyle.translate;
                    return index == TranslateXIndex ? resolved.x : resolved.y;
                }

                case ScaleXIndex:
                case ScaleYIndex:
                {
                    StyleScale inline = style.scale;
                    Vector3 value = inline.keyword == StyleKeyword.Undefined ? inline.value.value : element.resolvedStyle.scale.value;
                    return index == ScaleXIndex ? value.x : value.y;
                }

                default:
                {
                    StyleRotate inline = style.rotate;
                    return inline.keyword == StyleKeyword.Undefined ? inline.value.angle.ToDegrees() : element.resolvedStyle.rotate.angle.ToDegrees();
                }
            }
        }

        /// <summary>Writes the channels in <paramref name="mask"/> from <paramref name="values"/> (indexed by channel).</summary>
        internal static void Write(VisualElement element, int mask, float[] values)
        {
            IStyle style = element.style;
            if ((mask & (1 << OpacityIndex)) != 0)
            {
                style.opacity = values[OpacityIndex];
            }

            if ((mask & TranslateMask) != 0)
            {
                float x = (mask & (1 << TranslateXIndex)) != 0 ? values[TranslateXIndex] : Read(element, TranslateXIndex);
                float y = (mask & (1 << TranslateYIndex)) != 0 ? values[TranslateYIndex] : Read(element, TranslateYIndex);
                style.translate = new Translate(new Length(x), new Length(y));
            }

            if ((mask & ScaleMask) != 0)
            {
                float x = (mask & (1 << ScaleXIndex)) != 0 ? values[ScaleXIndex] : Read(element, ScaleXIndex);
                float y = (mask & (1 << ScaleYIndex)) != 0 ? values[ScaleYIndex] : Read(element, ScaleYIndex);
                style.scale = new Scale(new Vector2(x, y));
            }

            if ((mask & (1 << RotateIndex)) != 0)
            {
                style.rotate = new Rotate(new Angle(values[RotateIndex], AngleUnit.Degree));
            }
        }

        /// <summary>
        /// A translate length in pixels. Percentages resolve against <paramref name="size"/> (the element's own width or
        /// height, as in CSS); before the first layout they count as zero.
        /// </summary>
        internal static float Pixels(Length length, float size)
        {
            if (length.unit != LengthUnit.Percent)
            {
                return length.value;
            }

            return float.IsNaN(size) ? 0f : length.value * size / 100f;
        }

        /// <summary>
        /// Clears the inline style behind the channels in <paramref name="mask"/>, returning them to USS. Translate and
        /// scale are one style property each for two channels: when another motion still drives the other axis
        /// (<paramref name="kept"/>), the cleared axis is written as its neutral value and the kept axis keeps its
        /// value, so the property is only cleared once neither axis is driven.
        /// </summary>
        internal static void Clear(VisualElement element, int mask, int kept = 0)
        {
            IStyle style = element.style;
            if ((mask & (1 << OpacityIndex)) != 0)
            {
                style.opacity = StyleKeyword.Null;
            }

            if ((mask & TranslateMask) != 0)
            {
                if ((kept & ~mask & TranslateMask) == 0)
                {
                    style.translate = StyleKeyword.Null;
                }
                else
                {
                    float x = (mask & (1 << TranslateXIndex)) != 0 ? 0f : Read(element, TranslateXIndex);
                    float y = (mask & (1 << TranslateYIndex)) != 0 ? 0f : Read(element, TranslateYIndex);
                    style.translate = new Translate(new Length(x), new Length(y));
                }
            }

            if ((mask & ScaleMask) != 0)
            {
                if ((kept & ~mask & ScaleMask) == 0)
                {
                    style.scale = StyleKeyword.Null;
                }
                else
                {
                    float x = (mask & (1 << ScaleXIndex)) != 0 ? 1f : Read(element, ScaleXIndex);
                    float y = (mask & (1 << ScaleYIndex)) != 0 ? 1f : Read(element, ScaleYIndex);
                    style.scale = new Scale(new Vector2(x, y));
                }
            }

            if ((mask & (1 << RotateIndex)) != 0)
            {
                style.rotate = StyleKeyword.Null;
            }
        }
    }

    /// <summary>The inline transform and opacity values of an element, saved so a first-frame write can be undone.</summary>
    internal struct InlineSnapshot
    {
        private StyleFloat _opacity;
        private StyleTranslate _translate;
        private StyleScale _scale;
        private StyleRotate _rotate;
        private int _mask;

        internal void Capture(VisualElement element, int mask)
        {
            IStyle style = element.style;
            _mask = mask;
            _opacity = style.opacity;
            _translate = style.translate;
            _scale = style.scale;
            _rotate = style.rotate;
        }

        internal readonly void Restore(VisualElement element)
        {
            IStyle style = element.style;
            if ((_mask & (1 << StyleChannels.OpacityIndex)) != 0)
            {
                style.opacity = _opacity;
            }

            if ((_mask & StyleChannels.TranslateMask) != 0)
            {
                style.translate = _translate;
            }

            if ((_mask & StyleChannels.ScaleMask) != 0)
            {
                style.scale = _scale;
            }

            if ((_mask & (1 << StyleChannels.RotateIndex)) != 0)
            {
                style.rotate = _rotate;
            }
        }
    }
}

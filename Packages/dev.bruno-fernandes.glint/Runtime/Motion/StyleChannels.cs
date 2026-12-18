using System.Runtime.CompilerServices;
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
        /// Puts back the underlying inline style (what was there before Glint animated it, from
        /// <paramref name="underlying"/>) behind the channels in <paramref name="mask"/>, as CSS does when an animation
        /// with <c>fill: none</c> ends. Translate and scale are one style property each for two channels: when another
        /// motion still drives the other axis (<paramref name="kept"/>), the ended axis is written as its underlying value
        /// and the kept axis keeps its value, so the whole property is only restored once neither axis is driven.
        /// </summary>
        internal static void Restore(VisualElement element, int mask, int kept, InlineBase underlying)
        {
            IStyle style = element.style;
            if ((mask & (1 << OpacityIndex)) != 0)
            {
                style.opacity = underlying.Opacity;
                underlying.Release(InlineBase.OpacityProperty);
            }

            if ((mask & TranslateMask) != 0)
            {
                if ((kept & ~mask & TranslateMask) == 0)
                {
                    style.translate = underlying.Translate;
                    underlying.Release(InlineBase.TranslateProperty);
                }
                else
                {
                    StyleTranslate inline = underlying.Translate;
                    bool set = inline.keyword == StyleKeyword.Undefined;
                    float x = (mask & (1 << TranslateXIndex)) == 0 ? Read(element, TranslateXIndex) : set ? Pixels(inline.value.x, element.layout.width) : 0f;
                    float y = (mask & (1 << TranslateYIndex)) == 0 ? Read(element, TranslateYIndex) : set ? Pixels(inline.value.y, element.layout.height) : 0f;
                    style.translate = new Translate(new Length(x), new Length(y));
                    underlying.Wrote(element, InlineBase.TranslateProperty);
                }
            }

            if ((mask & ScaleMask) != 0)
            {
                if ((kept & ~mask & ScaleMask) == 0)
                {
                    style.scale = underlying.Scale;
                    underlying.Release(InlineBase.ScaleProperty);
                }
                else
                {
                    StyleScale inline = underlying.Scale;
                    Vector3 value = inline.keyword == StyleKeyword.Undefined ? inline.value.value : Vector3.one;
                    float x = (mask & (1 << ScaleXIndex)) != 0 ? value.x : Read(element, ScaleXIndex);
                    float y = (mask & (1 << ScaleYIndex)) != 0 ? value.y : Read(element, ScaleYIndex);
                    style.scale = new Scale(new Vector2(x, y));
                    underlying.Wrote(element, InlineBase.ScaleProperty);
                }
            }

            if ((mask & (1 << RotateIndex)) != 0)
            {
                style.rotate = underlying.Rotate;
                underlying.Release(InlineBase.RotateProperty);
            }
        }

        /// <summary>The style properties (<see cref="InlineBase"/> bits) behind the channels in <paramref name="mask"/>.</summary>
        internal static int Properties(int mask)
        {
            int properties = 0;
            if ((mask & (1 << OpacityIndex)) != 0)
            {
                properties |= InlineBase.OpacityProperty;
            }

            if ((mask & TranslateMask) != 0)
            {
                properties |= InlineBase.TranslateProperty;
            }

            if ((mask & ScaleMask) != 0)
            {
                properties |= InlineBase.ScaleProperty;
            }

            if ((mask & (1 << RotateIndex)) != 0)
            {
                properties |= InlineBase.RotateProperty;
            }

            return properties;
        }
    }

    /// <summary>
    /// The underlying inline opacity, translate, scale and rotate of one element: what its own code or UXML set before
    /// Glint animated them, which a <c>fill: none</c> motion puts back at its end. Values Glint wrote (a running
    /// motion's frame, a cancelled motion's last frame, a forwards fill) are not underlying: a motion that starts while
    /// the inline value is still the one Glint last wrote inherits the recorded underlying value instead. Once the
    /// element's code sets a different inline value, that value becomes the underlying one. Shared by every clock.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal sealed class InlineBase
    {
        internal const int OpacityProperty = 1;
        internal const int TranslateProperty = 2;
        internal const int ScaleProperty = 4;
        internal const int RotateProperty = 8;

        private static ConditionalWeakTable<VisualElement, InlineBase> _bases = new ConditionalWeakTable<VisualElement, InlineBase>();

        private State _state;

        internal StyleFloat Opacity => _state.Opacity;

        internal StyleTranslate Translate => _state.Translate;

        internal StyleScale Scale => _state.Scale;

        internal StyleRotate Rotate => _state.Rotate;

        /// <summary>
        /// The element's record, with the properties behind <paramref name="mask"/> brought up to date: each takes the
        /// element's inline value now unless that is still the value Glint last wrote. Call before writing a motion's
        /// first frame.
        /// </summary>
        internal static InlineBase Capture(VisualElement element, int mask)
        {
            InlineBase record = _bases.GetValue(element, _ => new InlineBase());
            record.Take(element, StyleChannels.Properties(mask));
            return record;
        }

        /// <summary>The element's record, or null when Glint never animated it.</summary>
        internal static InlineBase? Find(VisualElement element) => _bases.TryGetValue(element, out InlineBase? record) ? record : null;

        /// <summary>
        /// Puts back the underlying inline value of the properties behind <paramref name="mask"/> on an element no motion
        /// drives any more (clears them when Glint never recorded one).
        /// </summary>
        internal static void RestoreUnderlying(VisualElement element, int mask)
        {
            InlineBase record = Capture(element, mask);
            StyleChannels.Restore(element, mask, 0, record);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics() => _bases = new ConditionalWeakTable<VisualElement, InlineBase>();

        /// <summary>A copy of the record, so a first-frame write that is undone can undo its capture too.</summary>
        internal State Save() => _state;

        internal void Load(State state) => _state = state;

        /// <summary>Notes the inline value Glint just wrote to the properties behind <paramref name="mask"/>.</summary>
        internal void WroteChannels(VisualElement element, int mask) => Wrote(element, StyleChannels.Properties(mask));

        internal void Wrote(VisualElement element, int properties)
        {
            IStyle style = element.style;
            if ((properties & OpacityProperty) != 0)
            {
                _state.WrittenOpacity = style.opacity;
            }

            if ((properties & TranslateProperty) != 0)
            {
                _state.WrittenTranslate = style.translate;
            }

            if ((properties & ScaleProperty) != 0)
            {
                _state.WrittenScale = style.scale;
            }

            if ((properties & RotateProperty) != 0)
            {
                _state.WrittenRotate = style.rotate;
            }
        }

        /// <summary>The element holds its underlying value again: forget the record for these properties.</summary>
        internal void Release(int properties) => _state.Held &= ~properties;

        private void Take(VisualElement element, int properties)
        {
            IStyle style = element.style;
            if ((properties & OpacityProperty) != 0)
            {
                StyleFloat inline = style.opacity;
                if ((_state.Held & OpacityProperty) == 0 || inline != _state.WrittenOpacity)
                {
                    _state.Opacity = inline;
                    _state.WrittenOpacity = inline;
                }
            }

            if ((properties & TranslateProperty) != 0)
            {
                StyleTranslate inline = style.translate;
                if ((_state.Held & TranslateProperty) == 0 || inline != _state.WrittenTranslate)
                {
                    _state.Translate = inline;
                    _state.WrittenTranslate = inline;
                }
            }

            if ((properties & ScaleProperty) != 0)
            {
                StyleScale inline = style.scale;
                if ((_state.Held & ScaleProperty) == 0 || inline != _state.WrittenScale)
                {
                    _state.Scale = inline;
                    _state.WrittenScale = inline;
                }
            }

            if ((properties & RotateProperty) != 0)
            {
                StyleRotate inline = style.rotate;
                if ((_state.Held & RotateProperty) == 0 || inline != _state.WrittenRotate)
                {
                    _state.Rotate = inline;
                    _state.WrittenRotate = inline;
                }
            }

            _state.Held |= properties;
        }

        /// <summary>The recorded values; a struct so it can be saved and loaded whole.</summary>
        internal struct State
        {
            internal int Held { get; set; }

            internal StyleFloat Opacity { get; set; }

            internal StyleTranslate Translate { get; set; }

            internal StyleScale Scale { get; set; }

            internal StyleRotate Rotate { get; set; }

            internal StyleFloat WrittenOpacity { get; set; }

            internal StyleTranslate WrittenTranslate { get; set; }

            internal StyleScale WrittenScale { get; set; }

            internal StyleRotate WrittenRotate { get; set; }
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

using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>A from/to tween over style channels and custom values; with neither it is a plain wait. Pooled per clock.</summary>
    internal sealed class TweenMotion : Motion
    {
        private readonly float[] _from = new float[StyleChannels.Count];
        private readonly float[] _to = new float[StyleChannels.Count];
        private readonly float[] _values = new float[StyleChannels.Count];
        private readonly List<CustomChannel> _custom = new List<CustomChannel>();
        private int _fromCurrent;
        private bool _opacityFromInline;

        internal Easing Ease { get; set; }

        internal override bool HasCustom => _custom.Count > 0;

        internal override string Kind => Target != null ? "Animate" : _custom.Count > 0 ? "Tween" : "Wait";

        internal void SetChannel(int index, float from, float to)
        {
            _from[index] = from;
            _to[index] = to;
            Channels |= 1 << index;
            _fromCurrent &= ~(1 << index);
            if (index == StyleChannels.OpacityIndex)
            {
                _opacityFromInline = false;
            }
        }

        internal void SetChannelTo(int index, float to)
        {
            _to[index] = to;
            Channels |= 1 << index;
            _fromCurrent |= 1 << index;
            if (index == StyleChannels.OpacityIndex)
            {
                _opacityFromInline = false;
            }
        }

        /// <summary>Opacity from the inline value when one is set (a fade in progress), else from 0. Used by FadeIn.</summary>
        internal void SetOpacityFromInlineOrZero(float to)
        {
            SetChannel(StyleChannels.OpacityIndex, 0f, to);
            _opacityFromInline = true;
        }

        internal void AddCustom(float from, float to, Action<float> apply) => _custom.Add(new CustomChannel(from, to, apply));

        internal override void Recycle()
        {
            ResetBase();
            _custom.Clear();
            _fromCurrent = 0;
            _opacityFromInline = false;
            Ease = default;
            Clock.ReturnTween(this);
        }

        protected override void OnBegin()
        {
            if (Target == null)
            {
                return;
            }

            if (!Primed)
            {
                PrepareStart();
            }

            Clock.Overwrite(this);
        }

        protected override void PrepareStart()
        {
            VisualElement? target = Target;
            if (target == null)
            {
                return;
            }

            for (int i = 0; i < StyleChannels.Count; i++)
            {
                if ((_fromCurrent & (1 << i)) != 0)
                {
                    _from[i] = StyleChannels.Read(target, i);
                }
            }

            if (_opacityFromInline)
            {
                StyleFloat inline = target.style.opacity;
                _from[StyleChannels.OpacityIndex] = inline.keyword == StyleKeyword.Undefined ? inline.value : 0f;
            }
        }

        protected override void Apply(float progress)
        {
            ApplyStyle(progress);
            if (_custom.Count == 0)
            {
                return;
            }

            float eased = Ease.Evaluate(progress);
            for (int i = 0; i < _custom.Count; i++)
            {
                CustomChannel channel = _custom[i];
                channel.Apply(channel.From + ((channel.To - channel.From) * eased));
            }
        }

        protected override void ApplyStyle(float progress)
        {
            VisualElement? target = Target;
            if (target == null || Channels == 0)
            {
                return;
            }

            float eased = Ease.Evaluate(progress);
            for (int i = 0; i < StyleChannels.Count; i++)
            {
                _values[i] = _from[i] + ((_to[i] - _from[i]) * eased);
            }

            StyleChannels.Write(target, Channels, _values);
        }

        protected override void OnEnd(bool completed)
        {
            if (completed && Target != null && Channels != 0 && !FillsForwards)
            {
                StyleChannels.Clear(Target, Channels);
            }
        }

        protected override void DescribeDetails(StringBuilder builder)
        {
            string separator = " ";
            for (int i = 0; i < StyleChannels.Count; i++)
            {
                if ((Channels & (1 << i)) == 0)
                {
                    continue;
                }

                builder.Append(separator).Append(StyleChannels.Name(i)).Append(' ');
                builder.Append((_fromCurrent & (1 << i)) != 0 && !Begun ? "current" : Number(_from[i]));
                builder.Append("->").Append(Number(_to[i]));
                separator = ", ";
            }

            for (int i = 0; i < _custom.Count; i++)
            {
                builder.Append(separator).Append("value ").Append(Number(_custom[i].From)).Append("->").Append(Number(_custom[i].To));
                separator = ", ";
            }

            if (Kind != "Wait")
            {
                builder.Append(" | ").Append(Ease.ToString());
            }
        }

        private readonly struct CustomChannel
        {
            internal CustomChannel(float from, float to, Action<float> apply)
            {
                From = from;
                To = to;
                Apply = apply;
            }

            internal float From { get; }

            internal float To { get; }

            internal Action<float> Apply { get; }
        }
    }
}

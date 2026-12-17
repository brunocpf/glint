using System.Text;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>Plays a <see cref="BrunoCPF.Glint.Keyframes"/> definition on an element. Pooled per clock.</summary>
    internal sealed class KeyframesMotion : Motion
    {
        private readonly float[] _current = new float[StyleChannels.Count];
        private readonly float[] _values = new float[StyleChannels.Count];

        internal Keyframes? Keyframes { get; set; }

        internal Easing Ease { get; set; }

        internal override string Kind => "Play";

        internal override void Recycle()
        {
            ResetBase();
            Keyframes = null;
            Ease = default;
            Clock.ReturnKeyframes(this);
        }

        protected override void OnBegin()
        {
            if (!Primed)
            {
                PrepareStart();
            }

            Clock.Overwrite(this);
        }

        protected override void PrepareStart()
        {
            VisualElement? target = Target;
            for (int i = 0; i < StyleChannels.Count; i++)
            {
                if ((Channels & (1 << i)) != 0)
                {
                    _current[i] = target != null ? StyleChannels.Read(target, i) : StyleChannels.Neutral(i);
                }
            }
        }

        protected override void Apply(float progress) => ApplyStyle(progress);

        protected override void ApplyStyle(float progress)
        {
            Keyframes? keyframes = Keyframes;
            VisualElement? target = Target;
            if (keyframes == null || target == null || Channels == 0)
            {
                return;
            }

            for (int i = 0; i < StyleChannels.Count; i++)
            {
                if ((Channels & (1 << i)) != 0)
                {
                    _values[i] = keyframes.Evaluate(i, progress, Ease, _current[i]);
                }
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
                if ((Channels & (1 << i)) != 0)
                {
                    builder.Append(separator).Append(StyleChannels.Name(i));
                    separator = ", ";
                }
            }

            builder.Append(" | ").Append(Ease.ToString());
        }
    }
}

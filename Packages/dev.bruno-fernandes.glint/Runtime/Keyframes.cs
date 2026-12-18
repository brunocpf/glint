using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// A CSS <c>@keyframes</c> definition over opacity, translate, scale and rotate. Each channel is its own track:
    /// a key only exists where an <see cref="At"/> sets that channel, and a track missing its 0 or 1 key uses the
    /// element's value at the start (as CSS does). Easing passed to <see cref="At"/> shapes, for each channel set there,
    /// the segment from that key to the channel's next key, like <c>animation-timing-function</c> inside a keyframe.
    /// Define once (for example in a <c>static readonly</c> field) and play many times.
    /// </summary>
    public sealed class Keyframes
    {
        private readonly List<Key>?[] _tracks = new List<Key>?[StyleChannels.Count];

        /// <summary>Channel mask of the tracks that have keys.</summary>
        internal int Channels { get; private set; }

        /// <summary>
        /// A CSS animation of 0%, 50%, 100% that goes 0 → 1 → 0: the value at <paramref name="time"/> for a loop of
        /// <paramref name="period"/> seconds, each half eased by <paramref name="ease"/>. For pulses and glows driven from <see cref="GlintClock.Time"/>.
        /// </summary>
        /// <param name="time">Seconds, usually <c>clock.Time</c>.</param>
        /// <param name="period">Seconds per full pulse; above zero.</param>
        /// <param name="ease">Easing of each half.</param>
        /// <returns>0 at the ends of a period, 1 in its middle.</returns>
        public static float Pulse(double time, float period, Easing ease)
        {
            if (!(period > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(period), GlintErrors.Format("GL0105", "Pulse needs a period above zero."));
            }

            double cycles = time / period;
            float phase = (float)(cycles - Math.Floor(cycles));
            return phase < 0.5f ? ease.Evaluate(phase * 2f) : 1f - ease.Evaluate((phase - 0.5f) * 2f);
        }

        /// <summary>Adds the keyframe at <paramref name="offset"/>, setting values with <paramref name="frame"/>.</summary>
        /// <param name="offset">Position in the animation, 0..1.</param>
        /// <param name="frame">Sets channel values, for example <c>f =&gt; f.Scale(0.8f).Opacity(0f)</c>.</param>
        /// <param name="ease">Easing from this key to each channel's next key; the animation's default when null.</param>
        /// <returns>This instance.</returns>
        public Keyframes At(float offset, Action<KeyframeBuilder> frame, Easing? ease = null)
        {
            if (!(offset >= 0f && offset <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(offset), GlintErrors.Format("GL0120", "Keyframe offsets must be within 0..1."));
            }

            if (frame == null)
            {
                throw new ArgumentNullException(nameof(frame), GlintErrors.Format("GL0130", "At needs a frame callback."));
            }

            frame(new KeyframeBuilder(this, offset, ease));
            return this;
        }

        /// <summary>Plays on <paramref name="element"/>; the same as <c>element.Play(this, ...)</c>.</summary>
        /// <param name="element">The element.</param>
        /// <param name="duration">Seconds per iteration.</param>
        /// <param name="delay">Seconds before starting; negative starts that many seconds in.</param>
        /// <param name="fill">Fill mode.</param>
        /// <param name="iterations">Iterations; <see cref="GlintMotion.Infinite"/> loops.</param>
        /// <param name="direction">Direction.</param>
        /// <param name="ease">Default segment easing; CSS <c>ease</c> when null.</param>
        /// <param name="reduced">Reduced-motion behaviour.</param>
        /// <param name="group">Optional group.</param>
        /// <returns>The handle.</returns>
        public MotionHandle Play(
            VisualElement element,
            float duration,
            float delay = 0f,
            Fill fill = Fill.None,
            float iterations = 1f,
            PlaybackDirection direction = PlaybackDirection.Normal,
            Easing? ease = null,
            Reduced reduced = Reduced.Instant,
            GlintGroup? group = null) =>
            element.Play(this, duration, delay, fill, iterations, direction, ease, reduced, group);

        /// <summary>Writes the frame at <paramref name="progress"/> (0..1) to <paramref name="element"/> now, with no clock. Missing end keys use neutral values (opacity 1, translate 0, scale 1, rotate 0). For previews and scrubbing.</summary>
        /// <param name="element">The element.</param>
        /// <param name="progress">Progress, 0..1.</param>
        /// <param name="ease">Default segment easing; CSS <c>ease</c> when null.</param>
        public void Apply(VisualElement element, float progress, Easing? ease = null)
        {
            if (element == null)
            {
                throw new ArgumentNullException(nameof(element), GlintErrors.Format("GL0101", "Apply needs an element."));
            }

            float[] values = new float[StyleChannels.Count];
            Easing easing = ease ?? CubicBezier.Ease;
            for (int i = 0; i < StyleChannels.Count; i++)
            {
                if ((Channels & (1 << i)) != 0)
                {
                    values[i] = Evaluate(i, progress, easing, StyleChannels.Neutral(i));
                }
            }

            StyleChannels.Write(element, Channels, values);
        }

        internal void Set(int channel, float offset, float value, Easing? ease)
        {
            List<Key> track = _tracks[channel] ??= new List<Key>();
            Channels |= 1 << channel;
            Key key = new Key(offset, value, ease ?? default, ease.HasValue);
            for (int i = 0; i < track.Count; i++)
            {
                if (track[i].Offset == offset)
                {
                    track[i] = ease.HasValue ? key : new Key(offset, value, track[i].Ease, track[i].HasEase);
                    return;
                }

                if (track[i].Offset > offset)
                {
                    track.Insert(i, key);
                    return;
                }
            }

            track.Add(key);
        }

        /// <summary>The channel's value at <paramref name="t"/>; <paramref name="current"/> fills a missing 0 or 1 key.</summary>
        internal float Evaluate(int channel, float t, Easing defaultEase, float current)
        {
            List<Key>? track = _tracks[channel];
            if (track == null || track.Count == 0)
            {
                return current;
            }

            bool hasStart = track[0].Offset > 0f;
            bool hasEnd = track[track.Count - 1].Offset < 1f;
            int total = track.Count + (hasStart ? 1 : 0) + (hasEnd ? 1 : 0);
            Key first = KeyAt(track, 0, hasStart, current);
            if (t <= first.Offset)
            {
                return first.Value;
            }

            for (int i = 1; i < total; i++)
            {
                Key key = KeyAt(track, i, hasStart, current);
                if (t > key.Offset)
                {
                    continue;
                }

                Key from = KeyAt(track, i - 1, hasStart, current);
                float span = key.Offset - from.Offset;
                float local = span <= 0f ? 1f : (t - from.Offset) / span;
                Easing easing = from.HasEase ? from.Ease : defaultEase;
                return from.Value + ((key.Value - from.Value) * easing.Evaluate(local));
            }

            return KeyAt(track, total - 1, hasStart, current).Value;
        }

        private static Key KeyAt(List<Key> track, int index, bool hasStart, float current)
        {
            if (hasStart)
            {
                if (index == 0)
                {
                    return new Key(0f, current, default, false);
                }

                index--;
            }

            return index < track.Count ? track[index] : new Key(1f, current, default, false);
        }

        private readonly struct Key
        {
            internal Key(float offset, float value, Easing ease, bool hasEase)
            {
                Offset = offset;
                Value = value;
                Ease = ease;
                HasEase = hasEase;
            }

            internal float Offset { get; }

            internal float Value { get; }

            internal Easing Ease { get; }

            internal bool HasEase { get; }
        }
    }

    /// <summary>Sets channel values for one keyframe inside <see cref="Keyframes.At"/>.</summary>
    public readonly struct KeyframeBuilder
    {
        private readonly Keyframes _owner;
        private readonly float _offset;
        private readonly Easing? _ease;

        internal KeyframeBuilder(Keyframes owner, float offset, Easing? ease)
        {
            _owner = owner;
            _offset = offset;
            _ease = ease;
        }

        /// <summary>Sets opacity at this key.</summary>
        /// <param name="value">Opacity.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder Opacity(float value) => Set(StyleChannels.OpacityIndex, value);

        /// <summary>Sets translate X (px) at this key.</summary>
        /// <param name="value">Pixels.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder TranslateX(float value) => Set(StyleChannels.TranslateXIndex, value);

        /// <summary>Sets translate Y (px) at this key.</summary>
        /// <param name="value">Pixels.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder TranslateY(float value) => Set(StyleChannels.TranslateYIndex, value);

        /// <summary>Sets translate (px) at this key.</summary>
        /// <param name="value">Offset in pixels.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder Translate(Vector2 value) => TranslateX(value.x).TranslateY(value.y);

        /// <summary>Sets a uniform scale at this key.</summary>
        /// <param name="value">Scale.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder Scale(float value) => ScaleX(value).ScaleY(value);

        /// <summary>Sets scale X at this key.</summary>
        /// <param name="value">Scale.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder ScaleX(float value) => Set(StyleChannels.ScaleXIndex, value);

        /// <summary>Sets scale Y at this key.</summary>
        /// <param name="value">Scale.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder ScaleY(float value) => Set(StyleChannels.ScaleYIndex, value);

        /// <summary>Sets rotate (degrees) at this key.</summary>
        /// <param name="degrees">Angle.</param>
        /// <returns>This builder.</returns>
        public KeyframeBuilder Rotate(float degrees) => Set(StyleChannels.RotateIndex, degrees);

        private KeyframeBuilder Set(int channel, float value)
        {
            _owner.Set(channel, _offset, value, _ease);
            return this;
        }
    }
}

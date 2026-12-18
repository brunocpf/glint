using System;
using UnityEngine;

namespace BrunoCPF.Glint
{
    /// <summary>
    /// Fluent setup for a tween returned by <c>element.Animate(seconds)</c> and <see cref="GlintMotion.Tween"/>. The motion
    /// starts on its clock's next step without a terminal call; configure it in the same statement or frame. It can be
    /// awaited and converts implicitly to <see cref="MotionHandle"/>. Values follow CSS: channels write inline style;
    /// with <see cref="Fill.None"/> the element returns to its underlying value at the end (the inline value set before
    /// the motion, else USS).
    /// </summary>
    public readonly struct MotionBuilder
    {
        private readonly TweenMotion? _motion;
        private readonly int _version;

        internal MotionBuilder(TweenMotion motion)
        {
            _motion = motion;
            _version = motion.Version;
        }

        /// <summary>The handle of the motion being built.</summary>
        public MotionHandle Handle => _motion == null ? default : new MotionHandle(_motion, _version);

        /// <summary>True while the motion is pending or running.</summary>
        public bool IsActive => Handle.IsActive;

        /// <summary>Converts to the motion's handle.</summary>
        /// <param name="builder">The builder.</param>
        public static implicit operator MotionHandle(MotionBuilder builder) => builder.Handle;

        /// <summary>Animates opacity from <paramref name="from"/> to <paramref name="to"/>.</summary>
        /// <param name="from">Start opacity.</param>
        /// <param name="to">End opacity.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Opacity(float from, float to) => Channel(StyleChannels.OpacityIndex, from, to);

        /// <summary>Animates opacity from its current value to <paramref name="to"/>.</summary>
        /// <param name="to">End opacity.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Opacity(float to) => ChannelTo(StyleChannels.OpacityIndex, to);

        /// <summary>Animates <c>translate</c> X in pixels.</summary>
        /// <param name="from">Start X.</param>
        /// <param name="to">End X.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder TranslateX(float from, float to) => Channel(StyleChannels.TranslateXIndex, from, to);

        /// <summary>Animates <c>translate</c> X in pixels from its current value.</summary>
        /// <param name="to">End X.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder TranslateX(float to) => ChannelTo(StyleChannels.TranslateXIndex, to);

        /// <summary>Animates <c>translate</c> Y in pixels.</summary>
        /// <param name="from">Start Y.</param>
        /// <param name="to">End Y.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder TranslateY(float from, float to) => Channel(StyleChannels.TranslateYIndex, from, to);

        /// <summary>Animates <c>translate</c> Y in pixels from its current value.</summary>
        /// <param name="to">End Y.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder TranslateY(float to) => ChannelTo(StyleChannels.TranslateYIndex, to);

        /// <summary>Animates <c>translate</c> on both axes, in pixels.</summary>
        /// <param name="from">Start offset.</param>
        /// <param name="to">End offset.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Translate(Vector2 from, Vector2 to) => TranslateX(from.x, to.x).TranslateY(from.y, to.y);

        /// <summary>Animates <c>translate</c> on both axes from the current offset.</summary>
        /// <param name="to">End offset.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Translate(Vector2 to) => TranslateX(to.x).TranslateY(to.y);

        /// <summary>Animates a uniform <c>scale</c>.</summary>
        /// <param name="from">Start scale.</param>
        /// <param name="to">End scale.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Scale(float from, float to) => ScaleX(from, to).ScaleY(from, to);

        /// <summary>Animates a uniform <c>scale</c> from the current value of each axis.</summary>
        /// <param name="to">End scale.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Scale(float to) => ScaleX(to).ScaleY(to);

        /// <summary>Animates <c>scale</c> X.</summary>
        /// <param name="from">Start.</param>
        /// <param name="to">End.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder ScaleX(float from, float to) => Channel(StyleChannels.ScaleXIndex, from, to);

        /// <summary>Animates <c>scale</c> X from its current value.</summary>
        /// <param name="to">End.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder ScaleX(float to) => ChannelTo(StyleChannels.ScaleXIndex, to);

        /// <summary>Animates <c>scale</c> Y.</summary>
        /// <param name="from">Start.</param>
        /// <param name="to">End.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder ScaleY(float from, float to) => Channel(StyleChannels.ScaleYIndex, from, to);

        /// <summary>Animates <c>scale</c> Y from its current value.</summary>
        /// <param name="to">End.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder ScaleY(float to) => ChannelTo(StyleChannels.ScaleYIndex, to);

        /// <summary>Animates <c>rotate</c> in degrees.</summary>
        /// <param name="from">Start angle.</param>
        /// <param name="to">End angle.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Rotate(float from, float to) => Channel(StyleChannels.RotateIndex, from, to);

        /// <summary>Animates <c>rotate</c> in degrees from its current value.</summary>
        /// <param name="to">End angle.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Rotate(float to) => ChannelTo(StyleChannels.RotateIndex, to);

        /// <summary>Animates any value: <paramref name="apply"/> gets the eased value every step and the final value at the end.</summary>
        /// <param name="from">Start value.</param>
        /// <param name="to">End value.</param>
        /// <param name="apply">Receives the value. Keep it allocation-free for allocation-free motion.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Custom(float from, float to, Action<float> apply)
        {
            if (apply == null)
            {
                throw new ArgumentNullException(nameof(apply), GlintErrors.Format("GL0130", "Custom needs an apply callback."));
            }

            Editable().AddCustom(from, to, apply);
            _motion!.Prime();
            return this;
        }

        /// <summary>Sets the timing function. Defaults to <see cref="BrunoCPF.Glint.Ease.Out"/>.</summary>
        /// <param name="easing">The easing; a <see cref="CubicBezier"/> converts implicitly.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Ease(Easing easing)
        {
            Editable().Ease = easing;
            _motion!.Prime();
            return this;
        }

        /// <summary>Sets the duration in seconds.</summary>
        /// <param name="seconds">Duration, zero or more.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Duration(float seconds)
        {
            Editable().Duration = GlintClock.CheckTime(seconds, nameof(seconds));
            _motion!.Prime();
            return this;
        }

        /// <summary>
        /// Waits <paramref name="seconds"/> before starting. Delays are kept under reduced motion. A negative delay starts
        /// the motion that many seconds in with no wait, as a negative CSS <c>animation-delay</c> does; use it to start
        /// loops at different phases.
        /// </summary>
        /// <param name="seconds">Delay in seconds; negative starts partway through.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Delay(float seconds)
        {
            Editable().Delay = GlintClock.CheckDelay(seconds, nameof(seconds));
            _motion!.Prime();
            return this;
        }

        /// <summary>Plays <paramref name="count"/> times in total; negative (the default) loops forever.</summary>
        /// <param name="count">Total plays, or negative for infinite.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Loop(int count = -1)
        {
            if (count == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count), GlintErrors.Format("GL0106", "Loop count must be positive, or negative for infinite."));
            }

            Editable().Iterations = count < 0 ? float.PositiveInfinity : count;
            _motion!.Prime();
            return this;
        }

        /// <summary>Plays every other iteration backwards (a yoyo), as CSS <c>animation-direction: alternate</c>.</summary>
        /// <returns>This builder.</returns>
        public MotionBuilder Alternate() => Direction(PlaybackDirection.Alternate);

        /// <summary>Sets the playback direction.</summary>
        /// <param name="direction">The direction.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Direction(PlaybackDirection direction)
        {
            Editable().Direction = direction;
            _motion!.Prime();
            return this;
        }

        /// <summary>Sets the fill mode. Defaults to <see cref="BrunoCPF.Glint.Fill.None"/> (FadeOut uses Forwards).</summary>
        /// <param name="fill">The fill mode.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Fill(Fill fill)
        {
            Editable().Fill = fill;
            _motion!.Prime();
            return this;
        }

        /// <summary>Sets what this motion does under reduced motion. Defaults to <see cref="BrunoCPF.Glint.Reduced.Instant"/>.</summary>
        /// <param name="reduced">The behaviour.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder Reduced(Reduced reduced)
        {
            Editable().Reduced = reduced;
            _motion!.Prime();
            return this;
        }

        /// <summary>Sets the playback rate; see <see cref="MotionHandle.TimeScale"/>. Unlike the other options it can also be
        /// changed later, through the handle, without restarting the motion.</summary>
        /// <param name="rate">Rate, zero or more; 1 is normal speed.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder TimeScale(float rate)
        {
            MotionHandle handle = Handle;
            handle.TimeScale = rate;
            return this;
        }

        /// <summary>Runs the motion in <paramref name="group"/>, moving it to the group's clock if needed.</summary>
        /// <param name="group">The group.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder In(GlintGroup group)
        {
            if (group == null)
            {
                throw new ArgumentNullException(nameof(group), GlintErrors.Format("GL0160", "In needs a group."));
            }

            TweenMotion motion = Editable();
            group.Clock.Adopt(motion);
            motion.Group = group;
            _motion!.Prime();
            return this;
        }

        /// <summary>Runs <paramref name="callback"/> when the motion completes (not when it is cancelled).</summary>
        /// <param name="callback">The callback.</param>
        /// <returns>This builder.</returns>
        public MotionBuilder OnComplete(Action callback)
        {
            TweenMotion motion = Editable();
            motion.Completed += callback;
            _motion!.Prime();
            return this;
        }

        /// <summary>Cancels the motion; see <see cref="MotionHandle.Cancel"/>.</summary>
        public void Cancel() => Handle.Cancel();

        /// <summary>Completes the motion now; see <see cref="MotionHandle.Complete"/>.</summary>
        public void Complete() => Handle.Complete();

        /// <summary>Lets <c>await</c> wait for the motion.</summary>
        /// <returns>The awaiter.</returns>
        public MotionAwaiter GetAwaiter() => Handle.GetAwaiter();

        /// <summary>Describes the motion.</summary>
        /// <returns>One line.</returns>
        public override string ToString() => Handle.ToString();

        private MotionBuilder Channel(int index, float from, float to)
        {
            Styled().SetChannel(index, from, to);
            _motion!.Prime();
            return this;
        }

        private MotionBuilder ChannelTo(int index, float to)
        {
            Styled().SetChannelTo(index, to);
            _motion!.Prime();
            return this;
        }

        private TweenMotion Editable()
        {
            TweenMotion? motion = _motion;
            if (motion == null || motion.Version != _version || motion.State != MotionState.Pending || motion.Begun)
            {
                throw new InvalidOperationException(GlintErrors.Format("GL0103", "This motion has already started or finished; configure it in the statement that creates it."));
            }

            return motion;
        }

        private TweenMotion Styled()
        {
            TweenMotion motion = Editable();
            if (motion.Target == null)
            {
                throw new InvalidOperationException(GlintErrors.Format("GL0104", "Style channels need an element; use element.Animate(...) instead of GlintMotion.Tween(...)."));
            }

            return motion;
        }

        internal MotionBuilder OpacityFromInlineOrZero(float to)
        {
            Styled().SetOpacityFromInlineOrZero(to);
            _motion!.Prime();
            return this;
        }
    }
}

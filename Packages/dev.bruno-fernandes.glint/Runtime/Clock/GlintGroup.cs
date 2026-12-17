using System;

namespace BrunoCPF.Glint
{
    /// <summary>A named set of motions on one clock that can be paused or slowed without touching the others. Get one with <see cref="GlintClock.Group"/>.</summary>
    public sealed class GlintGroup
    {
        private float _timeScale = 1f;

        internal GlintGroup(GlintClock clock, string name)
        {
            Clock = clock;
            Name = name;
        }

        /// <summary>The group's name.</summary>
        public string Name { get; }

        /// <summary>The clock the group belongs to.</summary>
        public GlintClock Clock { get; }

        /// <summary>While true, motions in the group do not advance. The clock's <see cref="GlintClock.Time"/> still does.</summary>
        public bool Paused { get; set; }

        /// <summary>Multiplies the step delta for motions in the group. Defaults to 1.</summary>
        public float TimeScale
        {
            get => _timeScale;
            set
            {
                if (!(value >= 0f) || float.IsInfinity(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value), GlintErrors.Format("GL0161", "TimeScale must be finite and zero or more."));
                }

                _timeScale = value;
            }
        }

        /// <summary>Motions in the group that have not finished.</summary>
        public int ActiveCount => Clock.CountIn(this);

        /// <summary>Cancels every motion in the group.</summary>
        public void CancelAll() => Clock.CancelIn(this);
    }
}

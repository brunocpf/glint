namespace BrunoCPF.Glint
{
    /// <summary>Which way each iteration plays, as CSS <c>animation-direction</c>.</summary>
    public enum PlaybackDirection
    {
        /// <summary>Every iteration plays forwards.</summary>
        Normal,

        /// <summary>Every iteration plays backwards.</summary>
        Reverse,

        /// <summary>Forwards, then backwards, alternating (a yoyo).</summary>
        Alternate,

        /// <summary>Backwards, then forwards, alternating.</summary>
        AlternateReverse,
    }
}

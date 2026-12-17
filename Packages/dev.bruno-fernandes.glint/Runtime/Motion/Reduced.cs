namespace BrunoCPF.Glint
{
    /// <summary>What a motion does while its clock's <see cref="GlintClock.ReducedMotion"/> is on.</summary>
    public enum Reduced
    {
        /// <summary>Jumps to its end state once its delay has passed. The default for movement.</summary>
        Instant,

        /// <summary>Plays normally: motion the design keeps, such as a plain fade.</summary>
        Keep,
    }
}

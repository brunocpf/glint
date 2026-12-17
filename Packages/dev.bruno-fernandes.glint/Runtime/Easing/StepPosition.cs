namespace BrunoCPF.Glint
{
    /// <summary>Where the jumps of a <see cref="Steps"/> easing fall, as the CSS <c>steps()</c> step position.</summary>
    public enum StepPosition
    {
        /// <summary>The first jump happens at the start (CSS <c>jump-start</c>).</summary>
        JumpStart,

        /// <summary>The last jump happens at the end (CSS <c>jump-end</c>, the default).</summary>
        JumpEnd,

        /// <summary>No jump at either end; the steps hold 0 and 1 for a step each (CSS <c>jump-none</c>).</summary>
        JumpNone,

        /// <summary>Jumps at both ends (CSS <c>jump-both</c>).</summary>
        JumpBoth,

        /// <summary>Alias of <see cref="JumpStart"/> (CSS <c>start</c>).</summary>
        Start = JumpStart,

        /// <summary>Alias of <see cref="JumpEnd"/> (CSS <c>end</c>).</summary>
        End = JumpEnd,
    }
}

namespace BrunoCPF.Glint
{
    /// <summary>What a motion shows outside its active time, as CSS <c>animation-fill-mode</c>.</summary>
    public enum Fill
    {
        /// <summary>Nothing: during the delay the element shows its own style, and at the end the inline style the motion wrote is cleared.</summary>
        None,

        /// <summary>Keeps the final frame's values as inline style after the end.</summary>
        Forwards,

        /// <summary>Shows the first frame during the delay.</summary>
        Backwards,

        /// <summary>Both <see cref="Backwards"/> and <see cref="Forwards"/>.</summary>
        Both,
    }
}

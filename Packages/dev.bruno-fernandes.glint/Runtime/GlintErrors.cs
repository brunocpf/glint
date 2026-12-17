namespace BrunoCPF.Glint
{
    /// <summary>Builds coded error messages; codes are listed in Documentation~/errors.md.</summary>
    internal static class GlintErrors
    {
        internal static string Format(string code, string message) =>
            code + ": " + message + " See Documentation~/errors.md#" + code.ToLowerInvariant() + ".";
    }
}

#if I2LOC_PRESENT
using I2.Loc;
#endif

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Optional translation of the texts the package UI builds from data (quest and objective titles, reward names,
    /// formats, headers). With I2 Localization installed the text is looked up as a term and replaced by its
    /// translation; an unknown term, or no I2, leaves the text as it is. Static labels of the prefabs are translated
    /// with I2's own <c>Localize</c> component on a prefab variant.
    /// </summary>
    public static class ProgressionText
    {
        /// <summary>
        /// Set by the game when the package cannot reach its localization (I2 installed under Assets has no assembly
        /// definition): returns the translation of a term, or null / empty to keep the text.
        /// </summary>
        public static System.Func<string, string> Translator { get; set; }

        /// <summary>Returns the translation of <paramref name="text"/> (used as the I2 term), or the text itself.</summary>
        public static string Localize(string text)
        {
            if (Translator != null && !string.IsNullOrEmpty(text))
            {
                string custom = Translator(text);
                if (!string.IsNullOrEmpty(custom))
                    return custom;
            }
#if I2LOC_PRESENT
            if (!string.IsNullOrEmpty(text))
            {
                string translation = LocalizationManager.GetTranslation(text);
                if (!string.IsNullOrEmpty(translation))
                    return translation;
            }
#endif
            return text;
        }

        /// <summary>Translates <paramref name="format"/> then fills it with <paramref name="args"/>.</summary>
        public static string Format(string format, params object[] args)
        {
            return string.Format(Localize(format), args);
        }
    }
}

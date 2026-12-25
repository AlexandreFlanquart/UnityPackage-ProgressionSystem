using MyUnityPackage.Toolkit;

namespace MyUnityPackage.ProgressionSystem
{
    /// <summary>
    /// Optional translation of the texts the package UI builds from data (quest and objective titles, reward names,
    /// formats, headers). The text is looked up as a term through the <see cref="ToolkitLocalization"/> set by the game;
    /// an unknown term, or no translator, leaves the text as it is. Static labels of the prefabs are translated by the
    /// localization component of the game (e.g. I2's <c>Localize</c>), on the prefab copied in the project.
    /// </summary>
    public static class ProgressionText
    {
        /// <summary>
        /// Optional translator of this package only, asked before <see cref="ToolkitLocalization.Translator"/>: returns
        /// the translation of a term, or null / empty when it is unknown.
        /// </summary>
        public static System.Func<string, string> Translator { get; set; }

        /// <summary>Returns the translation of <paramref name="text"/> (used as the term), or the text itself.</summary>
        public static string Localize(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            string translation = Translator?.Invoke(text);
            if (string.IsNullOrEmpty(translation))
                translation = ToolkitLocalization.Translate(text);
            return string.IsNullOrEmpty(translation) ? text : translation;
        }

        /// <summary>Translates <paramref name="format"/> then fills it with <paramref name="args"/>.</summary>
        public static string Format(string format, params object[] args)
        {
            return string.Format(Localize(format), args);
        }
    }
}

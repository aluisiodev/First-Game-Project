using System;
using Unity.Localization;
using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// The only place where the game asks for a text. The texts live in the tables of Assets/AIBox/Localization
    /// (Window > Localization > Resource Tables), one column per language. A key is "Table/entry", for example "Menu/new_game".
    /// Keeps no state of its own: the current language belongs to Unity's LocalizationSettings.
    /// </summary>
    public static class Loc
    {
        /// <summary>PlayerPrefs key with the language the player chose. Empty: follows Windows.</summary>
        public const string ChoiceKey = "AIBox.Language";

        /// <summary>Code of the current language ("en" or "pt").</summary>
        public static string Language
        {
            get
            {
                var locale = Current;
                return locale != null ? locale.Code : "en";
            }
        }

        /// <summary>Name of the current language, written in the language itself ("English", "Português").</summary>
        public static string LanguageName
        {
            get
            {
                var locale = Current;
                return locale != null ? locale.LocaleName : "English";
            }
        }

        /// <summary>
        /// Unity only asks the startup selectors for the language when the first text is requested; before that,
        /// SelectedLocale answers with the project language (English). So the initialization is requested here, before reading.
        /// With direct references and synchronous loading the language is already chosen when the call returns.
        /// </summary>
        static Locale Current
        {
            get
            {
                if (!LocalizationSettings.HasSettings) return null;
                if (Application.isPlaying && !LocalizationSettings.Instance.IsInitialized) LocalizationSettings.InitializeAsync();
                return LocalizationSettings.SelectedLocale ?? LocalizationSettings.Instance.ProjectLocale;
            }
        }

        /// <summary>The language changed: whoever is on screen writes its texts again.</summary>
        public static event Action<Locale> LanguageChanged
        {
            add => LocalizationSettings.SelectedLocaleChanged += value;
            remove => LocalizationSettings.SelectedLocaleChanged -= value;
        }

        /// <summary>
        /// Text of the key in the current language. Without a translation it comes in English (fallback);
        /// with a key that does not exist, the key itself shows up on the screen.
        /// Never touches braces: JavaScript code goes through here untouched.
        /// </summary>
        public static string T(string key)
        {
            int slash = key.IndexOf('/');
            if (slash <= 0 || !LocalizationSettings.HasSettings) return key;
            string text = LocalizationSettings.ResourceDatabase.GetLocalizedString(key.Substring(0, slash), key.Substring(slash + 1), Current);
            return string.IsNullOrEmpty(text) ? key : text;
        }

        /// <summary>Same as T(key), filling in {0}, {1}... with the values.</summary>
        public static string T(string key, params object[] args) => string.Format(T(key), args);

        /// <summary>The player chose a language (start screen). The choice is kept for the next time the game opens.</summary>
        public static void SetLanguage(string code)
        {
            if (!LocalizationSettings.HasSettings) return;
            var locale = LocalizationSettings.Instance.GetLocale(code);
            if (locale == null) return;
            LocalizationSettings.SelectedLocale = locale;
            PlayerPrefs.SetString(ChoiceKey, code);
            PlayerPrefs.Save();
        }

        /// <summary>Goes to the next (+1) or previous (-1) language of the list, wrapping around.</summary>
        public static void StepLanguage(int step)
        {
            if (!LocalizationSettings.HasSettings) return;
            var locales = LocalizationSettings.Instance.AvailableLocales;
            if (locales.Count == 0) return;
            int i = 0;
            for (int n = 0; n < locales.Count; n++) if (locales[n].Code == Language) i = n;
            SetLanguage(locales[((i + step) % locales.Count + locales.Count) % locales.Count].Code);
        }
    }
}

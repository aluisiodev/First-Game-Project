using System;
using Unity.Localization;
using UnityEngine;

namespace AIBox
{
    /// <summary>
    /// At startup, answers with the language the player chose on the start screen, if there is one.
    /// It takes the place of Unity's Player Pref selector, which saves every change of language: in the editor, leaving
    /// Play mode also counts as a change (back to English) and erased the player's choice. Here only Loc.SetLanguage saves.
    /// </summary>
    [Serializable]
    public class ChosenLanguageSelector : IStartupLocaleSelector
    {
        public Locale GetStartupLocale(LocalizationSettings settings)
        {
            string code = PlayerPrefs.GetString(Loc.ChoiceKey, "");
            return code == "" ? null : settings.GetLocale(code);
        }
    }
}

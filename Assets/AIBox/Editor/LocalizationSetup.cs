using System;
using System.IO;
using Unity.Localization;
using Unity.Localization.Editor;
using Unity.Localization.Providers;
using UnityEditor;
using UnityEngine;

namespace AIBox.EditorTools
{
    /// <summary>
    /// Creates the localization settings, the two languages and the text tables, and brings batches of texts into them.
    /// The tables are the source of the texts: edit them in Window > Localization > Resource Tables. Running this again never erases a text.
    /// </summary>
    public static class LocalizationSetup
    {
        public const string Folder = "Assets/AIBox/Localization";
        const string SettingsPath = Folder + "/LocalizationSettings.asset";
        public static readonly string[] Tables = { "Menu", "House", "Story", "Lume", "Notebook", "Sites", "Work", "Pictures" };

        [MenuItem("AI-Box/Localization/Create settings and tables")]
        public static void Create()
        {
            CreateSettings();
            CreateTables();
            Save(LocalizationEditorSettings.ActiveSettings);
            Debug.Log("[AI-Box] localization ready in " + Folder);
        }

        /// <summary>Edit > Project Settings > Localization: languages, fallback, who decides the language at startup and how the tables load.</summary>
        public static void CreateSettings()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/AIBox", "Localization");
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }
            LocalizationEditorSettings.ActiveSettings = settings;

            if (settings.GetLocale("en") == null) settings.AddLocale(new Locale("en", "English"));
            if (settings.GetLocale("pt") == null) settings.AddLocale(new Locale("pt", "Português"));
            settings.GetLocale("pt").FallbackCode = "en";
            settings.ProjectLocale = settings.GetLocale("en");

            // First answer wins: tests (-language=pt), what the player chose, the language of Windows. None: Project Locale (English).
            settings.StartupSelectors.Clear();
            settings.StartupSelectors.Add(new CommandLineLocaleSelector());
            settings.StartupSelectors.Add(new ChosenLanguageSelector());
            settings.StartupSelectors.Add(new SystemLocaleSelector());

            // Direct references + synchronous: the tables load with the game and the text is there in the first frame.
            var chain = settings.Database.AssetProvider;
            var direct = chain.GetProvider<ReferencedAssetProvider>();
            if (direct == null) { direct = new ReferencedAssetProvider(); chain.InsertProvider(0, direct); }
            settings.SelectedProvider = direct;
            LocalizationSettings.PreferredLoading = LoadingPreference.Synchronous;
            EditorUtility.SetDirty(settings);
        }

        /// <summary>One table per area of the game, each with the English and Portuguese columns.</summary>
        public static void CreateTables()
        {
            foreach (var name in Tables)
                if (LocalizationEditorSettings.GetCollection(name) == null)
                    LocalizationEditorSettings.CreateCollection(Folder, name);
        }

        /// <summary>Erases the language chosen in the menu: the next Play opens in the language of Windows, as on the first time.</summary>
        [MenuItem("AI-Box/Localization/Forget the chosen language")]
        public static void ForgetChoice()
        {
            PlayerPrefs.DeleteKey(Loc.ChoiceKey);
            PlayerPrefs.Save();
            Debug.Log("[AI-Box] the chosen language was forgotten");
        }

        [Serializable] class Batch { public string table; public Line[] lines; }
        [Serializable] class Line { public string key, en, pt; }

        /// <summary>Writes only these files. AssetDatabase.SaveAssets would also rewrite every material left open by the scene.</summary>
        static void Save(params UnityEngine.Object[] assets)
        {
            foreach (var asset in assets)
            {
                EditorUtility.SetDirty(asset);
                AssetDatabase.SaveAssetIfDirty(asset);
            }
        }

        /// <summary>
        /// Adds or updates the texts of a JSON file: {"table":"Menu","lines":[{"key":"back","en":"BACK","pt":"VOLTAR"}]}.
        /// Used to bring many texts at once; the file can be thrown away afterwards.
        /// </summary>
        public static void Import(string path)
        {
            var batch = JsonUtility.FromJson<Batch>(File.ReadAllText(path));
            var collection = LocalizationEditorSettings.GetCollection(batch.table);
            if (collection == null) { Debug.LogError("[AI-Box] no table called " + batch.table); return; }
            var en = collection.GetTable("en");
            var pt = collection.GetTable("pt");
            foreach (var line in batch.lines)
            {
                // Not a Smart String: braces in JavaScript code stay as they are.
                en.AddStringEntry(line.key, line.en, false);
                pt.AddStringEntry(line.key, line.pt, false);
            }
            Save(collection, collection.SharedData, en, pt);
            Debug.Log("[AI-Box] " + batch.lines.Length + " texts in the table " + batch.table);
        }
    }
}

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.Localization;
using Unity.Localization.Editor;
using UnityEditor;
using UnityEngine;

namespace AIBox.EditorTools
{
    /// <summary>
    /// Finds text problems before playing: missing translation, Brazilian details in the English column,
    /// values ({0}) that differ between the languages, keys used in the code that do not exist
    /// and a Windows language that would open the game in the wrong one.
    /// </summary>
    public static class LocalizationCheck
    {
        // Nothing in English may say where the game takes place. Accents are searched separately.
        const string Brazilian = @"\b(brazil\w*|brasil\w*|s[aã]o paulo|osasco|guarulhos|campinas|santos|tiet[eê]|anhangaba[uú]|bras[ií]lia|" +
            @"cpf|cnpj|cep|ltda|pix|anc|lgpd|inss|enem|marmita|farofa|pastel|padaria|choperia|guaran[aá]|coxinha|" +
            @"pombomail|pedido j[aá]|ligadin|marina|diego|rog[eé]rio)\b|r\$|\.br\b|14\.229";
        // Words with an accent that are right in English too.
        static readonly string[] AccentAllowed = { "Português", "Aluísio" };

        [MenuItem("AI-Box/Localization/Check texts")]
        public static void Run()
        {
            var problems = new List<string>();
            problems.AddRange(FindMissing());
            problems.AddRange(FindBrazilianDetails());
            problems.AddRange(FindBrokenArguments());
            problems.AddRange(FindUnknownKeys());
            problems.AddRange(FindWrongStartup());
            int texts = Texts().Count();
            string report = "[AI-Box] text check: " + texts + " texts, " + problems.Count + " problems\n" + string.Join("\n", problems);
            if (problems.Count == 0) Debug.Log(report); else Debug.LogWarning(report);
        }

        class Entry { public string key, en, pt; }

        static IEnumerable<Entry> Texts()
        {
            foreach (var collection in LocalizationEditorSettings.GetCollections())
            {
                var en = collection.GetTable("en");
                var pt = collection.GetTable("pt");
                foreach (var shared in collection.SharedData.Entries)
                {
                    // Pictures are not texts: only entries with a string in some language.
                    var a = en != null ? en.GetEntry(shared.Id) as IStringEntry : null;
                    var b = pt != null ? pt.GetEntry(shared.Id) as IStringEntry : null;
                    if (a == null && b == null && ((en != null && en.GetEntry(shared.Id) != null) || (pt != null && pt.GetEntry(shared.Id) != null))) continue;
                    yield return new Entry { key = collection.TableCollectionName + "/" + shared.Key, en = a?.Value, pt = b?.Value };
                }
            }
        }

        public static IEnumerable<string> FindMissing()
        {
            foreach (var e in Texts())
            {
                if (string.IsNullOrEmpty(e.en)) yield return "missing in English: " + e.key;
                if (string.IsNullOrEmpty(e.pt)) yield return "missing in Portuguese: " + e.key;
            }
        }

        public static IEnumerable<string> FindBrazilianDetails()
        {
            foreach (var e in Texts())
            {
                if (string.IsNullOrEmpty(e.en)) continue;
                string text = e.en;
                foreach (var word in AccentAllowed) text = text.Replace(word, "");
                var m = Regex.Match(text, Brazilian, RegexOptions.IgnoreCase);
                if (!m.Success) m = Regex.Match(text, @"\w*[À-ÖØ-öø-ÿ]\w*");
                if (m.Success) yield return "Brazilian detail or accent in English: " + e.key + " → \"" + m.Value + "\"";
            }
        }

        public static IEnumerable<string> FindBrokenArguments()
        {
            foreach (var e in Texts())
            {
                if (string.IsNullOrEmpty(e.en) || string.IsNullOrEmpty(e.pt)) continue;
                string a = Arguments(e.en), b = Arguments(e.pt);
                if (a != b) yield return "different values in the two languages: " + e.key + " → en " + a + " · pt " + b;
            }
        }

        static string Arguments(string text) =>
            string.Join(" ", Regex.Matches(text, @"\{(\d+)[^{}]*\}").Cast<Match>().Select(m => "{" + m.Groups[1].Value + "}").Distinct().OrderBy(x => x));

        /// <summary>Unity's selector, pretending that Windows is in another language.</summary>
        class PretendSystem : SystemLocaleSelector
        {
            public string culture;
            protected override CultureInfo GetSystemCulture() => new CultureInfo(culture);
        }

        /// <summary>Portuguese Windows (from any country) opens in Portuguese; any other opens in English.</summary>
        public static IEnumerable<string> FindWrongStartup()
        {
            var settings = LocalizationEditorSettings.ActiveSettings;
            if (settings == null) { yield return "no localization settings (AI-Box > Localization > Create settings and tables)"; yield break; }
            foreach (var culture in new[] { "pt-BR", "pt-PT", "en-US", "en-GB", "fr-FR", "es-ES", "ja-JP" })
            {
                var locale = new PretendSystem { culture = culture }.GetStartupLocale(settings) ?? settings.ProjectLocale;
                string expected = culture.StartsWith("pt") ? "pt" : "en";
                if (locale == null || locale.Code != expected)
                    yield return "Windows in " + culture + " opens in " + (locale != null ? locale.Code : "nothing") + " instead of " + expected;
            }
        }

        /// <summary>Every "Table/entry" written in the code has to exist in a table. Tells the file and the line.</summary>
        public static IEnumerable<string> FindUnknownKeys()
        {
            var known = new HashSet<string>(Texts().Select(e => e.key));
            string keys = "\"((?:" + string.Join("|", LocalizationSetup.Tables) + ")/[\\w.]+)\"";
            // The room builder writes keys into the scene (object names, building thoughts), so the editor scripts count too.
            foreach (var file in Directory.GetFiles("Assets/AIBox", "*.cs", SearchOption.AllDirectories))
            {
                var lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                    foreach (Match m in Regex.Matches(lines[i], keys))
                        if (!known.Contains(m.Groups[1].Value))
                            yield return "unknown key: " + m.Groups[1].Value + " (" + file.Replace('\\', '/') + ":" + (i + 1) + ")";
            }
        }
    }
}

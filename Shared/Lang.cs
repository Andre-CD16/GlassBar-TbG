using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace GlassBar.Shared
{
    // Système de traduction de GlassBar-TbG (partagé par l'éditeur et le programme d'arrière-plan).
    //
    // Chaque langue est un fichier texte "Lang_xx.txt" (xx = code de la langue : en, fr, es...) :
    //   - intégré au .exe (dossier Shared/Languages du projet) ;
    //   - ou ajouté dans un dossier "Languages" à côté du .exe : on peut ainsi ajouter ou corriger
    //     une langue sans recompiler.
    // Format d'une ligne : "clé = texte". "#" = commentaire, "\n" = retour à la ligne, {0} = valeur insérée.
    public static class Lang
    {
        // Langue de secours : utilisée si une traduction manque
        public const string DefaultCode = "en";

        // Langue actuellement utilisée
        public static string Code { get; private set; } = DefaultCode;

        private static Dictionary<string, Dictionary<string, string>> allLanguages;
        private static Dictionary<string, string> current;
        private static Dictionary<string, string> fallback;

        // Une langue disponible (affichée dans la liste de choix)
        public class LanguageInfo
        {
            public string Code;
            public string Name;
            public override string ToString() { return Name; }
        }

        // Charge la langue choisie ("" = langue de Windows, ou anglais si elle n'est pas disponible)
        public static void Init(string preferredCode)
        {
            allLanguages = LoadAll();

            string code = (preferredCode ?? "").Trim().ToLowerInvariant();
            if (code.Length == 0 || !allLanguages.ContainsKey(code)) code = WindowsLanguage();
            if (!allLanguages.ContainsKey(code)) code = DefaultCode;

            Code = code;
            if (!allLanguages.TryGetValue(code, out current)) current = new Dictionary<string, string>();
            if (!allLanguages.TryGetValue(DefaultCode, out fallback)) fallback = new Dictionary<string, string>();
        }

        // Code de la langue de Windows (ex. "fr")
        public static string WindowsLanguage()
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        }

        // Renvoie le texte traduit d'une clé
        public static string T(string key)
        {
            if (current == null) Init("");
            string value;
            if (current.TryGetValue(key, out value)) return value;
            if (fallback.TryGetValue(key, out value)) return value;
            return key; // Clé inconnue : on l'affiche telle quelle pour repérer l'oubli
        }

        // Renvoie le texte traduit en y insérant des valeurs ({0}, {1}...)
        public static string T(string key, params object[] args)
        {
            try { return string.Format(T(key), args); }
            catch (FormatException) { return T(key); }
        }

        // Liste des langues disponibles, triée par nom
        public static List<LanguageInfo> Available()
        {
            if (allLanguages == null) Init("");
            return allLanguages
                .Select(kv => new LanguageInfo
                {
                    Code = kv.Key,
                    Name = kv.Value.ContainsKey("@name") ? kv.Value["@name"] : kv.Key
                })
                .OrderBy(l => l.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        // ---------- Chargement des fichiers de langue ----------

        private static Dictionary<string, Dictionary<string, string>> LoadAll()
        {
            var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

            // 1) Langues intégrées au .exe
            Assembly assembly = Assembly.GetExecutingAssembly();
            foreach (string resource in assembly.GetManifestResourceNames())
            {
                string code = CodeFromFileName(resource);
                if (code == null) continue;
                using (Stream stream = assembly.GetManifestResourceStream(resource))
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    Merge(result, code, Parse(reader.ReadToEnd()));
                }
            }

            // 2) Langues ajoutées dans le dossier "Languages" à côté du .exe (elles complètent ou remplacent)
            try
            {
                string folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Languages");
                if (Directory.Exists(folder))
                {
                    foreach (string file in Directory.GetFiles(folder, "Lang_*.txt"))
                    {
                        string code = CodeFromFileName(Path.GetFileName(file));
                        if (code != null) Merge(result, code, Parse(File.ReadAllText(file, Encoding.UTF8)));
                    }
                }
            }
            catch
            {
                // Dossier illisible : on garde les langues intégrées
            }

            return result;
        }

        // "....Lang_fr.txt" -> "fr"
        private static string CodeFromFileName(string name)
        {
            int start = name.LastIndexOf("Lang_", StringComparison.OrdinalIgnoreCase);
            if (start < 0 || !name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) return null;
            string code = name.Substring(start + 5, name.Length - start - 5 - 4);
            return code.Length > 0 ? code.ToLowerInvariant() : null;
        }

        private static void Merge(Dictionary<string, Dictionary<string, string>> all, string code, Dictionary<string, string> texts)
        {
            if (!all.ContainsKey(code)) all[code] = new Dictionary<string, string>();
            foreach (var pair in texts) all[code][pair.Key] = pair.Value;
        }

        private static Dictionary<string, string> Parse(string content)
        {
            var texts = new Dictionary<string, string>();
            foreach (string rawLine in content.Split('\n'))
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;

                int equal = line.IndexOf('=');
                if (equal <= 0) continue;

                string key = line.Substring(0, equal).Trim();
                string value = line.Substring(equal + 1).Trim().Replace("\\n", "\n");
                texts[key] = value;
            }
            return texts;
        }
    }
}

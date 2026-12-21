using System;
using System.Diagnostics;
using System.IO;

namespace client.Classes
{
    // Au premier lancement de GlassBar-TbG, importe automatiquement les groupes
    // créés avec la version d'origine (Taskbar Groups), pour ne pas avoir à tout refaire.
    static class Migration
    {
        // Vrai si des groupes viennent d'être importés (l'éditeur recrée alors leurs raccourcis)
        public static bool GroupsImported = false;

        // Dossier de données de la version d'origine
        private static readonly string OldRelativePath = Path.Combine("Jack Schierbeck", "taskbar-groups");

        public static void ImportFromTaskbarGroups()
        {
            try
            {
                // Mode portable : les données sont à côté du .exe, il n'y a rien à importer
                if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Settings.xml"))) return;

                string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string oldConfig = Path.Combine(roaming, OldRelativePath, "config");
                string newConfig = Path.Combine(roaming, AppInfo.Name, "config");

                // Rien à importer, ou déjà fait
                if (!Directory.Exists(oldConfig)) return;
                if (Directory.Exists(newConfig) && Directory.GetDirectories(newConfig).Length > 0) return;

                // On arrête l'ancien programme d'arrière-plan pour libérer les fichiers
                foreach (Process old in Process.GetProcessesByName("Taskbar Groups Background"))
                {
                    try { old.Kill(); old.WaitForExit(3000); } catch { }
                }

                CopyDirectory(oldConfig, newConfig);
                GroupsImported = true;
            }
            catch
            {
                // En cas d'échec, l'utilisateur pourra toujours recréer ses groupes à la main
            }
        }

        // Copie un dossier et tout son contenu (sous-dossiers compris)
        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            }
            foreach (string folder in Directory.GetDirectories(source))
            {
                CopyDirectory(folder, Path.Combine(destination, Path.GetFileName(folder)));
            }
        }
    }
}

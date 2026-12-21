using GlassBar.Shared;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace backgroundClient.Classes
{
    static class Settings
    {
        private static string appDataRelative = AppInfo.Name;
        public static string settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), appDataRelative, "Settings.xml");
        public static string defaultSettingsPath;
        public static Setting settingInfo;

        static Settings()
        {
            defaultSettingsPath = settingsPath;
            if (File.Exists(settingsPath))
            {

            }
            else if (File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Settings.xml")))
            {
                settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Settings.xml");
            }
            else
            {
                Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), appDataRelative));
                settingInfo = new Setting();
                writeXML();
                return;
            }

            System.Xml.Serialization.XmlSerializer reader =
            new System.Xml.Serialization.XmlSerializer(typeof(Setting));
            using (StreamReader file = new StreamReader(settingsPath))
            {
                settingInfo = (Setting)reader.Deserialize(file);
                file.Close();
            }

            if (settingInfo.portableMode == true && !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Settings.xml")))
            {
                settingInfo.portableMode = false;
                writeXML();
            }
            
        }

        public static void writeXML()
        {
            try
            {
                System.Xml.Serialization.XmlSerializer writer =
                new System.Xml.Serialization.XmlSerializer(typeof(Setting));

                using (FileStream file = System.IO.File.Create(settingsPath))
                {
                    writer.Serialize(file, settingInfo);
                    file.Close();
                }
            }catch(IOException)
            {
                DialogResult result = MessageBox.Show(Lang.T("settings.locked", ""), Lang.T("settings.lockedTitle"), MessageBoxButtons.OK);
                Environment.Exit(4);
            }
        }
    }

    [Serializable()]
    public class Setting
    {
        [XmlElement]
        public bool portableMode { get; set; } = false;

        // Langue choisie ("" = langue de Windows)
        [XmlElement]
        public string language { get; set; } = "";

        // Couleur de l'application (logo, boutons, icônes de groupe par défaut)
        [XmlElement]
        public string accentColor { get; set; } = "#8B7CFF";

        // Forme des icônes de groupe par défaut : folder, square, circle ou none
        [XmlElement]
        public string iconShape { get; set; } = "folder";

        // Couleurs personnalisées mises en favoris
        [XmlArray("favoriteColors"), XmlArrayItem("color")]
        public List<string> favoriteColors { get; set; } = new List<string>();

        // Logo importé par l'utilisateur ("" = logo par défaut)
        [XmlElement]
        public string customLogoPath { get; set; } = "";

        // Fermeture automatique d'un groupe ouvert si la souris n'est pas dessus (0 = désactivée)
        [XmlElement]
        public int autoCloseSeconds { get; set; } = 5;
    }
}

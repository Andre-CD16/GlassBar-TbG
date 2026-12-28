using client.User_controls;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Serialization;

namespace client.Classes
{
    public class Category
    {
        public string Name = "";
        public string ColorString = System.Drawing.ColorTranslator.ToHtml(Color.FromArgb(31, 31, 31));
        public bool allowOpenAll = false;
        public List<ProgramShortcut> ShortcutList;
        public int Width; // not used aon
        public double Opacity = 10;
        public String HoverColor;
        public int IconSize = 30;
        public int Separation = 8;

        // Symbole de la bibliothèque d'icônes utilisé pour ce groupe (vide = image importée).
        // Permet de redessiner l'icône quand la couleur ou la forme de l'application change.
        public string IconGlyph;

        Regex specialCharRegex = new Regex("[*'\",_&#^@]");

        private static int[] iconSizes = new int[] {16,32,64,128,256,512};
        private string path;

        public Category(string inputPath)
        {
            path = inputPath;
            // Use application's absolute path; (grabs the .exe)
            // Gets the parent folder of the exe and concats the rest of the path
            string fullPath;

            // Check if path is a full directory or part of a file name
            // Passed from the main shortcut client and the config client


            // This if won't ever be true, because the path passed in is a full path to a folder.
            /*
            if (System.IO.File.Exists(@Paths.path + @"\" + path + @"\ObjectData.xml"))
            {
                fullPath = @Paths.path + @"\" + path + @"\ObjectData.xml";
            }
            else
            {
            */
            fullPath = Path.GetFullPath(Path.Combine(inputPath, "ObjectData.xml"));
            /*
            }
            */

            System.Xml.Serialization.XmlSerializer reader =
                new System.Xml.Serialization.XmlSerializer(typeof(Category));
            using (StreamReader file = new StreamReader(fullPath))
            {
                Category category = (Category)reader.Deserialize(file);
                this.Name = category.Name;
                this.ShortcutList = category.ShortcutList;
                this.Width = category.Width;
                this.ColorString = category.ColorString;
                this.Opacity = category.Opacity;
                this.allowOpenAll = category.allowOpenAll;
                this.HoverColor = category.HoverColor;
                this.IconSize = category.IconSize;
                this.Separation = category.Separation;
                this.IconGlyph = category.IconGlyph;
            }

        }

        public String getPath()
        {
            return path;
        }

        // Recrée le raccourci du groupe dans le dossier Shortcuts (utilisé après l'import depuis Taskbar Groups)
        public void RecreateShortcut()
        {
            string groupPath = Path.Combine(Paths.ConfigPath, this.Name);
            string tempLnk = Path.Combine(groupPath, this.Name + ".lnk");
            string finalLnk = Path.Combine(Paths.ShortcutsPath, Regex.Replace(this.Name, @"(_)+", " ") + ".lnk");

            ShellLink.InstallShortcut(
                Paths.BackgroundApplication,
                AppInfo.AppId + ".menu." + this.Name,
                groupPath + " shortcut",
                groupPath,
                ShortcutIconPath(groupPath),
                tempLnk,
                this.Name
            );

            if (System.IO.File.Exists(finalLnk)) System.IO.File.Delete(finalLnk);
            System.IO.File.Move(tempLnk, finalLnk);
        }

        public Category() // needed for XML serialization
        {

        }

        public void CreateConfig(Image groupImage)
        {
            try
            {
                //string filePath = path + @"\" + this.Name + "Group.exe";
                //
                // Directory and .exe
                //
                path = Path.Combine(Paths.ConfigPath, this.Name);
                System.IO.Directory.CreateDirectory(@path);

                //System.IO.File.Copy(@"config\config.exe", @filePath);


                writeXML();

                //
                // Create .ico
                //

                Image img = ImageFunctions.ResizeImage(groupImage, 256, 256); // Resize img if too big
                img.Save(Path.Combine(path, "GroupImage.png"));

                if (GetMimeType(groupImage).ToString() == "*.PNG")
                {
                    createMultiIcon(groupImage, Path.Combine(path, "GroupIcon.ico"));
                }
                else
                {
                    using (FileStream fs = new FileStream(Path.Combine(path, "GroupIcon.ico"), FileMode.Create))
                    {
                        ImageFunctions.IconFromImage(img).Save(fs);
                        fs.Close();
                    }
                }


                // Through shellLink.cs class, pass through into the function information on how to construct the icon
                // Needed due to needing to set a unique AppUserModelID so the shortcut applications don't stack on the taskbar with the main application
                // Tricks Windows to think they are from different applications even though they are from the same .exe
                // v1.0.2 : copie de l'icône sous un nom nouveau, pour que Windows ne réutilise pas son ancienne image en cache
                string shortcutIcon = WriteShortcutIcon(path);

                ShellLink.InstallShortcut(
                    Paths.BackgroundApplication,
                    AppInfo.AppId + ".menu." + this.Name,
                    path + " shortcut",
                    path,
                    shortcutIcon,
                    Path.Combine(path, this.Name + ".lnk"),
                    this.Name
                );


                // Build the icon cache
                cacheIcons();

                System.IO.File.Move(Path.Combine(path, this.Name + ".lnk"),
                    Path.Combine(Paths.ShortcutsPath, Regex.Replace(this.Name, @"(_)+", " ") + ".lnk")); // Move .lnk to correct directory

                // v1.0.2 : les copies déjà posées (bureau, barre des tâches, menu Démarrer) prennent la nouvelle icône
                RefreshShortcuts(shortcutIcon);
                ShellLink.RefreshIconCache();
            }
            catch { }
            finally
            {

                closeBackgroundApp();


                Process backgroundProcess = new Process();
                backgroundProcess.StartInfo.FileName = Paths.BackgroundApplication;
                backgroundProcess.Start();
                

                Process p = new Process();
                p.StartInfo.FileName = Paths.BackgroundApplication;
                p.StartInfo.Arguments = this.Name + " setGroupContextMenu";
                p.Start();
                
            }
        }


        private void writeXML()
        {
            //
            // XML config
            //
            System.Xml.Serialization.XmlSerializer writer =
                new System.Xml.Serialization.XmlSerializer(typeof(Category));

            using (FileStream file = System.IO.File.Create(Path.Combine(@path, "ObjectData.xml")))
            {
                writer.Serialize(file, this);
                file.Close();
            }
        }

        // Remplace l'image et l'icône (.ico) du groupe, sans toucher au reste de sa configuration
        public void UpdateGroupIcon(Image groupImage)
        {
            string groupPath = Path.Combine(Paths.ConfigPath, this.Name);
            using (Image img = ImageFunctions.ResizeImage(groupImage, 256, 256))
            {
                img.Save(Path.Combine(groupPath, "GroupImage.png"));
            }
            createMultiIcon(groupImage, Path.Combine(groupPath, "GroupIcon.ico"));

            // v1.0.2 : nouvelle icône sous un nouveau nom, puis mise à jour de tous les raccourcis du groupe
            RefreshShortcuts(WriteShortcutIcon(groupPath));
        }

        // ---------- v1.0.2 : icône des raccourcis ----------
        // Windows garde en cache l'image d'une icône d'après son chemin. Si on réécrit GroupIcon.ico au même endroit,
        // les raccourcis continuent d'afficher l'ancienne image. Les raccourcis pointent donc vers une copie
        // datée (GroupIcon_20261228193000123.ico) : chaque changement = nouveau chemin = Windows relit l'image.
        // GroupIcon.ico reste écrit tel quel, car le programme d'arrière-plan le lit directement.
        private const string ShortcutIconPrefix = "GroupIcon_";

        // Icône actuelle des raccourcis du groupe (la copie la plus récente, sinon GroupIcon.ico)
        public static string ShortcutIconPath(string groupPath)
        {
            try
            {
                string latest = Directory.GetFiles(groupPath, ShortcutIconPrefix + "*.ico")
                    .OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal)
                    .FirstOrDefault();
                if (latest != null) return latest;
            }
            catch { }
            return Path.Combine(groupPath, "GroupIcon.ico");
        }

        // Crée une nouvelle copie datée de GroupIcon.ico et garde seulement les 3 plus récentes
        // (une ancienne copie peut encore servir à un raccourci rangé ailleurs, qu'on n'a pas trouvé)
        private static string WriteShortcutIcon(string groupPath)
        {
            string source = Path.Combine(groupPath, "GroupIcon.ico");
            string target = Path.Combine(groupPath, ShortcutIconPrefix + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".ico");
            System.IO.File.Copy(source, target, true);

            try
            {
                foreach (string old in Directory.GetFiles(groupPath, ShortcutIconPrefix + "*.ico")
                    .OrderByDescending(f => Path.GetFileName(f), StringComparer.Ordinal).Skip(3))
                {
                    try { System.IO.File.Delete(old); } catch { }
                }
            }
            catch { }
            return target;
        }

        // Met la nouvelle icône sur tous les raccourcis de ce groupe : dossier Shortcuts, bureau,
        // barre des tâches (épinglés) et menu Démarrer, puis demande à Windows de rafraîchir l'affichage
        public void RefreshShortcuts(string iconPath)
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var places = new List<Tuple<string, SearchOption>>
            {
                Tuple.Create(Paths.ShortcutsPath, SearchOption.TopDirectoryOnly),
                Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), SearchOption.TopDirectoryOnly),
                Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), SearchOption.TopDirectoryOnly),
                Tuple.Create(Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"), SearchOption.TopDirectoryOnly),
                Tuple.Create(Path.Combine(appData, @"Microsoft\Internet Explorer\Quick Launch"), SearchOption.TopDirectoryOnly),
                Tuple.Create(Environment.GetFolderPath(Environment.SpecialFolder.Programs), SearchOption.AllDirectories)
            };

            foreach (var place in places)
            {
                try
                {
                    if (string.IsNullOrEmpty(place.Item1) || !Directory.Exists(place.Item1)) continue;
                    foreach (string lnk in Directory.GetFiles(place.Item1, "*.lnk", place.Item2))
                        ShellLink.RefreshGroupIcon(lnk, Paths.BackgroundApplication, this.Name, iconPath);
                }
                catch { } // dossier inaccessible : on passe au suivant
            }

            ReplaceDesktopShortcut();
            ShellLink.NotifyIconsChanged();
        }

        // v1.0.2 : le bureau garde l'ancienne image de l'icône même quand le raccourci est modifié.
        // Solution : si le raccourci du groupe est sur le bureau, on le supprime et on le recopie depuis
        // le dossier Shortcuts (qui a déjà la nouvelle icône), comme le ferait l'utilisateur à la main.
        public void ReplaceDesktopShortcut()
        {
            try
            {
                string source = Path.Combine(Paths.ShortcutsPath, Regex.Replace(this.Name, @"(_)+", " ") + ".lnk");
                if (!System.IO.File.Exists(source)) return;

                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string target = Path.Combine(desktop, Path.GetFileName(source));
                if (!System.IO.File.Exists(target) || !IsGlassBarShortcut(target)) return;

                System.IO.File.Delete(target);
                ShellLink.NotifyDeleted(target);
                System.IO.File.Copy(source, target, true);
                ShellLink.NotifyCreated(target);
            }
            catch { } // fichier verrouillé ou bureau inaccessible : on laisse tel quel
        }

        // Vérifie qu'un raccourci du bureau est bien un raccourci de groupe GlassBar
        // (et pas, par exemple, un autre raccourci qui porterait par hasard le même nom)
        private bool IsGlassBarShortcut(string lnkPath)
        {
            try
            {
                var shell = new IWshRuntimeLibrary.WshShell();
                var link = (IWshRuntimeLibrary.IWshShortcut)shell.CreateShortcut(lnkPath);
                bool sameExe = string.Equals(Path.GetFileName(link.TargetPath), Path.GetFileName(Paths.BackgroundApplication), StringComparison.OrdinalIgnoreCase);
                bool sameGroup = string.Equals((link.Arguments ?? "").Trim(), this.Name, StringComparison.Ordinal);
                bool iconInGroup = (link.IconLocation ?? "").IndexOf(Path.Combine(Paths.ConfigPath, this.Name), StringComparison.OrdinalIgnoreCase) >= 0;
                return (sameExe && sameGroup) || iconInGroup;
            }
            catch { return false; }
        }

        private static void createMultiIcon(Image iconImage, string filePath)
        {


            var diffList = from number in iconSizes
                select new
                    {
                        number,
                        difference = Math.Abs(number - iconImage.Height)
                    };
            var nearestSize = (from diffItem in diffList
                          orderby diffItem.difference
                          select diffItem).First().number;

            List<Bitmap> iconList = new List<Bitmap>();

            while (nearestSize != 16)
            {
                iconList.Add(ImageFunctions.ResizeImage(iconImage, nearestSize, nearestSize));
                nearestSize = (int)Math.Round((decimal) nearestSize / 2);
            }

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                IconFactory.SavePngsAsIcon(iconList.ToArray(), stream);
            }
        }

        public Bitmap LoadIconImage() // Needed to access img without occupying read/write
        {
            string path = Path.Combine(Paths.ConfigPath, Name, "GroupImage.png");

            using (MemoryStream ms = new MemoryStream(System.IO.File.ReadAllBytes(path)))
                return new Bitmap(ms);
        }

        // Goal is to create a folder with icons of the programs pre-cached and ready to be read
        // Avoids having the icons need to be rebuilt everytime which takes time and resources
        public void cacheIcons()
        {

            // Defines the paths for the icons folder
            string path = Path.Combine(Paths.ConfigPath, this.Name);
            string iconPath = Path.Combine(path, "Icons");

            // Check and delete current icons folder to completely rebuild the icon cache
            // Only done on re-edits of the group and isn't done usually
            if (Directory.Exists(iconPath))
            {
                Directory.Delete(iconPath, true);
            }

            // Creates the icons folder inside of existing config folder for the group
            Directory.CreateDirectory(iconPath);

            // Loops through each shortcut added by the user and gets the icon
            // Writes the icon to the new folder in a .jpg format
            // Namign scheme for the files are done through Path.GetFileNameWithoutExtension()

            for(int i=0; i< ShortcutList.Count; i++)
            {
                String filePath = ShortcutList[i].FilePath;

                ucProgramShortcut programShortcutControl = Application.OpenForms["frmGroup"].Controls["pnlShortcuts"].Controls[i] as ucProgramShortcut;
                string savePath = Path.Combine(iconPath, generateMD5Hash(filePath + ShortcutList[i].Arguments) + ".png");
                programShortcutControl.logo.Save(savePath);
            }
        }

        // Try to load an iamge from the cache
        // Takes in a programPath (shortcut) and processes it to the proper file name
        public Image loadImageCache(ProgramShortcut shortcutObject)
        {

            String programPath = shortcutObject.FilePath;

            if (System.IO.File.Exists(programPath) || Directory.Exists(programPath) || shortcutObject.isWindowsApp)
            {
                try
                {
                    // Try to construct the path like if it existed
                    // If it does, directly load it into memory and return it
                    // If not then it would throw an exception in which the below code would catch it
                    String cacheImagePath = generateCachePath(shortcutObject);

                    using (MemoryStream ms = new MemoryStream(System.IO.File.ReadAllBytes(cacheImagePath)))
                        return Image.FromStream(ms);
                    
                }
                catch (Exception)
                {
                    // Try to recreate the cache icon image and catch and missing file/icon situations that may arise

                    // Checks if the original file even exists to make sure to not do any extra operations

                    // Same processing as above in cacheIcons()
                    String path = Path.Combine(Paths.ConfigPath, this.Name, "Icons", generateMD5Hash(programPath + shortcutObject.Arguments) +".png");

                    Image finalImage;

                    if (Path.GetExtension(programPath).ToLower() == ".lnk")
                    {
                        finalImage = Forms.frmGroup.handleLnkExt(programPath);
                    }
                    else if (Directory.Exists(programPath))
                    {
                        finalImage = HighResIcon.Get(programPath);
                    } else 
                    {
                        finalImage = HighResIcon.Get(programPath);
                    }


                    // Above all sets finalIamge to the bitmap that was generated from the icons
                    // Save the icon after it has been fetched by previous code
                    finalImage.Save(path);

                    // Return the said image
                    return finalImage;
                }
            }
            else
            {
                return global::client.Properties.Resources.Error;
            }
        }

        public String generateCachePath(ProgramShortcut ps)
        {
            /*
            return @Path.GetDirectoryName(Application.ExecutablePath) +
                        @"\config\" + this.Name + @"\Icons\" + ((shortcutObject.isWindowsApp) ? specialCharRegex.Replace(programPath, string.Empty) :
                        @Path.GetFileNameWithoutExtension(programPath)) + (Directory.Exists(programPath) ? "_FolderObjTSKGRoup.png" : ".png");
            */

            return Path.Combine(Paths.ConfigPath, this.Name, "Icons",
                        generateMD5Hash(ps.FilePath + ps.Arguments) + ".png");
        }

        public static string GetMimeType(Image i)
        {
            var imgguid = i.RawFormat.Guid;
            foreach (ImageCodecInfo codec in ImageCodecInfo.GetImageDecoders())
            {
                if (codec.FormatID == imgguid)
                    return codec.FilenameExtension;
            }
            return "image/unknown";
        }

        public Color calculateHoverColor()
        {
            Color BackColor = ImageFunctions.FromString(ColorString);
            if (BackColor.R * 0.2126 + BackColor.G * 0.7152 + BackColor.B * 0.0722 > 255 / 2)
            {
                // Do prior calculations on darker colors to prevent color values going negative
                int backColorR = BackColor.R - 50 >= 0 ? BackColor.R - 50 : 0;
                int backColorG = BackColor.G - 50 >= 0 ? BackColor.G - 50 : 0;
                int backColorB = BackColor.B - 50 >= 0 ? BackColor.B - 50 : 0;

                //if backcolor is light, set hover color as darker
                return Color.FromArgb(BackColor.A, backColorR, backColorG, backColorB);
            }
            else
            {
                // Do prior calculations on darker colors to prevent color values going over 255
                int backColorR = BackColor.R + 50 <= 255 ? BackColor.R + 50 : 255;
                int backColorG = BackColor.G + 50 <= 255 ? BackColor.G + 50 : 255;
                int backColorB = BackColor.B + 50 <= 255 ? BackColor.B + 50 : 255;

                //light backcolor is light, set hover color as darker
                return Color.FromArgb(BackColor.A, (BackColor.R + 50), (BackColor.G + 50), (BackColor.B + 50));
            }
        }

        private String generateMD5Hash(String s)
        {
            using (System.Security.Cryptography.MD5 md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] inputBytes = System.Text.Encoding.ASCII.GetBytes(s);
                byte[] hashBytes = md5.ComputeHash(inputBytes);


                StringBuilder sb = new System.Text.StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                     sb.Append(hashBytes[i].ToString("X2"));
                }
                return sb.ToString();
            }
        }

        //
        // END OF CLASS
        //

        public static void closeBackgroundApp(string path = "")
        {
            Process[] pname = Process.GetProcessesByName(AppInfo.BackgroundName);
            if (pname.Length != 0)
            {
                Process bkg = pname[0];

                Process p = new Process();
                if (path == "")
                {
                    path = Paths.BackgroundApplication;
                }
                p.StartInfo.FileName = path;
                p.StartInfo.Arguments = "exitApplicationModeReserved";
                p.Start();

                if(!bkg.WaitForExit(2000))
                {
                    bkg.Kill();
                }
            }
            
        }
    }
}

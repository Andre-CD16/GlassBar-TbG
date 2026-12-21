using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace client.Classes
{
    // Récupère l'icône d'un fichier, d'un programme ou d'un dossier en haute définition (jusqu'à 256 px).
    // Remplace Icon.ExtractAssociatedIcon(), qui ne renvoie que du 32 px et rend les icônes floues une fois agrandies.
    public static class HighResIcon
    {
        private const int TargetSize = 256;

        // Extensions qui contiennent elles-mêmes des icônes (on les extrait directement en grande taille)
        private static readonly string[] IconResourceExt = { ".exe", ".dll", ".ico", ".icl" };

        public static Bitmap Get(string path)
        {
            try
            {
                string ext = Path.GetExtension(path).ToLower();

                // 1) Fichiers qui contiennent des icônes : extraction directe en 256 px
                if (Array.IndexOf(IconResourceExt, ext) >= 0 && File.Exists(path))
                {
                    Bitmap direct = ExtractDirect(path, 0, TargetSize);
                    if (direct != null) return direct;
                }

                // 2) Dossiers et autres fichiers : icône "jumbo" (256 px) fournie par l'Explorateur Windows
                Bitmap jumbo = FromSystemImageList(path, SHIL_JUMBO);
                if (jumbo != null)
                {
                    // Certains programmes n'ont qu'une petite icône : Windows la colle alors dans le coin
                    // d'une image 256 px vide. Dans ce cas, on recadre sur l'icône.
                    return CropCornerIcon(jumbo);
                }
            }
            catch
            {
                // En cas de souci, on retombe sur l'ancienne méthode ci-dessous
            }

            // 3) Dernier recours : l'ancienne méthode (32 px)
            using (Icon fallback = Icon.ExtractAssociatedIcon(path))
            {
                return fallback.ToBitmap();
            }
        }

        // ---------- Extraction directe depuis un .exe / .dll / .ico ----------

        private static Bitmap ExtractDirect(string path, int index, int size)
        {
            IntPtr large, small;
            // Le mot bas de nIconSize = taille de la grande icône, le mot haut = taille de la petite
            int hr = SHDefExtractIcon(path, index, 0, out large, out small, (uint)((16 << 16) | size));
            if (small != IntPtr.Zero) DestroyIcon(small);
            if (hr != 0 || large == IntPtr.Zero) return null;
            return HIconToBitmap(large);
        }

        // ---------- Icônes de la liste système de l'Explorateur ----------

        private static Bitmap FromSystemImageList(string path, int listSize)
        {
            SHFILEINFO info = new SHFILEINFO();
            IntPtr res = SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf(info), SHGFI_SYSICONINDEX);
            if (res == IntPtr.Zero) return null;

            Guid iidImageList = new Guid("46EB5926-582E-4017-9FDF-E8998DAA0950");
            IImageList list;
            if (SHGetImageList(listSize, ref iidImageList, out list) != 0 || list == null) return null;

            IntPtr hIcon = IntPtr.Zero;
            list.GetIcon(info.iIcon, ILD_TRANSPARENT | ILD_IMAGE, ref hIcon);
            if (hIcon == IntPtr.Zero) return null;
            return HIconToBitmap(hIcon);
        }

        // Convertit un handle d'icône Windows en Bitmap en gardant la transparence, puis libère le handle
        private static Bitmap HIconToBitmap(IntPtr hIcon)
        {
            try
            {
                using (Icon icon = Icon.FromHandle(hIcon))
                {
                    using (Bitmap tmp = icon.ToBitmap())
                    {
                        return new Bitmap(tmp);
                    }
                }
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        // Vrai si l'image contient une petite icône collée dans le coin haut-gauche d'un grand fond vide
        public static bool IsCornerIcon(Image img)
        {
            Bitmap bmp = img as Bitmap;
            if (bmp == null || bmp.Width < 96) return false;
            int size = VisibleCornerSize(bmp);
            return size > 0 && size <= bmp.Width / 2;
        }

        // Recadre une icône collée dans le coin ; renvoie l'image telle quelle sinon
        private static Bitmap CropCornerIcon(Bitmap bmp)
        {
            if (!IsCornerIcon(bmp)) return bmp;
            int size = VisibleCornerSize(bmp);
            Bitmap cropped = bmp.Clone(new Rectangle(0, 0, size, size), PixelFormat.Format32bppArgb);
            bmp.Dispose();
            return cropped;
        }

        // Taille du carré (depuis le coin haut-gauche) qui contient tous les pixels visibles
        private static int VisibleCornerSize(Bitmap source)
        {
            using (Bitmap bmp = source.Clone(new Rectangle(0, 0, source.Width, source.Height), PixelFormat.Format32bppArgb))
            {
                Rectangle rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
                BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    int stride = data.Stride;
                    byte[] pixels = new byte[stride * bmp.Height];
                    Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);

                    int maxX = -1, maxY = -1;
                    for (int y = 0; y < bmp.Height; y++)
                    {
                        for (int x = 0; x < bmp.Width; x++)
                        {
                            if (pixels[y * stride + x * 4 + 3] != 0)
                            {
                                if (x > maxX) maxX = x;
                                if (y > maxY) maxY = y;
                            }
                        }
                    }
                    return Math.Max(maxX, maxY) + 1;
                }
                finally
                {
                    bmp.UnlockBits(data);
                }
            }
        }

        // ---------- Déclarations des fonctions Windows (API Win32) ----------

        private const uint SHGFI_SYSICONINDEX = 0x4000;
        private const int SHIL_JUMBO = 0x4;      // 256 px
        private const int ILD_TRANSPARENT = 0x1;
        private const int ILD_IMAGE = 0x20;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("shell32.dll", EntryPoint = "#727")]
        private static extern int SHGetImageList(int iImageList, ref Guid riid, out IImageList ppv);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHDefExtractIcon(string pszIconFile, int iIndex, uint uFlags, out IntPtr phiconLarge, out IntPtr phiconSmall, uint nIconSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        // Interface COM IImageList : seules les méthodes jusqu'à GetIcon sont utilisées,
        // mais l'ordre des méthodes précédentes doit être respecté.
        [ComImport]
        [Guid("46EB5926-582E-4017-9FDF-E8998DAA0950")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IImageList
        {
            [PreserveSig] int Add(IntPtr hbmImage, IntPtr hbmMask, ref int pi);
            [PreserveSig] int ReplaceIcon(int i, IntPtr hicon, ref int pi);
            [PreserveSig] int SetOverlayImage(int iImage, int iOverlay);
            [PreserveSig] int Replace(int i, IntPtr hbmImage, IntPtr hbmMask);
            [PreserveSig] int AddMasked(IntPtr hbmImage, int crMask, ref int pi);
            [PreserveSig] int Draw(IntPtr pimldp);
            [PreserveSig] int Remove(int i);
            [PreserveSig] int GetIcon(int i, int flags, ref IntPtr picon);
        }
    }
}

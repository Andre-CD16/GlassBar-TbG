using System;
using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace backgroundClient.Classes
{
    // Effets visuels Windows 10/11 pour la fenêtre du groupe :
    // - détection du thème clair / sombre de Windows
    // - fond flouté "Acrylic" (comme le menu Démarrer)
    // - coins arrondis (Windows 11 uniquement)
    public static class WindowEffects
    {
        // Vrai si Windows est en mode clair.
        // On lit "SystemUsesLightTheme" (barre des tâches, menu Démarrer), car la fenêtre du groupe s'ouvre au-dessus de la barre des tâches.
        public static bool IsLightTheme()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key == null) return false;
                    object value = key.GetValue("SystemUsesLightTheme") ?? key.GetValue("AppsUseLightTheme");
                    return value is int && (int)value == 1;
                }
            }
            catch
            {
                return false; // En cas de doute : mode sombre
            }
        }

        // Couleur de teinte du verre selon le thème
        public static Color ThemeTint(bool light)
        {
            return light ? Color.FromArgb(243, 243, 243) : Color.FromArgb(32, 32, 32);
        }

        // Active le flou Acrylic derrière la fenêtre, teinté avec la couleur donnée.
        // alpha : 0 = verre totalement transparent, 255 = couleur pleine.
        public static void EnableAcrylic(IntPtr hwnd, Color tint, byte alpha)
        {
            AccentPolicy accent = new AccentPolicy();
            accent.AccentState = ACCENT_ENABLE_ACRYLICBLURBEHIND;
            accent.AccentFlags = 0;
            // Format attendu par Windows : AABBGGRR
            accent.GradientColor = (alpha << 24) | (tint.B << 16) | (tint.G << 8) | tint.R;

            int size = Marshal.SizeOf(accent);
            IntPtr accentPtr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(accent, accentPtr, false);
                WindowCompositionAttributeData data = new WindowCompositionAttributeData();
                data.Attribute = WCA_ACCENT_POLICY;
                data.SizeOfData = size;
                data.Data = accentPtr;
                SetWindowCompositionAttribute(hwnd, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(accentPtr);
            }
        }

        // Demande des coins arrondis à Windows 11 (sans effet sur Windows 10)
        public static void RoundCorners(IntPtr hwnd)
        {
            try
            {
                int preference = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
            }
            catch
            {
                // Windows 10 : la fonction n'existe pas, on ignore
            }
        }

        // ---------- Dessin d'icônes transparentes sur le fond flouté ----------
        // GDI+ (DrawImage) rend tout le rectangle de l'image opaque, ce qui donne des carrés noirs sur le verre.
        // On passe donc par AlphaBlend (GDI), qui respecte la transparence pixel par pixel.

        // Prépare une version de l'image à la bonne taille, au format attendu par AlphaBlend (alpha prémultiplié)
        public static IntPtr CreateAlphaBitmap(Image image, int width, int height)
        {
            using (Bitmap resized = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(resized))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;

                    // Mode "Zoom" : on garde les proportions et on centre
                    float ratio = Math.Min((float)width / image.Width, (float)height / image.Height);
                    int w = (int)(image.Width * ratio);
                    int h = (int)(image.Height * ratio);
                    g.DrawImage(image, (width - w) / 2, (height - h) / 2, w, h);
                }
                // Fond totalement transparent => bitmap Windows 32 bits avec alpha prémultiplié
                return resized.GetHbitmap(Color.FromArgb(0));
            }
        }

        // Dessine le bitmap préparé en respectant sa transparence
        public static void DrawAlphaBitmap(Graphics graphics, IntPtr hBitmap, int width, int height)
        {
            if (hBitmap == IntPtr.Zero) return;
            IntPtr hdc = graphics.GetHdc();
            try
            {
                IntPtr memDc = CreateCompatibleDC(hdc);
                IntPtr old = SelectObject(memDc, hBitmap);
                BLENDFUNCTION blend = new BLENDFUNCTION();
                blend.BlendOp = AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = AC_SRC_ALPHA;
                AlphaBlend(hdc, 0, 0, width, height, memDc, 0, 0, width, height, blend);
                SelectObject(memDc, old);
                DeleteDC(memDc);
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }
        }

        public static void FreeAlphaBitmap(IntPtr hBitmap)
        {
            if (hBitmap != IntPtr.Zero) DeleteObject(hBitmap);
        }

        // ---------- Déclarations des fonctions Windows ----------

        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("msimg32.dll")]
        private static extern bool AlphaBlend(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest,
            IntPtr hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, BLENDFUNCTION blend);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr obj);

        private const int WCA_ACCENT_POLICY = 19;
        private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWCP_ROUND = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public int AccentState;
            public int AccentFlags;
            public int GradientColor;
            public int AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WindowCompositionAttributeData
        {
            public int Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }
}

using GlassBar.Shared;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace client.Classes
{
    // ---------------------------------------------------------------------------------
    // Bibliothèque d'icônes de GlassBar-TbG.
    // Les symboles sont des tracés vectoriels (format SVG, grille 24 x 24), dessinés par le
    // programme dans la couleur et la forme choisies : nets à toutes les tailles et recolorables.
    // Style des symboles inspiré de Lucide (lucide.dev, licence ISC).
    // ---------------------------------------------------------------------------------
    public static class IconLibrary
    {
        public class Glyph
        {
            public string Id;
            public string Path;
            public string Name { get { return Lang.T("icon." + Id); } }
            public Glyph(string id, string path) { Id = id; Path = path; }
        }

        // Cercle au format SVG (deux demi-arcs)
        private static string C(float x, float y, float r)
        {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "M{0} {1}a{2} {2} 0 1 0 {3} 0a{2} {2} 0 1 0 {4} 0", x - r, y, r, 2 * r, -2 * r);
        }

        // Les 18 symboles de groupe. Ajouter un symbole = ajouter une ligne ici (+ son nom dans les fichiers de langue)
        public static readonly List<Glyph> Glyphs = new List<Glyph>
        {
            new Glyph("games", "M6 11h4M8 9v4M15 12h.01M18 10h.01M17.32 5H6.68a4 4 0 0 0-3.98 3.59C2.6 9.42 2 14.46 2 16a3 3 0 0 0 3 3c1 0 1.5-.5 2-1l1.41-1.41A2 2 0 0 1 9.83 16h4.34a2 2 0 0 1 1.41.59L17 18c.5.5 1 1 2 1a3 3 0 0 0 3-3c0-1.55-.6-6.58-.69-7.26A4 4 0 0 0 17.32 5z"),
            new Glyph("launchers", "M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 0 0-2.91-.09zM12 15l-3-3a22 22 0 0 1 2-3.95A12.88 12.88 0 0 1 22 2c0 2.72-.78 7.5-6 11a22.35 22.35 0 0 1-4 2zM9 12H4s.55-3.03 2-4c1.62-1.08 5 0 5 0M12 15v5s3.03-.55 4-2c1.08-1.62 0-5 0-5"),
            new Glyph("web", C(12, 12, 10) + "M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20M2 12h20"),
            new Glyph("computer", "M4 3h16a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zM8 21h8M12 17v4M7 8l3 2-3 2M12 12h4"),
            new Glyph("music", "M9 18V5l12-2v13" + C(6, 18, 3) + C(18, 16, 3)),
            new Glyph("video", "M20.2 6L3 11l-.9-2.4c-.3-1.1.3-2.2 1.3-2.5l13.5-4c1.1-.3 2.2.3 2.5 1.3zM6.2 5.3l3.1 3.9M12.4 3.4l3.1 4M3 11h18v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"),
            new Glyph("photo", "M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3z" + C(12, 13, 3)),
            new Glyph("work", "M16 20V4a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16M4 6h16a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2z"),
            new Glyph("tools", "M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z"),
            new Glyph("chat", "M7.9 20A9 9 0 1 0 4 16.1L2 22z"),
            new Glyph("favorites", "M11.53 2.3a.53.53 0 0 1 .95 0l2.31 4.68a2.12 2.12 0 0 0 1.6 1.16l5.16.76a.53.53 0 0 1 .3.9l-3.74 3.64a2.12 2.12 0 0 0-.61 1.88l.88 5.14a.53.53 0 0 1-.77.56l-4.62-2.43a2.12 2.12 0 0 0-1.97 0L6.4 21.01a.53.53 0 0 1-.77-.56l.88-5.14a2.12 2.12 0 0 0-.61-1.88L2.16 9.8a.53.53 0 0 1 .29-.91l5.17-.75a2.12 2.12 0 0 0 1.6-1.16z"),
            new Glyph("documents", "M15 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7zM14 2v4a2 2 0 0 0 2 2h4M10 9H8M16 13H8M16 17H8"),
            new Glyph("code", "M16 18l6-6-6-6M8 6l-6 6 6 6M14.5 4l-5 16"),
            new Glyph("courses", "M21.42 10.92a1 1 0 0 0-.02-1.84l-8.57-3.9a2 2 0 0 0-1.66 0l-8.57 3.9a1 1 0 0 0 0 1.83l8.57 3.91a2 2 0 0 0 1.66 0zM22 10v6M6 12.5V16a6 3 0 0 0 12 0v-3.5"),
            new Glyph("social", "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" + C(9, 7, 4) + "M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75"),
            new Glyph("shopping", C(8, 21, 1) + C(19, 21, 1) + "M2.05 2.05h2l2.66 12.42a2 2 0 0 0 2 1.58h9.78a2 2 0 0 0 1.95-1.57l1.65-7.43H5.12"),
            new Glyph("security", "M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1zM9 12l2 2 4-4"),
            new Glyph("downloads", "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4M7 10l5 5 5-5M12 15V3"),
        };

        // Petits symboles de l'interface (boutons)
        public const string UiTrash = "M4 7h16M10 7V4h4v3M6 7l1 13h10l1-13M10 11v6M14 11v6";
        public const string UiPencil = "M4 20h4L19 9l-4-4L4 16zM14 6l4 4";
        public const string UiPlus = "M12 5v14M5 12h14";
        public const string UiUpload = "M12 15V4M7 9l5-5 5 5M5 15v4h14v-4";
        public const string UiChevronUp = "M6 15l6-6 6 6";
        public const string UiChevronDown = "M6 9l6 6 6-6";
        public const string UiPalette = "M12 22a10 10 0 1 1 10-10c0 2.5-2 3.5-4 3.5h-2a2 2 0 0 0-1.5 3.3c.4.5.5 1 .5 1.4 0 1-.9 1.8-3 1.8z" ;

        // Contour du dossier (grille 72 x 72)
        private const string FolderShape = "M6 19a6 6 0 0 1 6-6h14l6 6h28a6 6 0 0 1 6 6v30a6 6 0 0 1-6 6H12a6 6 0 0 1-6-6z";

        public static Glyph Find(string id)
        {
            return Glyphs.Find(g => g.Id == id);
        }

        // ---------- Rendu ----------

        // Icône de groupe : symbole dans sa forme (dossier, carré, rond ou seul), dans la couleur donnée.
        // Renvoie une image au format PNG (avec transparence), prête à être enregistrée en .ico.
        public static Image RenderGroupIcon(string glyphId, Color color, string shape, int size)
        {
            Glyph glyph = Find(glyphId);
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(Color.Transparent);

                    float unit = size / 76f; // la maquette est dessinée sur 76 px
                    Color tint = Color.FromArgb(56, color);
                    float stroke = Math.Max(1.5f, 2.5f * unit);
                    float glyphSize, glyphX, glyphY;

                    switch (shape)
                    {
                        case "square":
                        case "circle":
                            {
                                RectangleF r = new RectangleF(4 * unit, 4 * unit, size - 8 * unit, size - 8 * unit);
                                using (GraphicsPath p = shape == "circle" ? Ellipse(r) : Theme.RoundedRect(Rectangle.Round(r), (int)(18 * unit)))
                                {
                                    using (SolidBrush b = new SolidBrush(tint)) g.FillPath(b, p);
                                    using (Pen pen = new Pen(color, stroke)) g.DrawPath(pen, p);
                                }
                                glyphSize = 40 * unit;
                                glyphX = (size - glyphSize) / 2; glyphY = (size - glyphSize) / 2;
                                break;
                            }
                        case "none":
                            glyphSize = size * 0.86f;
                            glyphX = (size - glyphSize) / 2; glyphY = (size - glyphSize) / 2;
                            break;
                        default: // "folder"
                            using (GraphicsPath p = SvgPath.Parse(FolderShape))
                            {
                                using (Matrix m = new Matrix())
                                {
                                    float s = size / 72f;
                                    m.Scale(s, s);
                                    p.Transform(m);
                                }
                                using (SolidBrush b = new SolidBrush(tint)) g.FillPath(b, p);
                                using (Pen pen = new Pen(color, stroke) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
                            }
                            glyphSize = 36 * unit;
                            glyphX = (size - glyphSize) / 2; glyphY = (size - glyphSize) / 2 + 6 * unit;
                            break;
                    }

                    if (glyph != null)
                    {
                        float glyphStroke = shape == "none" ? 1.9f : 1.7f;
                        DrawGlyph(g, glyph.Path, color, new RectangleF(glyphX, glyphY, glyphSize, glyphSize), glyphStroke);
                    }
                }
                return ToPng(bmp);
            }
        }

        // Logo de l'application : carré arrondi teinté + barre "verre"
        public static Image RenderAppLogo(Color color, int size)
        {
            using (Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    float u = size / 24f;
                    using (GraphicsPath bg = Theme.RoundedRect(new Rectangle(0, 0, size - 1, size - 1), (int)(6 * u)))
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(48, color)))
                        g.FillPath(b, bg);
                    using (GraphicsPath frame = Theme.RoundedRect(Rectangle.Round(new RectangleF(3.5f * u, 6.5f * u, 17 * u, 11 * u)), (int)(3.5f * u)))
                    using (Pen p = new Pen(color, Math.Max(1.5f, 1.8f * u)))
                        g.DrawPath(p, frame);
                    using (GraphicsPath bar = Theme.RoundedRect(Rectangle.Round(new RectangleF(7 * u, 10.5f * u, 10 * u, 3 * u)), (int)(1.5f * u)))
                    using (SolidBrush b = new SolidBrush(color))
                        g.FillPath(b, bar);
                }
                return ToPng(bmp);
            }
        }

        // Petit symbole d'interface (bouton corbeille, crayon...)
        public static Image RenderUiGlyph(string svgPath, Color color, int size, float strokeWidth = 2f)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                DrawGlyph(g, svgPath, color, new RectangleF(0, 0, size, size), strokeWidth);
            }
            return bmp;
        }

        // Dessine un symbole SVG (grille 24 x 24) dans le rectangle donné
        public static void DrawGlyph(Graphics g, string svgPath, Color color, RectangleF target, float strokeWidth)
        {
            using (GraphicsPath p = SvgPath.Parse(svgPath))
            {
                float scale = Math.Min(target.Width, target.Height) / 24f;
                using (Matrix m = new Matrix())
                {
                    m.Translate(target.X, target.Y);
                    m.Scale(scale, scale);
                    p.Transform(m);
                }
                using (Pen pen = new Pen(color, Math.Max(1f, strokeWidth * scale)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, p);
                }
            }
        }

        // Icône Windows (.ico) à partir d'une image, pour la barre de titre des fenêtres
        public static Icon ToIcon(Image image, int size = 32)
        {
            using (Bitmap small = new Bitmap(image, new Size(size, size)))
            {
                IntPtr h = small.GetHicon();
                Icon icon = (Icon)Icon.FromHandle(h).Clone();
                DestroyIcon(h);
                return icon;
            }
        }

        // Logo de l'application selon les réglages (logo importé, sinon logo dessiné dans la couleur choisie)
        public static Image CurrentAppLogo(int size)
        {
            string custom = Settings.settingInfo.customLogoPath;
            if (!string.IsNullOrEmpty(custom) && File.Exists(custom))
            {
                try
                {
                    using (Image img = client.Forms.frmGroup.BitmapFromFile(custom))
                        return new Bitmap(img, new Size(size, size));
                }
                catch { }
            }
            return RenderAppLogo(Theme.AccentRaw, size);
        }

        // ---------- Outils ----------

        private static GraphicsPath Ellipse(RectangleF r)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddEllipse(r);
            return p;
        }

        // Ré-encode l'image en PNG : le reste du programme reconnaît ce format pour créer de vrais .ico avec transparence
        private static Image ToPng(Bitmap bmp)
        {
            MemoryStream ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            ms.Position = 0;
            return Image.FromStream(ms); // le flux doit rester ouvert tant que l'image est utilisée
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);
    }
}

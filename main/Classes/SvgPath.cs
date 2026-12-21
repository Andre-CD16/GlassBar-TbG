using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace client.Classes
{
    // Convertit un tracé SVG (attribut "d", ex. "M4 3h16a2 2 0 0 1 2 2...") en GraphicsPath de Windows Forms.
    // Permet de dessiner les icônes vectorielles (nettes à toutes les tailles) directement dans le programme.
    // Commandes gérées : M L H V C S Q T A Z, en majuscules (absolues) et minuscules (relatives).
    public static class SvgPath
    {
        public static GraphicsPath Parse(string d)
        {
            GraphicsPath path = new GraphicsPath();
            List<string> tokens = Tokenize(d);
            int i = 0;
            char cmd = 'M';
            PointF current = PointF.Empty, start = PointF.Empty, lastControl = PointF.Empty;
            char lastCmd = ' ';
            bool figureOpen = false;

            while (i < tokens.Count)
            {
                if (char.IsLetter(tokens[i][0])) { cmd = tokens[i][0]; i++; }
                bool rel = char.IsLower(cmd);
                char up = char.ToUpperInvariant(cmd);

                switch (up)
                {
                    case 'M':
                        {
                            PointF p = Pt(tokens, ref i, rel, current);
                            if (figureOpen) path.StartFigure();
                            current = start = p;
                            figureOpen = true;
                            // Les coordonnées suivant un M sont des L implicites
                            cmd = rel ? 'l' : 'L';
                            lastCmd = 'M';
                            continue;
                        }
                    case 'L':
                        {
                            PointF p = Pt(tokens, ref i, rel, current);
                            path.AddLine(current, p);
                            current = p;
                            break;
                        }
                    case 'H':
                        {
                            float x = Num(tokens, ref i) + (rel ? current.X : 0);
                            PointF p = new PointF(x, current.Y);
                            path.AddLine(current, p);
                            current = p;
                            break;
                        }
                    case 'V':
                        {
                            float y = Num(tokens, ref i) + (rel ? current.Y : 0);
                            PointF p = new PointF(current.X, y);
                            path.AddLine(current, p);
                            current = p;
                            break;
                        }
                    case 'C':
                        {
                            PointF c1 = Pt(tokens, ref i, rel, current);
                            PointF c2 = Pt(tokens, ref i, rel, current);
                            PointF p = Pt(tokens, ref i, rel, current);
                            path.AddBezier(current, c1, c2, p);
                            lastControl = c2; current = p;
                            break;
                        }
                    case 'S':
                        {
                            PointF c1 = (lastCmd == 'C' || lastCmd == 'S') ? Reflect(lastControl, current) : current;
                            PointF c2 = Pt(tokens, ref i, rel, current);
                            PointF p = Pt(tokens, ref i, rel, current);
                            path.AddBezier(current, c1, c2, p);
                            lastControl = c2; current = p;
                            break;
                        }
                    case 'Q':
                        {
                            PointF q = Pt(tokens, ref i, rel, current);
                            PointF p = Pt(tokens, ref i, rel, current);
                            AddQuad(path, current, q, p);
                            lastControl = q; current = p;
                            break;
                        }
                    case 'T':
                        {
                            PointF q = (lastCmd == 'Q' || lastCmd == 'T') ? Reflect(lastControl, current) : current;
                            PointF p = Pt(tokens, ref i, rel, current);
                            AddQuad(path, current, q, p);
                            lastControl = q; current = p;
                            break;
                        }
                    case 'A':
                        {
                            float rx = Num(tokens, ref i), ry = Num(tokens, ref i), angle = Num(tokens, ref i);
                            bool large = Num(tokens, ref i) != 0, sweep = Num(tokens, ref i) != 0;
                            PointF p = Pt(tokens, ref i, rel, current);
                            AddArc(path, current, rx, ry, angle, large, sweep, p);
                            current = p;
                            break;
                        }
                    case 'Z':
                        path.CloseFigure();
                        current = start;
                        figureOpen = false;
                        break;
                    default:
                        i++; // Commande inconnue : on l'ignore
                        break;
                }
                lastCmd = up;
            }
            return path;
        }

        // ---------- Lecture des nombres ----------

        private static List<string> Tokenize(string d)
        {
            List<string> tokens = new List<string>();
            int i = 0;
            while (i < d.Length)
            {
                char c = d[i];
                if (char.IsLetter(c) && c != 'e' && c != 'E') { tokens.Add(c.ToString()); i++; }
                else if (c == '-' || c == '+' || c == '.' || char.IsDigit(c))
                {
                    int s = i;
                    bool dot = c == '.';
                    i++;
                    while (i < d.Length)
                    {
                        char n = d[i];
                        if (char.IsDigit(n)) i++;
                        else if (n == '.' && !dot) { dot = true; i++; }
                        else if ((n == 'e' || n == 'E') && i + 1 < d.Length) { i += 2; }
                        else break;
                    }
                    tokens.Add(d.Substring(s, i - s));
                }
                else i++; // espaces et virgules
            }
            return tokens;
        }

        private static float Num(List<string> t, ref int i)
        {
            if (i >= t.Count) return 0;
            float v;
            float.TryParse(t[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v);
            i++;
            return v;
        }

        private static PointF Pt(List<string> t, ref int i, bool rel, PointF current)
        {
            float x = Num(t, ref i), y = Num(t, ref i);
            return rel ? new PointF(current.X + x, current.Y + y) : new PointF(x, y);
        }

        private static PointF Reflect(PointF control, PointF about)
        {
            return new PointF(2 * about.X - control.X, 2 * about.Y - control.Y);
        }

        // Courbe quadratique convertie en cubique (GDI+ ne connaît que les cubiques)
        private static void AddQuad(GraphicsPath path, PointF p0, PointF q, PointF p)
        {
            PointF c1 = new PointF(p0.X + 2f / 3f * (q.X - p0.X), p0.Y + 2f / 3f * (q.Y - p0.Y));
            PointF c2 = new PointF(p.X + 2f / 3f * (q.X - p.X), p.Y + 2f / 3f * (q.Y - p.Y));
            path.AddBezier(p0, c1, c2, p);
        }

        // Arc elliptique SVG converti en courbes de Bézier (méthode standard de la spécification SVG)
        private static void AddArc(GraphicsPath path, PointF p0, float rx, float ry, float angleDeg, bool large, bool sweep, PointF p)
        {
            if (p0 == p) return;
            if (rx == 0 || ry == 0) { path.AddLine(p0, p); return; }
            rx = Math.Abs(rx); ry = Math.Abs(ry);

            double phi = angleDeg * Math.PI / 180.0;
            double cos = Math.Cos(phi), sin = Math.Sin(phi);
            double dx = (p0.X - p.X) / 2.0, dy = (p0.Y - p.Y) / 2.0;
            double x1 = cos * dx + sin * dy, y1 = -sin * dx + cos * dy;

            double lambda = (x1 * x1) / (rx * rx) + (y1 * y1) / (ry * ry);
            if (lambda > 1) { double s = Math.Sqrt(lambda); rx = (float)(rx * s); ry = (float)(ry * s); }

            double num = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1;
            double den = rx * rx * y1 * y1 + ry * ry * x1 * x1;
            double coef = Math.Sqrt(Math.Max(0, num / den)) * (large == sweep ? -1 : 1);
            double cx1 = coef * rx * y1 / ry, cy1 = -coef * ry * x1 / rx;
            double cx = cos * cx1 - sin * cy1 + (p0.X + p.X) / 2.0;
            double cy = sin * cx1 + cos * cy1 + (p0.Y + p.Y) / 2.0;

            double theta1 = VectorAngle(1, 0, (x1 - cx1) / rx, (y1 - cy1) / ry);
            double delta = VectorAngle((x1 - cx1) / rx, (y1 - cy1) / ry, (-x1 - cx1) / rx, (-y1 - cy1) / ry);
            if (!sweep && delta > 0) delta -= 2 * Math.PI;
            else if (sweep && delta < 0) delta += 2 * Math.PI;

            int segments = (int)Math.Ceiling(Math.Abs(delta) / (Math.PI / 2));
            double step = delta / segments;
            double t = 4.0 / 3.0 * Math.Tan(step / 4);
            double a = theta1;
            PointF from = p0;
            for (int s = 0; s < segments; s++)
            {
                double a2 = a + step;
                double c1x = Math.Cos(a) - t * Math.Sin(a), c1y = Math.Sin(a) + t * Math.Cos(a);
                double c2x = Math.Cos(a2) + t * Math.Sin(a2), c2y = Math.Sin(a2) - t * Math.Cos(a2);
                PointF c1 = Map(c1x, c1y, rx, ry, cos, sin, cx, cy);
                PointF c2 = Map(c2x, c2y, rx, ry, cos, sin, cx, cy);
                PointF to = s == segments - 1 ? p : Map(Math.Cos(a2), Math.Sin(a2), rx, ry, cos, sin, cx, cy);
                path.AddBezier(from, c1, c2, to);
                from = to;
                a = a2;
            }
        }

        private static PointF Map(double x, double y, double rx, double ry, double cos, double sin, double cx, double cy)
        {
            return new PointF((float)(cos * rx * x - sin * ry * y + cx), (float)(sin * rx * x + cos * ry * y + cy));
        }

        private static double VectorAngle(double ux, double uy, double vx, double vy)
        {
            double sign = (ux * vy - uy * vx) < 0 ? -1 : 1;
            double dot = (ux * vx + uy * vy) / (Math.Sqrt(ux * ux + uy * uy) * Math.Sqrt(vx * vx + vy * vy));
            return sign * Math.Acos(Math.Max(-1, Math.Min(1, dot)));
        }
    }
}

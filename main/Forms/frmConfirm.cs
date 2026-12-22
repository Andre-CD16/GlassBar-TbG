using client.Classes;
using GlassBar.Shared;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace client.Forms
{
    // Petite fenêtre de confirmation au style de l'application (remplace MessageBox pour les actions dangereuses)
    public class frmConfirm : Form
    {
        // Renvoie true si l'utilisateur confirme
        public static bool Ask(IWin32Window owner, string title, string message, string confirmText)
        {
            using (frmConfirm f = new frmConfirm(title, message, confirmText))
                return f.ShowDialog(owner) == DialogResult.OK;
        }

        private frmConfirm(string title, string message, string confirmText)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Bg;
            Font = Theme.UiFont(9.75F);
            try { Icon = IconLibrary.ToIcon(IconLibrary.CurrentAppLogo(64)); } catch { }

            int pad = Theme.S(24);
            int width = Theme.S(440);
            int icon = Theme.S(40);

            // Pastille rouge avec l'icône corbeille
            PictureBox badge = new PictureBox { Bounds = new Rectangle(pad, pad, icon, icon), BackColor = Theme.Bg };
            badge.Paint += (s, e) =>
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Theme.Mix(Theme.DangerFill, Theme.Bg, 0.75f)))
                    g.FillEllipse(b, 0, 0, icon - 1, icon - 1);
                try
                {
                    int gs = Theme.S(20);
                    using (Image trash = IconLibrary.RenderUiGlyph(IconLibrary.UiTrash, Theme.Danger, gs))
                        g.DrawImage(trash, (icon - gs) / 2, (icon - gs) / 2, gs, gs);
                }
                catch { }
            };
            Controls.Add(badge);

            int textX = pad + icon + Theme.S(16);
            int textW = width - textX - pad;
            Label lblTitle = new Label
            {
                Text = title, Font = Theme.UiFontSemibold(12F), ForeColor = Theme.Text, BackColor = Theme.Bg,
                AutoSize = true, Location = new Point(textX, pad - Theme.S(2)), UseMnemonic = false
            };
            Label lblMsg = new Label
            {
                Text = message, Font = Theme.UiFont(9.75F), ForeColor = Theme.Sub, BackColor = Theme.Bg,
                AutoSize = true, MaximumSize = new Size(textW, 0), Location = new Point(textX, pad + Theme.S(28)), UseMnemonic = false
            };
            Controls.Add(lblTitle);
            Controls.Add(lblMsg);

            ModernButton btnOk = new ModernButton { Style = ModernButton.Kind.DangerSolid, Text = confirmText, Font = Theme.UiFontSemibold(10.5F) };
            btnOk.Size = new Size(Math.Max(btnOk.IdealWidth(), Theme.S(100)), Theme.S(40));
            btnOk.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
            ModernButton btnCancel = new ModernButton { Style = ModernButton.Kind.Outline, Text = Lang.T("common.cancel"), Font = Theme.UiFont(10.5F), DialogResult = DialogResult.Cancel };
            btnCancel.Size = new Size(btnCancel.IdealWidth(), Theme.S(40));

            int by = Math.Max(badge.Bottom, lblMsg.Top + lblMsg.GetPreferredSize(new Size(textW, 0)).Height) + Theme.S(24);
            btnOk.Location = new Point(width - pad - btnOk.Width, by);
            btnCancel.Location = new Point(btnOk.Left - Theme.S(10) - btnCancel.Width, by);
            Controls.Add(btnOk);
            Controls.Add(btnCancel);

            // Par sécurité, Entrée = Annuler (on ne supprime pas par erreur) ; Échap = Annuler
            AcceptButton = btnCancel;
            CancelButton = btnCancel;
            ActiveControl = btnCancel;

            ClientSize = new Size(width, btnOk.Bottom + pad);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.ApplyTitleBar(Handle, !Theme.Light, Theme.Bg, Theme.Text);
        }
    }
}

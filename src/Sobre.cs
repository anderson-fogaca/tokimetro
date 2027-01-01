// Tela "Sobre o app": nome, versão, build e autor.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace Tokimetro
{
    class Sobre : Form
    {
        const int Largura = 300, Altura = 280;
        const string Autor = "Anderson Fogaça";
        float escala = 1;
        Image icone;

        public Sobre()
        {
            Text = "Tokímetro - Sobre o app";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            TopMost = true;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("icone"))
                    if (s != null)
                        using (Icon i = new Icon(s, 128, 128)) icone = i.ToBitmap();
            }
            catch (Exception) { }
        }

        public static string Versao
        {
            get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
        }

        // Data e hora em que o executável foi compilado.
        public static string Build
        {
            get
            {
                try { return File.GetLastWriteTime(Assembly.GetExecutingAssembly().Location).ToString("yyyyMMdd.HHmm"); }
                catch (Exception) { return "—"; }
            }
        }

        int P(float v) { return (int)Math.Round(v * escala); }
        Rectangle Fechar { get { return new Rectangle(P(90), P(Altura - 52), P(120), P(32)); } }

        public void Montar(float nova)
        {
            escala = nova;
            ClientSize = new Size(P(Largura), P(Altura));
            using (GraphicsPath c = Ajustes.Contorno(new Rectangle(0, 0, Width, Height), P(14)))
                Region = new Region(c);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e) { Desenhar(e.Graphics); }

        public void Desenhar(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Tema.Fundo);
            float fio = Math.Max(1, (float)Math.Round(escala));
            Ajustes.Riscar(g, Tema.Borda, fio, new RectangleF(fio / 2, fio / 2, P(Largura) - fio, P(Altura) - fio), P(14));
            if (icone != null) g.DrawImage(icone, new Rectangle(P(118), P(24), P(64), P(64)));

            using (Font titulo = new Font("Segoe UI Semibold", 20 * escala, GraphicsUnit.Pixel))
            using (Font normal = new Font("Segoe UI", 12 * escala, GraphicsUnit.Pixel))
            {
                Linha(g, "Tokímetro", titulo, Tema.Texto, 100, 30);
                Linha(g, "Versão " + Versao + " (build " + Build + ")", normal, Tema.Apagado, 134, 20);
                Linha(g, "Autor: " + Autor, normal, Tema.Texto, 180, 20);
                Ajustes.Riscar(g, Tema.Claude, 2 * escala, Fechar, P(8));
                Ajustes.Escrever(g, "Fechar", normal, Tema.Texto, Fechar, StringAlignment.Center);
            }
        }

        void Linha(Graphics g, string texto, Font f, Color cor, int y, int alto)
        {
            Ajustes.Escrever(g, texto, f, cor, new RectangleF(P(12), P(y), P(Largura - 24), P(alto)), StringAlignment.Center);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = Fechar.Contains(e.Location) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && Fechar.Contains(e.Location)) Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys tecla)
        {
            if (tecla == Keys.Escape || tecla == Keys.Enter || tecla == Keys.Space) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, tecla);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && icone != null) { icone.Dispose(); icone = null; }
            base.Dispose(disposing);
        }
    }
}

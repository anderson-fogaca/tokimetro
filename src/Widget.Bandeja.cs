// Ícone da bandeja.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Tokimetro
{
    partial class Widget
    {
        // ---- Bandeja -------------------------------------------------------

        static string Resumo(Fonte f)
        {
            string t = f.Nome;
            if (f.Leitura == null) return t + " —";
            for (int i = 0; i < f.Leitura.Janelas.Count; i++)
                t += (i == 0 ? " " : " · ") + Textos.Percentual(f.Leitura.Janelas[i]);
            return t;
        }

        // Com os dois serviços: uma barra para cada, com o limite mais usado.
        // Com um só: sessão e semana.
        void AtualizarBandeja()
        {
            Janela cima, baixo;
            Fonte unico = config.MostrarClaude ? claude : codex;
            if (Dois)
            {
                bandeja.Text = Resumo(claude) + "\n" + Resumo(codex);
                cima = MaisUsada(claude);
                baixo = MaisUsada(codex);
            }
            else
            {
                bandeja.Text = Resumo(unico);
                Leitura l = unico.Leitura;
                cima = l == null ? null : l.Janelas[0];
                baixo = l == null || l.Janelas.Count < 2 ? null : l.Janelas[1];
            }

            using (Bitmap b = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    IconeBarra(g, 5, Dois ? claude : unico, cima);
                    IconeBarra(g, 18, Dois ? codex : unico, baixo);
                }
                IntPtr h = b.GetHicon();
                Icon antigo = bandeja.Icon;
                using (Icon temp = Icon.FromHandle(h)) bandeja.Icon = (Icon)temp.Clone();
                Nativo.Descartar(h);
                if (antigo != null) antigo.Dispose();
            }
        }

        static Janela MaisUsada(Fonte f)
        {
            Janela m = null;
            if (f.Leitura != null)
                foreach (Janela j in f.Leitura.Janelas)
                    if (m == null || j.Percentual > m.Percentual) m = j;
            return m;
        }

        void IconeBarra(Graphics g, int y, Fonte f, Janela j)
        {
            Pilula(g, Color.FromArgb(0x6B, 0x7A, 0x8A), new RectangleF(1, y, 30, 9));
            if (j != null && j.Percentual > 0)
                Pilula(g, Tema.UsoBandeja(f, j.Percentual), new RectangleF(1, y, Math.Max(9, 30 * Fracao(j)), 9));
        }

        static void Pilula(Graphics g, Color cor, RectangleF r)
        {
            Encher(g, cor, r, r.Height / 2);
        }

        static void Pilula(Graphics g, Color cor, RectangleF r, float raio)
        {
            Encher(g, cor, r, raio);
        }

        static float Fracao(Janela j) { return (float)Math.Max(0, Math.Min(1, j.Percentual / 100)); }
    }
}

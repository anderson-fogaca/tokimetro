// Abertura do painel, configurações, sobre e menu.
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
        // ---- Painel --------------------------------------------------------

        void AjustarPainel()
        {
            Size t = painel.Medir(escala);
            Rectangle a = Screen.FromRectangle(Bounds).WorkingArea;
            int vao = P(6 / Ampliacao), x, y;
            if (config.Visual == "lateral")     // abre ao lado
            {
                x = esquerda ? Right + vao : Left - vao - t.Width;
                y = Math.Max(a.Top, Math.Min(Top, a.Bottom - t.Height));
            }
            else
            {
                x = Math.Max(a.Left, Math.Min(Left + (Width - t.Width) / 2, a.Right - t.Width));
                y = Bottom + vao;
                if (y + t.Height > a.Bottom) y = Top - vao - t.Height;     // sem espaço: abre acima
            }
            painel.SetBounds(x, y, t.Width, t.Height);
        }

        void AbrirPainel()
        {
            fechando = false;
            if (!painel.Visible)
            {
                painel.Aparecimento = 0;
                AjustarPainel();
                painel.Show();
                Nativo.Topo(painel.Handle, config.NoTopo);
                painel.Redesenhar();
            }
            Transitar();
        }

        void FecharPainel(bool jaAgora)
        {
            if (painel == null || !painel.Visible) return;
            if (jaAgora) { animacao.Stop(); mouse.Stop(); painel.Hide(); fechando = false; return; }
            if (fechando) return;
            fechando = true;
            Transitar();
        }

        void Transitar()
        {
            inicioTransicao = painel.Aparecimento;
            transicao.Restart();
            animacao.Start();
        }

        void Animar()
        {
            float passo = transicao.ElapsedMilliseconds / (float)Transicao;
            float v = fechando ? inicioTransicao - passo : inicioTransicao + passo;
            painel.Aparecimento = Math.Max(0, Math.Min(1, v));
            if (fechando && v <= 0) { animacao.Stop(); mouse.Stop(); painel.Hide(); fechando = false; }
            else if (!fechando && v >= 1) animacao.Stop();
        }

        // Mantém aberto enquanto o cursor estiver no HUD, no painel ou no vão entre eles.
        void Acompanhar()
        {
            Point c = Cursor.Position;
            bool dentro = Bounds.Contains(c);
            if (painel.Visible && !dentro)
                dentro = painel.Bounds.Contains(c) ||
                    (config.Visual == "lateral"
                        ? Rectangle.FromLTRB(Math.Min(Right, painel.Right), Top, Math.Max(Left, painel.Left), Bottom)
                        : Rectangle.FromLTRB(Left, Math.Min(Bottom, painel.Bottom), Right, Math.Max(Top, painel.Top))
                    ).Contains(c);
            if (menu.Visible || arrasto.HasValue) return;
            if (dentro)
            {
                fora.Reset();
                if (!painel.Visible || fechando) AbrirPainel();
                return;
            }
            if (!painel.Visible) { mouse.Stop(); return; }
            if (!fora.IsRunning) fora.Restart();
            if (fora.ElapsedMilliseconds >= AtrasoFechar) FecharPainel(false);
        }

        void AbrirAjustes()
        {
            FecharPainel(true);
            if (ajustes == null || ajustes.IsDisposed)
            {
                ajustes = criarAjustes();
                ajustes.Montar(escala / Ampliacao);
                Rectangle a = Screen.FromRectangle(Bounds).WorkingArea;
                if (ajustes.Height > a.Height)     // tela baixa: reduz até caber
                    ajustes.Montar(escala / Ampliacao * a.Height / ajustes.Height);
                ajustes.Location = new Point(a.Left + (a.Width - ajustes.Width) / 2,
                    Math.Max(a.Top, a.Top + (a.Height - ajustes.Height) / 2));
            }
            ajustes.Show();
            ajustes.Activate();
            if (NoWindows) Nativo.SetForegroundWindow(ajustes.Handle);
        }

        void AbrirSobre()
        {
            if (sobre == null || sobre.IsDisposed)
            {
                sobre = new Sobre();
                sobre.Montar(escala / Ampliacao);
                Rectangle a = Screen.FromRectangle(Bounds).WorkingArea;
                sobre.Location = new Point(a.Left + (a.Width - sobre.Width) / 2, a.Top + (a.Height - sobre.Height) / 2);
            }
            sobre.Show();
            sobre.Activate();
            if (NoWindows) Nativo.SetForegroundWindow(sobre.Handle);
        }

        void AbrirMenu()
        {
            Point p = Cursor.Position;
            if (NoWindows)
            {
                focoAnterior = Nativo.GetForegroundWindow();
                Nativo.SetForegroundWindow(Handle);     // necessário para o menu fechar ao clicar fora
            }
            FecharPainel(true);
            menu.Show(p);
        }
    }
}

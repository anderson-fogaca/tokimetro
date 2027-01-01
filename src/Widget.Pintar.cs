// Escolha do desenho e tema Barras.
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
        // ---- Desenho -------------------------------------------------------

        protected override void Pintar(Graphics g)
        {
            DateTime agora = DateTime.Now;
            if (config.Visual == "linha") { Aba(g, 8 * escala); PintarLinha(g, agora); return; }
            if (config.Visual == "entalhe") { Aba(g, 15 * escala); PintarEntalhe(g, agora); return; }
            if (config.Visual == "preenchido") { PintarPreenchido(g, agora); return; }
            if (config.Visual == "gomos") { Capsula(g, Height / 2f); PintarGomos(g, agora); return; }
            if (config.Visual == "contorno") { PintarContorno(g, agora); return; }
            if (config.Visual == "relogio") { Capsula(g, Height / 2f); PintarRelogio(g, agora); return; }
            if (config.Visual == "saldo") { Capsula(g, Height / 2f); PintarSaldo(g, agora); return; }
            if (config.Visual == "micro") { Capsula(g, Height / 2f); PintarMicro(g, agora); return; }
            if (config.Visual == "solido") { PintarSolido(g, agora); return; }
            if (config.Visual == "gemeos") { PintarGemeos(g, agora); return; }
            if (config.Visual == "bolhas") { PintarBolhas(g, agora); return; }
            if (config.Visual == "torre") { PintarTorre(g, agora); return; }
            if (config.Visual == "puro" || config.Visual == "marca") { Capsula(g, Height / 2f); PintarMinimo(g, agora); return; }
            if (config.Visual == "sublinhado") { Capsula(g, 8 * escala); PintarMinimo(g, agora); return; }
            if (config.Visual == "vidro") { PintarVidro(g, agora); return; }
            if (config.Visual == "vertical") { Capsula(g, 18 * escala); PintarVertical(g, agora); return; }
            if (config.Visual == "lateral") { AbaLateral(g, 14 * escala, esquerda); PintarLateral(g, agora); return; }
            Capsula(g, Altura / 2f * escala);
            if (config.Visual == "aneis") { PintarAneis(g, agora); return; }
            if (config.Visual == "duplo") { PintarDuplo(g, agora); return; }
            if (config.Visual == "espelhado") { PintarEspelhado(g, agora); return; }
            using (Font nome = Letra(11 * escala, true))
            using (Font rotulo = Letra(9 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i * Grupo);
                    if (i > 0)
                        using (SolidBrush b = new SolidBrush(Tema.Separador))
                            g.FillRectangle(b, x, P(7), Math.Max(1, (int)escala), P(Altura - 14));

                    // Falha de leitura: anel amarelo. Sem ícone nem dado: ponto cinza.
                    RectangleF ponto = new RectangleF(x + P(11), P(13), P(6), P(6));
                    if (f.Situacao != Situacao.Ok)
                        using (Pen p = new Pen(Tema.Amarelo, 1.5f * escala)) g.DrawEllipse(p, ponto);
                    else if (Logo(f) != null)
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        Image logo = Logo(f);
                        // Cabe em 16 x 12, sem distorcer.
                        float k = Math.Min(16f / logo.Width, 12f / logo.Height) * escala;
                        float lw = logo.Width * k, lh = logo.Height * k;
                        g.DrawImage(logo, x + 12 * escala - lw / 2, 16 * escala - lh / 2, lw, lh);
                    }
                    else Encher(g, f.Leitura == null ? Tema.Apagado : Tema.Servico(f), ponto, ponto.Width / 2);

                    Janela curta = null, longa = null;
                    if (f.Leitura != null)
                        foreach (Janela j in f.Leitura.Janelas)
                            if (j.Duracao.TotalDays < 1) curta = j; else longa = j;
                    Indicador(g, nome, rotulo, f, curta, "5H", x + P(26), agora);
                    Indicador(g, nome, rotulo, f, longa,
                        longa != null && longa.Duracao.TotalDays > 8 ? "30D" : "7D", x + P(97), agora);
                    i++;
                }
            }
        }
    }
}

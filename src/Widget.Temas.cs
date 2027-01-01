// Desenho dos demais temas.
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
        // ---- Tema Anéis ------------------------------------------------

        void PintarAneis(Graphics g, DateTime agora)
        {
            using (Font grande = Letra(15 * escala, true))
            using (Font media = Letra(10 * escala, false))
            using (Font pequena = Letra(9.5f * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i * Grupo);
                    if (i++ > 0)
                        using (SolidBrush b = new SolidBrush(Tema.Separador))
                            g.FillRectangle(b, x, P(12), Math.Max(1, (int)escala), P(Altura - 24));

                    Janela curta = null, longa = null;
                    if (f.Leitura != null)
                        foreach (Janela j in f.Leitura.Janelas)
                            if (j.Duracao.TotalDays < 1) curta = j; else longa = j;
                    // Plano sem sessão: o anel mostra a janela longa.
                    Janela principal = curta ?? longa;
                    bool tem = principal != null && !principal.Reiniciou(agora);
                    bool velho = f.Situacao != Situacao.Ok ||
                        (f.Leitura != null && agora - f.Leitura.Quando > TimeSpan.FromMinutes(30));

                    Anel(g, f, tem ? principal : null, velho, x + P(26), P(23), agora);

                    Color cor = !tem || velho ? Tema.Apagado
                        : Textos.Nivel(principal.Percentual) == 0 ? Tema.Texto : Tema.Uso(f, principal.Percentual);
                    Texto(g, tem ? Textos.Percentual(principal) : "—", grande, cor, x + P(49), P(16), P(44),
                        StringAlignment.Near);
                    if (tem && principal.Reinicio.HasValue)
                        Texto(g, Textos.Falta(principal.Reinicio.Value - agora), media, Tema.Apagado,
                            x + P(94), P(16), P(46), StringAlignment.Near);

                    string linha = "semana —";
                    Color corLinha = Tema.Apagado;
                    if (longa != null)
                    {
                        string nome = longa.Duracao.TotalDays > 8 ? "mês" : "semana";
                        if (longa == principal) linha = nome == "mês" ? "limite mensal" : "limite semanal";
                        else if (longa.Reiniciou(agora)) linha = nome + " —";
                        else
                        {
                            linha = nome + " " + Textos.Percentual(longa);
                            if (!velho && Textos.Nivel(longa.Percentual) > 0) corLinha = Tema.Uso(f, longa.Percentual);
                        }
                    }
                    Texto(g, linha, pequena, corLinha, x + P(49), P(32), P(92), StringAlignment.Near);
                }
            }
        }

        void Anel(Graphics g, Fonte f, Janela j, bool velho, float cx, float cy, DateTime agora)
        {
            float raio = 15 * escala;
            RectangleF r = new RectangleF(cx - raio, cy - raio, 2 * raio, 2 * raio);
            using (Pen p = new Pen(Tema.Trilho, 3 * escala)) g.DrawEllipse(p, r);
            if (j != null && j.Percentual > 0)
            {
                Color cor = Tema.Uso(f, j.Percentual);
                if (velho) cor = Color.FromArgb(120, cor);
                using (Pen p = new Pen(cor, 3 * escala)) g.DrawArc(p, r, -90, 360 * Fracao(j));
            }
            double? m = j == null ? null : j.Marcador(agora);
            if (m.HasValue)
            {
                double a = (-90 + 360 * m.Value) * Math.PI / 180;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                using (Pen p = new Pen(Tema.Marcador, 1.5f * escala))
                    g.DrawLine(p, cx + c * (raio - 5.5f * escala), cy + s * (raio - 5.5f * escala),
                        cx + c * (raio + 2.5f * escala), cy + s * (raio + 2.5f * escala));
            }

            Centro(g, f, cx, cy, 14);
        }

        // Ícone; anel amarelo em falha; ponto se não houver ícone.
        void Centro(Graphics g, Fonte f, float cx, float cy, float tamanho)
        {
            Image logo = Logo(f);
            RectangleF ponto = new RectangleF(cx - 3 * escala, cy - 3 * escala, 6 * escala, 6 * escala);
            if (f.Situacao != Situacao.Ok)
                using (Pen p = new Pen(Tema.Amarelo, 1.5f * escala)) g.DrawEllipse(p, ponto);
            else if (logo != null)
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                float k = Math.Min(tamanho / logo.Width, tamanho / logo.Height) * escala;
                g.DrawImage(logo, cx - logo.Width * k / 2, cy - logo.Height * k / 2, logo.Width * k, logo.Height * k);
            }
            else Encher(g, f.Leitura == null ? Tema.Apagado : Tema.Servico(f), ponto, ponto.Width / 2);
        }

        // ---- Temas Anel duplo e Linha -----------------------------------

        // Sessão como principal; plano sem sessão usa a janela longa.
        static bool Separar(Fonte f, DateTime agora, out Janela principal, out Janela longa)
        {
            Janela curta = null;
            longa = null;
            if (f.Leitura != null)
                foreach (Janela j in f.Leitura.Janelas)
                    if (j.Duracao.TotalDays < 1) curta = j; else longa = j;
            principal = curta ?? longa;
            return f.Situacao != Situacao.Ok ||
                (f.Leitura != null && agora - f.Leitura.Quando > TimeSpan.FromMinutes(30));    // leitura velha
        }

        Color CorNumero(Fonte f, Janela j, bool velho, Color normal)
        {
            if (j == null || velho) return Tema.Apagado;
            return Textos.Nivel(j.Percentual) == 0 ? normal : Tema.Uso(f, j.Percentual);
        }

        void PintarDuplo(Graphics g, DateTime agora)
        {
            using (Font grande = Letra(13 * escala, true))
            using (Font pequena = Letra(10 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela fora = principal == null || principal.Reiniciou(agora) ? null : principal;
                    Janela dentro = longa == null || longa == principal || longa.Reiniciou(agora) ? null : longa;
                    float cx = x + 30 * escala, cy = 28 * escala;
                    Arco(g, f, fora, velho, cx, cy, 21);
                    Arco(g, f, dentro, velho, cx, cy, 15.5f);
                    Centro(g, f, cx, cy, 13);

                    Texto(g, fora != null ? Textos.Percentual(fora) : "—", grande,
                        CorNumero(f, fora, velho, Tema.Texto), x + P(58), P(21), P(50), StringAlignment.Near);
                    string linha = longa != null && longa == principal
                        ? (longa.Duracao.TotalDays > 8 ? "mês" : "semana")
                        : dentro != null ? Textos.Percentual(dentro) : "—";
                    Texto(g, linha, pequena, CorNumero(f, dentro, velho, Tema.Apagado), x + P(58), P(37), P(50),
                        StringAlignment.Near);
                }
            }
        }

        void Arco(Graphics g, Fonte f, Janela j, bool velho, float cx, float cy, float raioBase)
        {
            float raio = raioBase * escala;
            RectangleF r = new RectangleF(cx - raio, cy - raio, 2 * raio, 2 * raio);
            using (Pen p = new Pen(Tema.Trilho, 3.5f * escala)) g.DrawEllipse(p, r);
            if (j == null || j.Percentual <= 0) return;
            Color cor = Tema.Uso(f, j.Percentual);
            if (velho) cor = Color.FromArgb(120, cor);
            using (Pen p = new Pen(cor, 3.5f * escala)) g.DrawArc(p, r, -90, 360 * Fracao(j));
        }

        void PintarLinha(Graphics g, DateTime agora)
        {
            using (Font numero = Letra(9.5f * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    Centro(g, f, x + 16 * escala, 10 * escala, 11);
                    RectangleF t = new RectangleF(x + P(28), P(8), P(56), P(4));
                    Pilula(g, Tema.Trilho, t);
                    if (j != null && j.Percentual > 0)
                    {
                        Color cor = Tema.Uso(f, j.Percentual);
                        if (velho) cor = Color.FromArgb(120, cor);
                        Pilula(g, cor, new RectangleF(t.X, t.Y, Math.Max(t.Height, t.Width * Fracao(j)), t.Height));
                    }
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero,
                        CorNumero(f, j, velho, Tema.Texto), x + P(90), P(10), P(36), StringAlignment.Near);
                }
            }
        }

        // ---- Temas Preenchido e Lateral ---------------------------------

        // Cor do serviço misturada ao fundo: o texto continua legível por cima.
        Color Tinta(Color cor)
        {
            float k = claro ? 0.24f : 0.32f;
            Color f = Tema.Fundo;
            return Color.FromArgb((int)(f.R + (cor.R - f.R) * k), (int)(f.G + (cor.G - f.G) * k),
                (int)(f.B + (cor.B - f.B) * k));
        }

        // Uma pílula por serviço; o fundo avança conforme o uso da sessão.
        void PintarPreenchido(Graphics g, DateTime agora)
        {
            using (Font grande = Letra(14 * escala, true))
            using (Font pequena = Letra(10 * escala, false))
            {
                int i = 0;
                float borda = Math.Max(1, (float)Math.Round(escala));
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;

                    RectangleF r = new RectangleF(x, 0, P(132), Height);
                    Encher(g, Tema.Borda, r, r.Height / 2);
                    r.Inflate(-borda, -borda);
                    Encher(g, Tema.Fundo, r, r.Height / 2);
                    if (j != null && j.Percentual > 0)
                    {
                        // Recorte reto no avanço; o contorno redondo continua suave.
                        g.SetClip(new RectangleF(r.X, r.Y, r.Width * Fracao(j), r.Height));
                        Color cor = velho ? Tema.Apagado : Tema.Uso(f, j.Percentual);
                        Encher(g, Tinta(cor), r, r.Height / 2);
                        g.ResetClip();
                    }

                    Centro(g, f, x + 20 * escala, 18 * escala, 15);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", grande,
                        CorNumero(f, j, velho, Tema.Texto), x + P(34), P(18), P(48), StringAlignment.Near);
                    if (j != null && j.Reinicio.HasValue)
                        Texto(g, Textos.Falta(j.Reinicio.Value - agora), pequena, claro ? Tema.Texto : Tema.Marcador,
                            x + P(76), P(18), P(44), StringAlignment.Far);
                }
            }
        }

        // Uma coluna por serviço, enchendo de baixo para cima.
        void PintarLateral(Graphics g, DateTime agora)
        {
            using (Font numero = Letra(9 * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    float cx = (17 + 26 * i++) * escala;
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    Centro(g, f, cx, 17 * escala, 14);
                    RectangleF t = new RectangleF(cx - 3.5f * escala, P(32), P(7), P(100));
                    Pilula(g, Tema.Trilho, t, t.Width / 2);
                    if (j != null && j.Percentual > 0)
                    {
                        Color cor = Tema.Uso(f, j.Percentual);
                        if (velho) cor = Color.FromArgb(120, cor);
                        float h = Math.Max(t.Width, t.Height * Fracao(j));
                        Pilula(g, cor, new RectangleF(t.X, t.Bottom - h, t.Width, h), t.Width / 2);
                    }
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero,
                        CorNumero(f, j, velho, Tema.Texto), cx - P(13), P(146), P(26), StringAlignment.Center);
                }
            }
        }

        // ---- Tema Espelhado ---------------------------------------------

        // Claude à esquerda, Codex à direita; as barras partem do centro.
        void PintarEspelhado(Graphics g, DateTime agora)
        {
            using (Font numero = Letra(11.5f * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    bool direita = i++ > 0;
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;

                    Centro(g, f, direita ? Width - 17 * escala : 17 * escala, 16 * escala, 14);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero, CorNumero(f, j, velho, Tema.Texto),
                        direita ? Width - P(64) : P(28), P(16), P(36),
                        direita ? StringAlignment.Near : StringAlignment.Far);

                    // Sozinho, o serviço usa a mesma metade, com folga na borda.
                    float fim = P(Dois ? Grupo - 6 : Grupo - 12);
                    float largura = fim - P(70);
                    RectangleF t = new RectangleF(direita ? Width - fim : P(70), P(13), largura, P(6));
                    Pilula(g, Tema.Trilho, t);
                    if (j != null && j.Percentual > 0)
                    {
                        Color cor = Tema.Uso(f, j.Percentual);
                        if (velho) cor = Color.FromArgb(120, cor);
                        float w = Math.Max(t.Height, t.Width * Fracao(j));
                        Pilula(g, cor, new RectangleF(direita ? t.X : t.Right - w, t.Y, w, t.Height));
                    }
                }
                if (i > 1)
                    using (SolidBrush b = new SolidBrush(Tema.Separador))
                        g.FillRectangle(b, Width / 2, P(7), Math.Max(1, (int)escala), P(18));
            }
        }

        // ---- Temas Sólido, Vidro e Empilhado vertical -------------------

        // Fundo na cor do serviço; texto branco nas duas opções de cor.
        void PintarSolido(Graphics g, DateTime agora)
        {
            using (Font grande = Letra(14 * escala, true))
            using (Font pequena = Letra(10 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;

                    // Tons escuros, para o branco continuar legível também nos alertas.
                    int nivel = j == null ? 0 : Textos.Nivel(j.Percentual);
                    int rgb = j == null || velho ? 0x5F6877 : nivel == 2 ? 0xC0352F : nivel == 1 ? 0x8A6500
                        : f == claude ? 0xB95233 : 0x147A5B;
                    Encher(g, Color.FromArgb(unchecked((int)0xFF000000) | rgb),
                        new RectangleF(x, 0, P(132), Height), Height / 2f);

                    Image logo = f == claude ? logoClaudeBranco : logoCodexBranco;
                    if (f.Situacao != Situacao.Ok || logo == null) Centro(g, f, x + 20 * escala, 18 * escala, 15);
                    else
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        float k = Math.Min(15f / logo.Width, 15f / logo.Height) * escala;
                        g.DrawImage(logo, x + 20 * escala - logo.Width * k / 2, 18 * escala - logo.Height * k / 2,
                            logo.Width * k, logo.Height * k);
                    }
                    Texto(g, j != null ? Textos.Percentual(j) : "—", grande, Color.White,
                        x + P(34), P(18), P(48), StringAlignment.Near);
                    if (j != null && j.Reinicio.HasValue)
                        Texto(g, Textos.Falta(j.Reinicio.Value - agora), pequena, Color.White,
                            x + P(76), P(18), P(44), StringAlignment.Far);
                }
            }
        }

        // Uma pílula por serviço, separadas por um vão.
        void PintarGemeos(Graphics g, DateTime agora)
        {
            float borda = Math.Max(1, (float)Math.Round(escala));
            using (Font grande = Letra(14 * escala, true))
            using (Font pequena = Letra(10 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;

                    RectangleF r = new RectangleF(x, 0, P(128), Height);
                    Encher(g, Tema.Borda, r, r.Height / 2);
                    r.Inflate(-borda, -borda);
                    Encher(g, Tema.Fundo, r, r.Height / 2);

                    Centro(g, f, x + 20 * escala, 18 * escala, 18);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", grande, CorNumero(f, j, velho, Tema.Texto),
                        x + P(36), P(13), P(48), StringAlignment.Near);
                    if (j != null && j.Reinicio.HasValue)
                        Texto(g, Textos.Falta(j.Reinicio.Value - agora), pequena, Tema.Apagado,
                            x + P(70), P(13), P(46), StringAlignment.Far);

                    RectangleF trilho = new RectangleF(x + P(36), P(24), P(80), P(4));
                    Encher(g, Tema.Trilho, trilho, trilho.Height / 2);
                    if (j != null && j.Percentual > 0)
                    {
                        trilho.Width = Math.Max(trilho.Height,
                            trilho.Width * (float)Math.Min(100, j.Percentual) / 100);
                        Encher(g, velho ? Tema.Apagado : Tema.Uso(f, j.Percentual), trilho, trilho.Height / 2);
                    }
                }
            }
        }

        // Um círculo por serviço: anel de uso, ícone e percentual.
        void PintarBolhas(Graphics g, DateTime agora)
        {
            float borda = Math.Max(1, (float)Math.Round(escala));
            using (Font numero = Letra(10 * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;

                    RectangleF r = new RectangleF(x, 0, Height, Height);
                    Encher(g, Tema.Borda, r, Height / 2f);
                    r.Inflate(-borda, -borda);
                    Encher(g, Tema.Fundo, r, r.Height / 2);

                    RectangleF anel = new RectangleF(x + 4.5f * escala, 4.5f * escala,
                        Height - 9 * escala, Height - 9 * escala);
                    using (Pen p = new Pen(Tema.Trilho, 3.5f * escala)) g.DrawEllipse(p, anel);
                    if (j != null && j.Percentual > 0)
                        using (Pen p = new Pen(velho ? Tema.Apagado : Tema.Uso(f, j.Percentual), 3.5f * escala))
                            g.DrawArc(p, anel, -90, 3.6f * (float)Math.Min(100, j.Percentual));

                    Centro(g, f, x + Height / 2f, 21 * escala, 15);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero, CorNumero(f, j, velho, Tema.Texto),
                        x, P(38), Height, StringAlignment.Center);
                }
            }
        }

        // Minimalistas: "puro", "sublinhado" e "marca" (o logo enche conforme o uso).
        void PintarMinimo(Graphics g, DateTime agora)
        {
            bool marca = config.Visual == "marca", sublinhado = config.Visual == "sublinhado";
            using (Font numero = Letra(14 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    string texto = j != null ? Textos.Percentual(j) : "—";
                    float cy = (sublinhado ? 16 : Altura / 2f) * escala;

                    if (marca) EncherLogo(g, f, x + 26 * escala, cy, 26, j, velho);
                    else Centro(g, f, x + 22 * escala, cy, 14);

                    int inicio = marca ? 44 : 33;
                    Texto(g, texto, numero, CorNumero(f, j, velho, Tema.Texto),
                        x + P(inicio), cy, P(Grupo - inicio), StringAlignment.Near);

                    if (!sublinhado) continue;
                    RectangleF trilho = new RectangleF(x + 15 * escala, 30 * escala, 64 * escala, 2 * escala);
                    Encher(g, Tema.Trilho, trilho, escala);
                    if (j == null || j.Percentual <= 0) continue;
                    trilho.Width = Math.Max(trilho.Height, trilho.Width * (float)Math.Min(100, j.Percentual) / 100f);
                    Encher(g, velho ? Tema.Apagado : Tema.Uso(f, j.Percentual), trilho, escala);
                }
            }
        }

        // Logo apagado, colorido de baixo para cima até o percentual usado.
        void EncherLogo(Graphics g, Fonte f, float cx, float cy, float tamanho, Janela j, bool velho)
        {
            Image logo = Logo(f);
            if (f.Situacao != Situacao.Ok || logo == null) { Centro(g, f, cx, cy, 14); return; }

            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            float k = Math.Min(tamanho / logo.Width, tamanho / logo.Height) * escala;
            RectangleF r = new RectangleF(cx - logo.Width * k / 2, cy - logo.Height * k / 2, logo.Width * k, logo.Height * k);
            Tingir(g, logo, r, Tema.Trilho);
            if (j == null || j.Percentual <= 0) return;

            float cheio = r.Height * (float)Math.Min(100, j.Percentual) / 100f;
            System.Drawing.Drawing2D.GraphicsState antes = g.Save();
            g.SetClip(new RectangleF(r.X, r.Bottom - cheio, r.Width, cheio), CombineMode.Intersect);
            Tingir(g, logo, r, velho ? Tema.Apagado : Tema.Uso(f, j.Percentual));
            g.Restore(antes);
        }

        // Desenha a forma do logo numa cor só, mantendo a transparência.
        static void Tingir(Graphics g, Image logo, RectangleF r, Color cor)
        {
            System.Drawing.Imaging.ColorMatrix m = new System.Drawing.Imaging.ColorMatrix(new float[][] {
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 0, 0 },
                new float[] { 0, 0, 0, 1, 0 },
                new float[] { cor.R / 255f, cor.G / 255f, cor.B / 255f, 0, 1 } });
            using (System.Drawing.Imaging.ImageAttributes a = new System.Drawing.Imaging.ImageAttributes())
            {
                a.SetColorMatrix(m);
                g.DrawImage(logo, new PointF[] { r.Location, new PointF(r.Right, r.Y), new PointF(r.X, r.Bottom) },
                    new RectangleF(0, 0, logo.Width, logo.Height), GraphicsUnit.Pixel, a);
            }
        }

        // Pílulas empilhadas, uma por serviço.
        void PintarTorre(Graphics g, DateTime agora)
        {
            float borda = Math.Max(1, (float)Math.Round(escala));
            using (Font grande = Letra(14 * escala, true))
            using (Font pequena = Letra(10 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int y = P(i++ * 42);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;

                    RectangleF r = new RectangleF(0, y, Width, P(36));
                    Encher(g, Tema.Borda, r, r.Height / 2);
                    r.Inflate(-borda, -borda);
                    Encher(g, Tema.Fundo, r, r.Height / 2);

                    Centro(g, f, 20 * escala, y + 18 * escala, 17);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", grande, CorNumero(f, j, velho, Tema.Texto),
                        P(36), y + P(18), P(48), StringAlignment.Near);
                    if (j != null && j.Reinicio.HasValue)
                        Texto(g, Textos.Falta(j.Reinicio.Value - agora), pequena, Tema.Apagado,
                            P(64), y + P(18), P(44), StringAlignment.Far);
                }
            }
        }

        // Pílula translúcida: o que está atrás aparece (sem desfoque).
        void PintarVidro(Graphics g, DateTime agora)
        {
            // ClearType exige fundo opaco.
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            float borda = Math.Max(1, (float)Math.Round(escala));
            RectangleF r = new RectangleF(borda / 2, borda / 2, Width - borda, Height - borda);
            Encher(g, Color.FromArgb(claro ? 215 : 165, Tema.Fundo), r, r.Height / 2);
            using (GraphicsPath caminho = Arredondado(r, r.Height / 2))
            using (Pen p = new Pen(Color.FromArgb(150, claro ? Color.White : Tema.Marcador), borda))
                g.DrawPath(p, caminho);

            using (Font numero = Letra(14 * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    Centro(g, f, x + 24 * escala, 18 * escala, 15);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero,
                        CorNumero(f, j, velho, Tema.Texto), x + P(39), P(18), P(50), StringAlignment.Near);
                }
            }
        }

        // Um serviço por linha.
        void PintarVertical(Graphics g, DateTime agora)
        {
            using (Font numero = Letra(14 * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    float meio = 20 + 36 * i++;
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    Centro(g, f, 20 * escala, meio * escala, 15);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero,
                        CorNumero(f, j, velho, Tema.Texto), P(30), P(meio), P(42), StringAlignment.Far);
                }
                if (i > 1)
                    using (SolidBrush b = new SolidBrush(Tema.Separador))
                        g.FillRectangle(b, P(14), P(38), Width - P(28), Math.Max(1, (int)escala));
            }
        }

        // ---- Temas Gomos, Contorno e Relógio ----------------------------

        // Anel em 10 pedaços: cada um vale 10% da sessão.
        void PintarGomos(Graphics g, DateTime agora)
        {
            using (Font numero = Letra(14 * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    int cheios = j == null ? 0 : (int)Math.Round(Math.Min(100.0, (double)j.Percentual) / 10,
                        MidpointRounding.AwayFromZero);
                    if (j != null && j.Percentual > 0 && cheios == 0) cheios = 1;

                    float d = 27 * escala;
                    RectangleF r = new RectangleF(x + 22 * escala - d / 2, 18 * escala - d / 2, d, d);
                    using (Pen trilho = new Pen(Tema.Trilho, 2.6f * escala))
                    using (Pen cheio = new Pen(CorNumero(f, j, velho, Tema.Uso(f, j == null ? 0 : j.Percentual)), 2.6f * escala))
                        for (int k = 0; k < 10; k++)
                            g.DrawArc(k < cheios ? cheio : trilho, r, -90 + k * 36 + 5, 26);
                    Centro(g, f, x + 22 * escala, 18 * escala, 13);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero,
                        CorNumero(f, j, velho, Tema.Texto), x + P(43), P(18), P(52), StringAlignment.Near);
                }
            }
        }

        // Uma pílula por serviço; a borda enche conforme o uso.
        void PintarContorno(Graphics g, DateTime agora)
        {
            float borda = 2.6f * escala;
            using (Font numero = Letra(14 * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;

                    RectangleF r = new RectangleF(x + borda / 2, borda / 2, P(96) - borda, Height - borda);
                    Encher(g, Tema.Fundo, r, r.Height / 2);
                    using (GraphicsPath trilho = Volta(r))
                    using (Pen p = new Pen(Tema.Trilho, borda))
                        g.DrawPath(p, trilho);
                    float parte = j == null ? 0 : (float)Math.Min(100.0, (double)j.Percentual) / 100f;
                    if (parte > 0)
                        using (GraphicsPath caminho = Volta(r))
                        using (Pen p = new Pen(CorNumero(f, j, velho, Tema.Uso(f, j == null ? 0 : j.Percentual)), borda))
                        {
                            caminho.Flatten(null, 0.1f);
                            PointF[] pts = caminho.PathPoints;
                            float total = 0;
                            for (int k = 1; k < pts.Length; k++) total += Distancia(pts[k - 1], pts[k]);
                            float resta = total * parte;
                            using (GraphicsPath trecho = new GraphicsPath())
                            {
                                for (int k = 1; k < pts.Length && resta > 0; k++)
                                {
                                    float d = Distancia(pts[k - 1], pts[k]);
                                    if (d <= 0) continue;
                                    float t = Math.Min(1, resta / d);
                                    trecho.AddLine(pts[k - 1], new PointF(
                                        pts[k - 1].X + (pts[k].X - pts[k - 1].X) * t,
                                        pts[k - 1].Y + (pts[k].Y - pts[k - 1].Y) * t));
                                    resta -= d;
                                }
                                p.LineJoin = LineJoin.Round;
                                p.StartCap = p.EndCap = LineCap.Round;
                                g.DrawPath(p, trecho);
                            }
                        }

                    Centro(g, f, x + 24 * escala, 20 * escala, 15);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero,
                        CorNumero(f, j, velho, Tema.Texto), x + P(39), P(20), P(48), StringAlignment.Near);
                }
            }
        }

        // Contorno da pílula, do topo ao centro, no sentido horário.
        static GraphicsPath Volta(RectangleF r)
        {
            float d = r.Height;
            GraphicsPath c = new GraphicsPath();
            c.AddLine(r.X + r.Width / 2, r.Y, r.Right - d / 2, r.Y);
            c.AddArc(r.Right - d, r.Y, d, d, -90, 180);
            c.AddLine(r.Right - d / 2, r.Bottom, r.X + d / 2, r.Bottom);
            c.AddArc(r.X, r.Y, d, d, 90, 180);
            c.AddLine(r.X + d / 2, r.Y, r.X + r.Width / 2, r.Y);
            return c;
        }

        static float Distancia(PointF a, PointF b)
        {
            float dx = b.X - a.X, dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        // Anel: quanto da janela ainda falta até renovar. Número: uso.
        void PintarRelogio(Graphics g, DateTime agora)
        {
            using (Font grande = Letra(14 * escala, true))
            using (Font pequena = Letra(9 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    bool temHora = j != null && j.Reinicio.HasValue;

                    float falta = 0;
                    if (temHora)
                    {
                        if (j.Duracao.TotalSeconds > 0)
                            falta = (float)Math.Max(0, Math.Min(1,
                                (j.Reinicio.Value - agora).TotalSeconds / j.Duracao.TotalSeconds));
                    }
                    float d = 29 * escala;
                    RectangleF r = new RectangleF(x + 24 * escala - d / 2, 20 * escala - d / 2, d, d);
                    using (Pen p = new Pen(Tema.Trilho, 2.6f * escala)) g.DrawEllipse(p, r);
                    if (falta > 0)
                        using (Pen p = new Pen(velho ? Tema.Marcador : Tema.Uso(f, 0), 2.6f * escala))
                            g.DrawArc(p, r, -90, 360 * falta);
                    Centro(g, f, x + 24 * escala, 20 * escala, 14);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", grande,
                        CorNumero(f, j, velho, Tema.Texto), x + P(46), P(14), P(78), StringAlignment.Near);
                    if (temHora)
                        Texto(g, "volta " + Textos.Falta(j.Reinicio.Value - agora), pequena,
                            Tema.Apagado, x + P(46), P(29), P(80), StringAlignment.Near);
                }
            }
        }

        // ---- Temas Saldo e Micro ----------------------------------------

        // Quanto ainda resta da sessão.
        void PintarSaldo(Graphics g, DateTime agora)
        {
            using (Font grande = Letra(16 * escala, true))
            using (Font pequena = Letra(10 * escala, false))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    Centro(g, f, x + 22 * escala, 18 * escala, 15);
                    string resta = j == null ? "—"
                        : Math.Max(0, 100 - (int)Math.Round(j.Percentual, MidpointRounding.AwayFromZero)) + "%";
                    Color cor = j == null || velho ? Tema.Apagado : Tema.Uso(f, j.Percentual);
                    Texto(g, resta, grande, cor, x + P(36), P(18), P(56), StringAlignment.Near);
                    if (j != null)
                        Texto(g, "livre", pequena, Tema.Apagado, x + P(40) + (int)Math.Ceiling(g.MeasureString(resta, grande,
                            PointF.Empty, StringFormat.GenericTypographic).Width), P(19), P(36), StringAlignment.Near);
                }
            }
        }

        // Só ícone e barrinha de uso, sem números.
        void PintarMicro(Graphics g, DateTime agora)
        {
            int i = 0;
            foreach (Fonte f in Visiveis())
            {
                int x = P(i++ * Grupo);
                Janela principal, longa;
                bool velho = Separar(f, agora, out principal, out longa);
                Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                Centro(g, f, x + 24 * escala, 12 * escala, 13);
                RectangleF t = new RectangleF(x + 11 * escala, 22 * escala, 26 * escala, 3.5f * escala);
                Pilula(g, Tema.Trilho, t);
                if (j != null && j.Percentual > 0)
                {
                    float largura = t.Width * (float)Math.Min(100.0, j.Percentual) / 100f;
                    Pilula(g, velho ? Tema.Apagado : Tema.Uso(f, j.Percentual),
                        new RectangleF(t.X, t.Y, Math.Max(t.Height, largura), t.Height));
                }
            }
        }

        // Colado no topo da tela: ícone e uso da sessão.
        void PintarEntalhe(Graphics g, DateTime agora)
        {
            using (Font numero = Letra(13 * escala, true))
            {
                int i = 0;
                foreach (Fonte f in Visiveis())
                {
                    int x = P(i++ * Grupo);
                    Janela principal, longa;
                    bool velho = Separar(f, agora, out principal, out longa);
                    Janela j = principal == null || principal.Reiniciou(agora) ? null : principal;
                    Centro(g, f, x + 22 * escala, 16 * escala, 14);
                    Texto(g, j != null ? Textos.Percentual(j) : "—", numero,
                        CorNumero(f, j, velho, Tema.Texto), x + P(36), P(16), P(48), StringAlignment.Near);
                }
            }
        }

        // Posições fixas: nada se desloca quando o percentual muda.
        void Indicador(Graphics g, Font valor, Font rotulo, Fonte f, Janela j, string titulo, int x, DateTime agora)
        {
            int w = P(62);
            bool tem = j != null && !j.Reiniciou(agora);
            bool velho = f.Situacao != Situacao.Ok ||
                (f.Leitura != null && agora - f.Leitura.Quando > TimeSpan.FromMinutes(30));

            Texto(g, titulo, rotulo, Tema.Apagado, x, P(13), P(20), StringAlignment.Near);
            Texto(g, tem ? Textos.Percentual(j) : "—", valor, !tem || velho ? Tema.Apagado : Tema.Texto,
                x, P(12), w, StringAlignment.Far);

            RectangleF t = new RectangleF(x, P(22), w, P(3));
            Pilula(g, Tema.Trilho, t);
            if (!tem) return;
            if (j.Percentual > 0)
            {
                Color cor = Tema.Uso(f, j.Percentual);
                if (velho) cor = Color.FromArgb(120, cor);
                Pilula(g, cor, new RectangleF(t.X, t.Y, Math.Max(t.Height, t.Width * Fracao(j)), t.Height));
            }
            double? m = j.Marcador(agora);
            if (!m.HasValue) return;
            float l = Math.Max(1, (float)Math.Round(1.5f * escala));
            float mx = Math.Max(t.X, Math.Min(t.Right - l, t.X + t.Width * (float)m.Value - l / 2));
            using (SolidBrush b = new SolidBrush(Tema.Marcador))
                g.FillRectangle(b, (float)Math.Round(mx), t.Y - P(2), l, t.Height + P(4));
        }
    }
}

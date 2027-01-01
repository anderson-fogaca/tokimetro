// Janela sem borda, com transparência por pixel, que não rouba o foco.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Tokimetro
{
    abstract class Camada : Form
    {
        protected static readonly bool NoWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

        [StructLayout(LayoutKind.Sequential)] struct Ponto { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct Tamanho { public int Cx, Cy; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct Mistura { public byte Op, Flags, Alfa, Formato; }

        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr destino, ref Ponto pos,
            ref Tamanho tam, IntPtr origem, ref Ponto posOrigem, int chave, ref Mistura m, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);

        public const float Opacidade = 0.95f;

        protected float escala = 1f;
        float aparecimento = 1f;
        Bitmap quadro;

        protected Camada()
        {
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams p = base.CreateParams;
                p.ExStyle |= 0x80 | 0x08000000;                 // fora do Alt+Tab, sem ativação
                if (NoWindows) p.ExStyle |= 0x80000;            // camada com alfa
                return p;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0021) { m.Result = new IntPtr(3); return; }    // WM_MOUSEACTIVATE: não ativar
            base.WndProc(ref m);
        }

        public int P(float v) { return (int)Math.Round(v * escala); }

        // 0 a 1: usado pela transição do painel.
        public float Aparecimento
        {
            get { return aparecimento; }
            set { aparecimento = value; Aplicar(); }
        }

        protected abstract void Pintar(Graphics g);

        public void Redesenhar()
        {
            if (Width <= 0 || Height <= 0) return;
            Bitmap b = new Bitmap(Width, Height, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;   // só há texto sobre fundo opaco
                Pintar(g);
            }
            if (quadro != null) quadro.Dispose();
            quadro = b;
            Aplicar();
        }

        void Aplicar()
        {
            if (quadro == null || !IsHandleCreated) return;
            if (!NoWindows) { Invalidate(); return; }
            IntPtr tela = GetDC(IntPtr.Zero), dc = CreateCompatibleDC(tela), bmp = IntPtr.Zero, antigo = IntPtr.Zero;
            try
            {
                bmp = quadro.GetHbitmap(Color.FromArgb(0));
                antigo = SelectObject(dc, bmp);
                Ponto pos = new Ponto(); pos.X = Left; pos.Y = Top;
                Ponto zero = new Ponto();
                Tamanho tam = new Tamanho(); tam.Cx = quadro.Width; tam.Cy = quadro.Height;
                Mistura m = new Mistura();
                m.Alfa = (byte)Math.Round(255 * Opacidade * aparecimento);
                m.Formato = 1;
                UpdateLayeredWindow(Handle, tela, ref pos, ref tam, dc, ref zero, 0, ref m, 2);
            }
            finally
            {
                if (antigo != IntPtr.Zero) SelectObject(dc, antigo);
                if (bmp != IntPtr.Zero) DeleteObject(bmp);
                DeleteDC(dc);
                ReleaseDC(IntPtr.Zero, tela);
            }
        }

        // Fora do Windows (testes de desenho).
        protected override void OnPaint(PaintEventArgs e)
        {
            if (!NoWindows && quadro != null) e.Graphics.DrawImageUnscaled(quadro, 0, 0);
        }

        // ---- Desenho comum ---------------------------------------------

        protected static Font Letra(float px, bool forte)
        {
            return new Font(forte ? "Segoe UI Semibold" : "Segoe UI", px, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public static GraphicsPath Arredondado(RectangleF r, float raio)
        {
            float d = Math.Max(0.1f, Math.Min(raio * 2, Math.Min(r.Width, r.Height)));
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        protected static void Encher(Graphics g, Color cor, RectangleF r, float raio)
        {
            using (GraphicsPath p = Arredondado(r, raio))
            using (SolidBrush b = new SolidBrush(cor)) g.FillPath(b, p);
        }

        // Fundo com borda de 1 px, contida no tamanho da janela.
        protected void Capsula(Graphics g, float raio)
        {
            float borda = Math.Max(1, (float)Math.Round(escala));
            RectangleF r = new RectangleF(0, 0, Width, Height);
            Encher(g, Tema.Borda, r, raio);
            r.Inflate(-borda, -borda);
            Encher(g, Tema.Fundo, r, raio - borda);
        }

        // Aba presa à borda da tela: cantos retos em cima, redondos embaixo.
        protected void Aba(Graphics g, float raio)
        {
            float borda = Math.Max(1, (float)Math.Round(escala));
            // O topo do retângulo arredondado fica fora da janela.
            RectangleF r = new RectangleF(0, -raio, Width, Height + raio);
            Encher(g, Tema.Borda, r, raio);
            r.Inflate(-borda, -borda);
            Encher(g, Tema.Fundo, r, raio - borda);
        }

        // Aba presa à lateral: cantos retos na borda da tela.
        protected void AbaLateral(Graphics g, float raio, bool esquerda)
        {
            float borda = Math.Max(1, (float)Math.Round(escala));
            RectangleF r = new RectangleF(esquerda ? -raio : 0, 0, Width + raio, Height);
            Encher(g, Tema.Borda, r, raio);
            r.Inflate(-borda, -borda);
            Encher(g, Tema.Fundo, r, raio - borda);
        }

        protected static void Texto(Graphics g, string t, Font f, Color c, float x, float meio, float largura,
            StringAlignment alinhar)
        {
            using (StringFormat s = new StringFormat(StringFormat.GenericTypographic))
            using (SolidBrush b = new SolidBrush(c))
            {
                s.Alignment = alinhar;
                s.LineAlignment = StringAlignment.Center;
                s.FormatFlags |= StringFormatFlags.NoWrap;
                s.Trimming = StringTrimming.EllipsisCharacter;
                float h = f.Size * 1.6f;
                g.DrawString(t, f, b, new RectangleF(x, meio - h / 2, largura, h), s);
            }
        }
    }

    static class Tema
    {
        // O menu é sempre escuro.
        public static readonly Color TextoMenu = Color.FromArgb(0xF0, 0xF2, 0xF5);

        public static Color Fundo, Borda, Separador, Claude, Codex, Texto, Apagado, Trilho,
            Marcador, Amarelo, Vermelho;

        static Tema() { Aplicar(false); }

        static Color Rgb(int v) { return Color.FromArgb(unchecked((int)0xFF000000) | v); }

        public static void Aplicar(bool claro) { Aplicar(claro, ""); }

        public static void Aplicar(bool claro, string paleta)
        {
            // Paletas trazem as próprias cores e ignoram o "claro".
            if (paleta == "meianoite")
            {
                Definir(0x0E1630, 0x304270, 0x283660, 0xFF9670, 0x60DECD, 0xEAF0FF, 0x8C9AC0, 0x26345C, 0xC4D0F0, 0xE8C24A, 0xFF6B6B);
                return;
            }
            if (paleta == "papel")
            {
                Definir(0xF4EDDE, 0xD4C8B0, 0xDDD2BC, 0xAA4A28, 0x286E52, 0x342A1E, 0x6E624E, 0xE0D5BE, 0x52483A, 0x7D5B00, 0xB3302A);
                return;
            }
            if (paleta == "contraste")
            {
                Definir(0x000000, 0xFFFFFF, 0x8A8A8A, 0xFFA600, 0x00E5FF, 0xFFFFFF, 0xD0D0D0, 0x4A4A4A, 0xFFFFFF, 0xFFE500, 0xFF4D4D);
                return;
            }
            if (paleta == "nevoa")
            {
                Definir(0xE8EEF4, 0xC4CEDA, 0xCDD7E2, 0xB05232, 0x246496, 0x1E2A3A, 0x556274, 0xD0DAE6, 0x3A475A, 0x7D5B00, 0xB3302A);
                return;
            }
            if (paleta == "grafite")
            {
                Definir(0x1E1F22, 0x3E4045, 0x36383D, 0xC8CAD0, 0x8C9098, 0xDEE0E4, 0x8C9098, 0x383A3F, 0xF0F2F5, 0xE8C24A, 0xE55B55);
                return;
            }
            Fundo = Rgb(claro ? 0xF8F9FB : 0x0A0C0F);
            Borda = Rgb(claro ? 0xC8CCD4 : 0x454951);
            Separador = Rgb(claro ? 0xD2D5DC : 0x363B43);
            Claude = Rgb(claro ? 0xB95233 : 0xE2A68B);
            Codex = Rgb(claro ? 0x147A5B : 0x50C9A0);
            Texto = Rgb(claro ? 0x14161C : 0xF0F2F5);
            Apagado = Rgb(claro ? 0x5F6877 : 0x8D95A3);
            Trilho = Rgb(claro ? 0xE0E3E9 : 0x303641);
            Marcador = Rgb(claro ? 0x3C4350 : 0xCBD1DA);
            Amarelo = Rgb(claro ? 0x8A6500 : 0xE8C24A);
            Vermelho = Rgb(claro ? 0xC0352F : 0xE55B55);
        }

        static void Definir(int fundo, int borda, int separador, int claude, int codex, int texto,
            int apagado, int trilho, int marcador, int amarelo, int vermelho)
        {
            Fundo = Rgb(fundo); Borda = Rgb(borda); Separador = Rgb(separador);
            Claude = Rgb(claude); Codex = Rgb(codex); Texto = Rgb(texto); Apagado = Rgb(apagado);
            Trilho = Rgb(trilho); Marcador = Rgb(marcador); Amarelo = Rgb(amarelo); Vermelho = Rgb(vermelho);
        }

        // Bandeja: fica na barra de tarefas, não segue a cor do widget.
        public static Color UsoBandeja(Fonte f, double percentual)
        {
            int n = Textos.Nivel(percentual);
            return Rgb(n == 2 ? 0xE55B55 : n == 1 ? 0xE8C24A : f.Chave == "claude" ? 0xE2A68B : 0x50C9A0);
        }

        public static Color Servico(Fonte f) { return f.Chave == "claude" ? Claude : Codex; }

        public static Color Uso(Fonte f, double percentual)
        {
            int n = Textos.Nivel(percentual);
            return n == 2 ? Vermelho : n == 1 ? Amarelo : Servico(f);
        }
    }
}

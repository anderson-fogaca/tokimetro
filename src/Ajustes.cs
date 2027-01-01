// Tela de configurações, desenhada com as cores do widget.
// Lê e aciona os próprios itens do menu, então tema novo no menu aparece aqui.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Tokimetro
{
    class Ajustes : Form
    {
        const int Largura = 540, Margem = 20, Vao = 6, LinhaAlta = 30, Topo = 52;

        class Alvo
        {
            public Rectangle R;
            public ToolStripItem Item;      // nulo: botão de fechar
            public int Tipo;                // 0 fechar, 1 tema, 2 cor, 3 opção, 4 botão
        }

        readonly List<Alvo> alvos = new List<Alvo>();
        readonly Action marcar;
        readonly ToolStripItemCollection temas, cores;
        readonly ToolStripMenuItem[] opcoes;
        readonly ToolStripItem[] botoes;
        float escala = 1;
        int sobre = -1, foco = -1, yTema, yCor, yOpcoes, altura;
        Point? arrasto;

        public Ajustes(Action marcar, ToolStripItemCollection temas, ToolStripItemCollection cores,
            ToolStripMenuItem[] opcoes, ToolStripItem[] botoes)
        {
            this.marcar = marcar;
            this.temas = temas;
            this.cores = cores;
            this.opcoes = opcoes;
            this.botoes = botoes;
            Text = "Tokímetro - Configurações";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            KeyPreview = true;
            TopMost = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { }
        }

        int P(float v) { return (int)Math.Round(v * escala); }

        // Calcula posições e tamanho para a escala do monitor.
        public void Montar(float nova)
        {
            escala = nova;
            alvos.Clear();
            marcar();
            alvos.Add(new Alvo { R = new Rectangle(P(Largura - 44), P(12), P(28), P(28)), Tipo = 0 });
            int y = Topo;
            yTema = y; y = Grade(temas, 4, 1, y + 24);
            yCor = y + 8; y = Grade(cores, 4, 2, y + 32);
            yOpcoes = y + 8; y = Grade(opcoes, 2, 3, y + 32);
            y = Grade(botoes, 3, 4, y + 12);
            altura = y + Margem - Vao;
            ClientSize = new Size(P(Largura), P(altura));
            using (GraphicsPath c = Contorno(new Rectangle(0, 0, Width, Height), P(14)))
                Region = new Region(c);
            Invalidate();
        }

        int Grade(System.Collections.IList itens, int colunas, int tipo, int y)
        {
            float w = (Largura - 2 * Margem - (colunas - 1) * Vao) / (float)colunas;
            for (int i = 0; i < itens.Count; i++)
                alvos.Add(new Alvo
                {
                    R = new Rectangle(P(Margem + (i % colunas) * (w + Vao)),
                        P(y + (i / colunas) * (LinhaAlta + Vao)), P(w), P(LinhaAlta)),
                    Item = (ToolStripItem)itens[i],
                    Tipo = tipo
                });
            return y + (itens.Count + colunas - 1) / colunas * (LinhaAlta + Vao);
        }

        internal static GraphicsPath Contorno(RectangleF r, float raio)
        {
            GraphicsPath c = new GraphicsPath();
            float d = Math.Max(1, Math.Min(raio * 2, Math.Min(r.Width, r.Height)));
            c.AddArc(r.X, r.Y, d, d, 180, 90);
            c.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            c.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            c.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            c.CloseFigure();
            return c;
        }

        static void Encher(Graphics g, Color cor, RectangleF r, float raio)
        {
            using (GraphicsPath c = Contorno(r, raio))
            using (Brush b = new SolidBrush(cor)) g.FillPath(b, c);
        }

        internal static void Riscar(Graphics g, Color cor, float largura, RectangleF r, float raio)
        {
            using (GraphicsPath c = Contorno(r, raio))
            using (Pen p = new Pen(cor, largura)) g.DrawPath(p, c);
        }

        Font Letras(float px, bool forte)
        {
            return new Font(forte ? "Segoe UI Semibold" : "Segoe UI", px * escala, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        internal static void Escrever(Graphics g, string texto, Font f, Color cor, RectangleF r, StringAlignment alinhar)
        {
            using (Brush b = new SolidBrush(cor))
            using (StringFormat s = new StringFormat(StringFormatFlags.NoWrap))
            {
                s.Alignment = alinhar;
                s.LineAlignment = StringAlignment.Center;
                s.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(texto, f, b, r, s);
            }
        }

        // Fundo de cada paleta, para a amostra ao lado do nome.
        static Color Amostra(string nome)
        {
            switch (nome)
            {
                case "Claro": return Color.FromArgb(0xF8, 0xF9, 0xFB);
                case "Meia-noite": return Color.FromArgb(0x30, 0x42, 0x70);
                case "Papel": return Color.FromArgb(0xF4, 0xED, 0xDE);
                case "Alto contraste": return Color.FromArgb(0xFF, 0xA6, 0x00);
                case "Grafite": return Color.FromArgb(0x8C, 0x90, 0x98);
                case "Névoa": return Color.FromArgb(0xC4, 0xD6, 0xE8);
                case "Igual ao Windows": return Color.FromArgb(0x00, 0x78, 0xD4);
                default: return Color.FromArgb(0x0A, 0x0C, 0x0F);
            }
        }

        protected override void OnPaint(PaintEventArgs e) { Desenhar(e.Graphics); }

        public void Desenhar(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.Clear(Tema.Fundo);
            float fio = Math.Max(1, (float)Math.Round(escala));
            Riscar(g, Tema.Borda, fio, new RectangleF(fio / 2, fio / 2, P(Largura) - fio, P(altura) - fio), P(14));

            using (Font titulo = Letras(16, true))
            using (Font secao = Letras(12, true))
            using (Font normal = Letras(12, false))
            {
                Escrever(g, "Configurações", titulo, Tema.Texto,
                    new RectangleF(P(Margem), P(10), P(300), P(32)), StringAlignment.Near);
                using (Pen p = new Pen(Tema.Separador, fio)) g.DrawLine(p, P(Margem), P(Topo - 6), P(Largura - Margem), P(Topo - 6));
                Secao(g, secao, "Tema", yTema);
                Secao(g, secao, "Cor", yCor);
                Secao(g, secao, "Opções", yOpcoes);

                for (int i = 0; i < alvos.Count; i++)
                {
                    Alvo a = alvos[i];
                    RectangleF r = a.R;
                    bool realce = i == sobre;
                    ToolStripMenuItem m = a.Item as ToolStripMenuItem;
                    bool marcado = m != null && m.Checked, ativo = a.Item == null || a.Item.Enabled;
                    Color texto = ativo ? Tema.Texto : Tema.Apagado;

                    if (a.Tipo == 0)
                    {
                        if (realce) Encher(g, Tema.Trilho, r, P(8));
                        using (Pen p = new Pen(Tema.Apagado, 1.5f * escala))
                        {
                            g.DrawLine(p, r.X + P(9), r.Y + P(9), r.Right - P(9), r.Bottom - P(9));
                            g.DrawLine(p, r.Right - P(9), r.Y + P(9), r.X + P(9), r.Bottom - P(9));
                        }
                    }
                    else if (a.Tipo == 3)
                    {
                        if (realce && ativo) Encher(g, Tema.Trilho, r, P(8));
                        Escrever(g, a.Item.Text, normal, texto,
                            new RectangleF(r.X + P(8), r.Y, r.Width - P(52), r.Height), StringAlignment.Near);
                        // Chave liga/desliga: posição e cor mostram o estado.
                        RectangleF chave = new RectangleF(r.Right - P(40), r.Y + (r.Height - P(18)) / 2, P(32), P(18));
                        Encher(g, marcado ? (ativo ? Tema.Claude : Tema.Apagado) : Tema.Trilho, chave, chave.Height / 2);
                        if (!marcado) Riscar(g, Tema.Apagado, fio, chave, chave.Height / 2);
                        float d = P(12), x = marcado ? chave.Right - d - P(3) : chave.X + P(3);
                        using (Brush b = new SolidBrush(marcado ? Tema.Fundo : Tema.Apagado))
                            g.FillEllipse(b, x, chave.Y + (chave.Height - d) / 2, d, d);
                    }
                    else
                    {
                        if (realce && ativo) Encher(g, Tema.Trilho, r, P(8));
                        Riscar(g, marcado ? Tema.Claude : Tema.Separador, marcado ? 2 * escala : fio, r, P(8));
                        RectangleF t = r;
                        if (a.Tipo == 2)
                        {
                            float d = P(12);
                            RectangleF bola = new RectangleF(r.X + P(7), r.Y + (r.Height - d) / 2, d, d);
                            using (Brush b = new SolidBrush(Amostra(a.Item.Text))) g.FillEllipse(b, bola);
                            using (Pen p = new Pen(Tema.Apagado, fio)) g.DrawEllipse(p, bola);
                            t = new RectangleF(r.X + P(22), r.Y, r.Width - P(22), r.Height);
                        }
                        Escrever(g, a.Item.Text, normal, texto, t,
                            a.Tipo == 2 ? StringAlignment.Near : StringAlignment.Center);
                    }

                    if (i == foco)      // foco do teclado
                        using (Pen p = new Pen(Tema.Texto, fio))
                        {
                            p.DashStyle = DashStyle.Dot;
                            g.DrawRectangle(p, a.R.X + P(2), a.R.Y + P(2), a.R.Width - P(4), a.R.Height - P(4));
                        }
                }
            }
        }

        void Secao(Graphics g, Font f, string texto, int y)
        {
            Escrever(g, texto, f, Tema.Apagado, new RectangleF(P(Margem), P(y), P(200), P(20)), StringAlignment.Near);
        }

        int Em(Point p)
        {
            for (int i = 0; i < alvos.Count; i++) if (alvos[i].R.Contains(p)) return i;
            return -1;
        }

        void Acionar(int i)
        {
            if (i < 0 || i >= alvos.Count) return;
            if (alvos[i].Item == null) { Close(); return; }
            alvos[i].Item.PerformClick();
            marcar();
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Em(e.Location) < 0 && e.Y < P(Topo)) arrasto = e.Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (arrasto.HasValue)
            {
                Location = new Point(Left + e.X - arrasto.Value.X, Top + e.Y - arrasto.Value.Y);
                return;
            }
            int i = Em(e.Location);
            if (i == sobre) return;
            sobre = i;
            Cursor = i >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (arrasto.HasValue) { arrasto = null; return; }
            if (e.Button == MouseButtons.Left) Acionar(Em(e.Location));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            sobre = -1;
            Invalidate();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys tecla)
        {
            int n = alvos.Count;
            if (tecla == Keys.Escape) Close();
            else if (tecla == Keys.Tab || tecla == Keys.Right || tecla == Keys.Down) foco = (foco + 1) % n;
            else if (tecla == (Keys.Shift | Keys.Tab) || tecla == Keys.Left || tecla == Keys.Up) foco = (foco <= 0 ? n : foco) - 1;
            else if (tecla == Keys.Enter || tecla == Keys.Space) Acionar(foco);
            else return base.ProcessCmdKey(ref msg, tecla);
            Invalidate();
            return true;
        }
    }
}

// Painel de detalhes aberto ao passar o mouse.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Tokimetro
{
    class Painel : Camada
    {
        const int Largura = 430, Cabecalho = 46, Bloco = 56, Rodape = 38, Margem = 14;

        readonly Func<IList<Fonte>> fontes;
        public Action Atualizar, Configurar, Ajustar;
        int sobre, pressionado; // 0 nada, 1 atualizar, 2 configurações
        bool confirmado;
        readonly System.Windows.Forms.Timer confirmacao = new System.Windows.Forms.Timer();

        public Painel(Func<IList<Fonte>> fontes)
        {
            this.fontes = fontes;
            Text = "Tokímetro - detalhes";
            confirmacao.Interval = 1500;
            confirmacao.Tick += delegate { confirmacao.Stop(); confirmado = false; Redesenhar(); };
        }

        // Marca visual de que a atualização pedida terminou bem.
        public void Confirmar()
        {
            confirmado = true;
            confirmacao.Stop();
            confirmacao.Start();
            Redesenhar();
        }

        int Blocos()
        {
            int n = 1;
            foreach (Fonte f in fontes()) if (f.Leitura != null) n = Math.Max(n, f.Leitura.Janelas.Count);
            return n;
        }

        public Size Medir(float nova)
        {
            escala = nova;
            return new Size(P(Largura), P(Cabecalho + Blocos() * Bloco + Rodape));
        }

        Rectangle BotaoAtualizar { get { return new Rectangle(P(Margem - 4), Height - P(32), P(100), P(24)); } }
        Rectangle BotaoConfigurar { get { return new Rectangle(Width - P(Margem - 4 + 112), Height - P(32), P(112), P(24)); } }

        protected override void Pintar(Graphics g)
        {
            Capsula(g, 14 * escala);
            DateTime agora = DateTime.Now;
            IList<Fonte> lista = fontes();
            using (Font forte = Letra(12 * escala, true))
            using (Font normal = Letra(11 * escala, false))
            {
                float coluna = (float)Width / Math.Max(1, lista.Count);
                bool lendo = false;
                for (int c = 0; c < lista.Count; c++)
                {
                    Fonte f = lista[c];
                    lendo |= f.Consultando;
                    float x = c * coluna + P(Margem), w = coluna - 2 * P(Margem);
                    if (c > 0)
                        using (SolidBrush b = new SolidBrush(Tema.Separador))
                            g.FillRectangle(b, c * coluna, P(12), Math.Max(1, P(1)), Height - P(12 + Rodape + 6));

                    Texto(g, f.Nome, forte, Tema.Servico(f), x, P(17), w, StringAlignment.Near);
                    Texto(g, Estado(f, agora), normal, f.Situacao == Situacao.Ok ? Tema.Apagado : Tema.Amarelo,
                        x, P(33), w, StringAlignment.Near);

                    if (f.Leitura == null)
                    {
                        Texto(g, "Sem dados ainda", normal, Tema.Apagado, x, P(Cabecalho + 14), w, StringAlignment.Near);
                        continue;
                    }
                    for (int i = 0; i < f.Leitura.Janelas.Count; i++)
                    {
                        Janela j = f.Leitura.Janelas[i];
                        int y = Cabecalho + i * Bloco;
                        bool virou = j.Reiniciou(agora);
                        bool velho = f.Situacao != Situacao.Ok || agora - f.Leitura.Quando > TimeSpan.FromMinutes(30);
                        Texto(g, Textos.Titulo(j), forte, Tema.Texto, x, P(y + 10), w, StringAlignment.Near);
                        Texto(g, virou ? "—" : Textos.Percentual(j), forte,
                            virou || velho ? Tema.Apagado : Tema.Uso(f, j.Percentual), x, P(y + 10), w, StringAlignment.Far);
                        string l1, l2;
                        if (virou) { l1 = "Período reiniciou"; l2 = "Aguardando nova leitura"; }
                        else if (!j.Reinicio.HasValue) { l1 = "Sem uso no período"; l2 = "Renovação não informada"; }
                        else
                        {
                            l1 = Textos.Agora(j, agora).Replace("Agora:", "Decorrido:");
                            l2 = "Renova " + Textos.Data(j.Reinicio.Value);
                        }
                        Texto(g, l1, normal, Tema.Apagado, x, P(y + 26), w, StringAlignment.Near);
                        Texto(g, l2, normal, Tema.Apagado, x, P(y + 40), w, StringAlignment.Near);
                    }
                }

                using (SolidBrush b = new SolidBrush(Tema.Separador))
                    g.FillRectangle(b, P(Margem), Height - P(Rodape), Width - 2 * P(Margem), Math.Max(1, P(1)));
                Botao(g, normal, BotaoAtualizar, lendo ? "Atualizando…" : confirmado ? "✓  Atualizado" : "↻  Atualizar",
                    1, Tema.Texto);
                Botao(g, normal, BotaoConfigurar, "⚙  Configurações", 2, Tema.Apagado);
            }
        }

        static string Estado(Fonte f, DateTime agora)
        {
            if (f.Situacao != Situacao.Ok) return f.Estado(agora);
            if (f.Leitura == null) return "lendo…";
            return "Atualizado " + Textos.Idade(agora - f.Leitura.Quando) + " · " + Textos.Hora(f.Leitura.Quando);
        }

        void Botao(Graphics g, Font f, Rectangle r, string t, int alvo, Color repouso)
        {
            bool destaque = sobre == alvo;
            if (destaque) Encher(g, pressionado == alvo ? Tema.Borda : Tema.Trilho, r, P(6));
            Texto(g, t, f, destaque ? Tema.Texto : repouso, r.X, r.Y + r.Height / 2f, r.Width,
                StringAlignment.Center);
        }

        int Alvo(Point p) { return BotaoAtualizar.Contains(p) ? 1 : BotaoConfigurar.Contains(p) ? 2 : 0; }

        protected override void OnMouseMove(MouseEventArgs e) { Destacar(Alvo(e.Location)); }
        protected override void OnMouseLeave(EventArgs e) { pressionado = 0; Destacar(0); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            pressionado = Alvo(e.Location);
            Redesenhar();
        }

        void Destacar(int alvo)
        {
            if (alvo == sobre) return;
            sobre = alvo;
            Cursor = alvo == 0 ? Cursors.Default : Cursors.Hand;
            Redesenhar();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { Configurar(); return; }
            if (e.Button != MouseButtons.Left) return;
            pressionado = 0;
            Redesenhar();
            int a = Alvo(e.Location);
            if (a == 1) Atualizar();
            if (a == 2) Ajustar();
        }
    }
}

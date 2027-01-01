// HUD no topo da tela, ícone da bandeja e menu.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Tokímetro")]
[assembly: System.Reflection.AssemblyVersion("1.10.0.0")]

namespace Tokimetro
{
    static class Programa
    {
        [STAThread]
        static void Main()
        {
            bool novo;
            using (Mutex m = new Mutex(true, @"Local\Tokimetro", out novo))
            {
                if (!novo) return;
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    Config.RegistrarErro(e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
                {
                    Config.RegistrarErro(e.ExceptionObject);
                };
                Nativo.AtivarDpi();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Widget());
            }
        }
    }

    partial class Widget : Camada
    {
        const int MargemTopo = 6;
        Visual Atual { get { return Visual.Achar(config.Visual); } }
        int Altura { get { return Atual.Empilhado && Dois ? Atual.AlturaDois : Atual.Altura; } }
        bool Dois { get { return config.MostrarClaude && config.MostrarCodex; } }
        int Grupo { get { return Atual.Grupo; } }
        // Tamanho da janela, já na escala do monitor.
        Size Tamanho
        {
            get
            {
                Visual v = Atual;
                int n = Dois ? 2 : 1;
                int w = v.Id == "lateral" ? P(n == 2 ? 60 : 34)
                    : v.Empilhado ? P(v.Grupo) : P(n * v.Grupo - v.Vao);
                return new Size(w, P(Altura));
            }
        }
        bool esquerda;      // Lateral: presa à borda esquerda
        const float Ampliacao = 1.25f;    // HUD de 40 px e painel na mesma proporção
        const int AtrasoFechar = 500, Transicao = 170;

        readonly Config config = new Config();
        readonly NotifyIcon bandeja = new NotifyIcon();
        readonly System.Windows.Forms.Timer relogio = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer vigia = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer mouse = new System.Windows.Forms.Timer();
        readonly System.Windows.Forms.Timer animacao = new System.Windows.Forms.Timer();
        readonly Stopwatch fora = new Stopwatch(), transicao = new Stopwatch();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolStripMenuItem itemMostrar, itemClaude, itemCodex, itemTopo, itemInicio, itemTelaCheia, itemAvisar, itemBaixar;
        DateTime proximaChecagem = DateTime.MinValue;

        readonly Fonte claude = new Fonte(), codex = new Fonte();
        readonly Painel painel;
        Ajustes ajustes;                            // tela de configurações
        Sobre sobre;
        // Arquivos opcionais ao lado do .exe; sem eles, ícones próprios (letra).
        readonly Image arquivoClaude = CarregarLogo("logo-claude.png"), arquivoCodex = CarregarLogo("logo-codex.png");
        Image logoClaude, logoCodex, logoClaudeClaro, logoCodexClaro, logoClaudeBranco, logoCodexBranco;
        string cor;                                 // Cor aplicada por último
        Action marcar;                              // atualiza as marcas do menu
        Func<Ajustes> criarAjustes;
        bool claro, saindo, ocultoPeloUsuario, ocultoTelaCheia, fechando, pedidoManual;
        float inicioTransicao;
        IntPtr focoAnterior;
        Point? arrasto;
        bool arrastou;

        public Widget()
        {
            Text = "Tokímetro";
            claro = config.Claro;
            cor = config.Cor;
            Tema.Aplicar(claro, cor);
            MontarIcones();

            menu.Renderer = new ToolStripProfessionalRenderer(new CoresMenu());
            menu.BackColor = Color.FromArgb(0x2B, 0x2B, 0x2B);
            ToolStripItem itemAtualizar = menu.Items.Add("Atualizar agora", null, delegate { Consultar(); });
            menu.Items.Add("Configurações…", null, delegate { AbrirAjustes(); });
            itemMostrar = new ToolStripMenuItem("Ocultar", null, delegate { Alternar(); });
            menu.Items.Add(itemMostrar);
            ToolStripItem itemCentralizar = menu.Items.Add("Centralizar no topo", null, delegate
            {
                config.X = null; config.Y = null;
                config.LateralX = null; config.LateralY = null;
                config.Salvar();
                Posicionar();
            });
            menu.Items.Add(new ToolStripSeparator());
            itemClaude = new ToolStripMenuItem("Mostrar Claude", null, delegate
            {
                config.MostrarClaude = !config.MostrarClaude;
                config.Salvar();
                Posicionar();
                AtualizarBandeja();
                Pulsar();
            });
            menu.Items.Add(itemClaude);
            itemCodex = new ToolStripMenuItem("Mostrar ChatGPT / Codex", null, delegate
            {
                config.MostrarCodex = !config.MostrarCodex;
                config.Salvar();
                Posicionar();
                AtualizarBandeja();
                Pulsar();
            });
            menu.Items.Add(itemCodex);
            ToolStripMenuItem itemTema = new ToolStripMenuItem("Tema");
            foreach (Visual v in Visual.Todos)
            {
                string id = v.Id;
                ToolStripMenuItem sub = new ToolStripMenuItem(v.Nome, null, delegate { MudarTema(id); });
                sub.Tag = id;
                sub.ForeColor = Tema.TextoMenu;
                itemTema.DropDownItems.Add(sub);
            }
            itemTema.DropDown.BackColor = menu.BackColor;
            itemTema.DropDown.Renderer = menu.Renderer;
            menu.Items.Add(itemTema);
            ToolStripMenuItem itemCor = new ToolStripMenuItem("Cor");
            foreach (string[] c in Visual.Cores)
            {
                string id = c[0];
                ToolStripMenuItem sub = new ToolStripMenuItem(c[1], null, delegate { MudarCor(id); });
                sub.Tag = id;
                sub.ForeColor = Tema.TextoMenu;
                itemCor.DropDownItems.Add(sub);
            }
            itemCor.DropDown.BackColor = menu.BackColor;
            itemCor.DropDown.Renderer = menu.Renderer;
            menu.Items.Add(itemCor);
            itemTopo = new ToolStripMenuItem("Sempre no topo", null, delegate
            {
                config.NoTopo = !config.NoTopo;
                Nativo.Topo(Handle, config.NoTopo);
                config.Salvar();
            });
            menu.Items.Add(itemTopo);
            itemTelaCheia = new ToolStripMenuItem("Ocultar em tela cheia", null, delegate
            {
                config.OcultarTelaCheia = !config.OcultarTelaCheia;
                config.Salvar();
                Vigiar();
            });
            menu.Items.Add(itemTelaCheia);
            itemInicio = new ToolStripMenuItem("Iniciar com o Windows", null, delegate
            {
                try { config.IniciaComWindows = !config.IniciaComWindows; }
                catch (Exception e)
                {
                    MessageBox.Show("Não foi possível alterar a inicialização.\n" + e.Message, Text);
                }
            });
            menu.Items.Add(itemInicio);
            itemAvisar = new ToolStripMenuItem("Avisar novas versões", null, delegate
            {
                config.AvisarVersao = !config.AvisarVersao;
                config.Salvar();
                proximaChecagem = DateTime.MinValue;
                if (!config.AvisarVersao) itemBaixar.Visible = false;
                else VerificarVersao();
            });
            menu.Items.Add(itemAvisar);
            itemBaixar = new ToolStripMenuItem("Baixar versão nova", null, delegate { AbrirDownload(); });
            itemBaixar.Visible = false;
            menu.Items.Add(itemBaixar);
            menu.Items.Add(new ToolStripSeparator());
            ToolStripItem itemSobre = menu.Items.Add("Sobre o app", null, delegate { AbrirSobre(); });
            menu.Items.Add("Sair", null, delegate { saindo = true; Close(); });
            foreach (ToolStripItem i in menu.Items) i.ForeColor = Tema.TextoMenu;
            marcar = delegate
            {
                itemMostrar.Text = ocultoPeloUsuario ? "Mostrar" : "Ocultar";
                itemClaude.Checked = config.MostrarClaude;
                itemCodex.Checked = config.MostrarCodex;
                itemClaude.Enabled = config.MostrarCodex;     // não deixa ocultar os dois
                itemCodex.Enabled = config.MostrarClaude;
                foreach (ToolStripMenuItem i in itemTema.DropDownItems) i.Checked = (string)i.Tag == config.Visual;
                foreach (ToolStripMenuItem i in itemCor.DropDownItems) i.Checked = (string)i.Tag == config.Cor;
                itemTopo.Checked = config.NoTopo;
                itemTelaCheia.Checked = config.OcultarTelaCheia;
                itemInicio.Checked = config.IniciaComWindows;
                itemAvisar.Checked = config.AvisarVersao;
            };
            menu.Opening += delegate { marcar(); };
            criarAjustes = delegate
            {
                return new Ajustes(marcar, itemTema.DropDownItems, itemCor.DropDownItems,
                    new ToolStripMenuItem[] { itemClaude, itemCodex, itemTopo, itemTelaCheia, itemInicio, itemAvisar },
                    new ToolStripItem[] { itemCentralizar, itemAtualizar, itemSobre });
            };
            // Devolve o foco ao aplicativo que o usuário estava usando.
            menu.Closed += delegate(object s, ToolStripDropDownClosedEventArgs e)
            {
                if (NoWindows && focoAnterior != IntPtr.Zero &&
                    e.CloseReason != ToolStripDropDownCloseReason.AppFocusChange &&
                    e.CloseReason != ToolStripDropDownCloseReason.AppClicked)
                    Nativo.SetForegroundWindow(focoAnterior);
                focoAnterior = IntPtr.Zero;
            };

            claude.Chave = "claude";
            claude.Nome = "Claude";
            claude.Instalar = "Instale o Claude Code";
            claude.Ler = delegate { return Consulta.Claude(config.Claude, config.Pasta); };
            codex.Chave = "codex";
            codex.Nome = "ChatGPT / Codex";
            codex.Instalar = "Instale o Codex";
            codex.Ler = delegate { return Consulta.Codex(config.Codex, config.Pasta); };
            claude.Leitura = config.CarregarLeitura(claude.Chave);
            codex.Leitura = config.CarregarLeitura(codex.Chave);

            painel = new Painel(delegate { return new List<Fonte>(Visiveis()); });
            painel.Atualizar = delegate { pedidoManual = true; Consultar(); };
            painel.Configurar = delegate { AbrirMenu(); };
            painel.Ajustar = delegate { AbrirAjustes(); };

            bandeja.ContextMenuStrip = menu;
            bandeja.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) Alternar();
            };
            bandeja.BalloonTipClicked += delegate { AbrirDownload(); };
            AtualizarBandeja();
            bandeja.Visible = true;

            relogio.Interval = 5000;
            relogio.Tick += delegate { Pulsar(); };
            vigia.Interval = 1000;
            vigia.Tick += delegate { Vigiar(); };
            mouse.Interval = 50;
            mouse.Tick += delegate { Acompanhar(); };
            animacao.Interval = 15;
            animacao.Tick += delegate { Animar(); };
        }

        // Ícone ao lado do .exe. Ausente ou inválido: fica o ponto colorido.
        static Image CarregarLogo(string arquivo)
        {
            try
            {
                // Cópia em memória: não mantém o arquivo preso.
                using (Image original = Image.FromFile(System.IO.Path.Combine(Application.StartupPath, arquivo)))
                    return new Bitmap(original);
            }
            catch (Exception) { return null; }
        }

        // No máximo uma consulta por dia, e só se o usuário ligou o aviso.
        void VerificarVersao()
        {
            if (!config.AvisarVersao || DateTime.Now < proximaChecagem) return;
            proximaChecagem = DateTime.Now.AddHours(24);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string nova = Atualizacao.Consultar(typeof(Widget).Assembly.GetName().Version);
                if (nova == null) return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!config.AvisarVersao) return;
                        itemBaixar.Text = "Baixar versão " + nova;
                        itemBaixar.Visible = true;
                        bandeja.ShowBalloonTip(8000, "Tokímetro " + nova, "Versão nova disponível. Clique para baixar.",
                            ToolTipIcon.Info);
                    });
                }
                catch (InvalidOperationException) { }    // janela já fechada
            });
        }

        void AbrirDownload()
        {
            try { Process.Start(Atualizacao.Pagina); }
            catch (Exception e) { Config.RegistrarErro(e); }
        }

        void MudarTema(string visual)
        {
            config.Visual = visual;
            config.Salvar();
            Posicionar();
        }

        void MudarCor(string cor)
        {
            config.Cor = cor;
            config.Salvar();
            AtualizarCor();
        }

        void AtualizarCor()
        {
            bool novo = config.Claro;
            if (novo == claro && config.Cor == cor) return;
            claro = novo;
            cor = config.Cor;
            Tema.Aplicar(claro, cor);
            MontarIcones();
            Repintar();
            if (ajustes != null && !ajustes.IsDisposed) ajustes.Invalidate();
            if (sobre != null && !sobre.IsDisposed) sobre.Invalidate();
        }

        // Chamado de novo a cada troca de cor: os ícones próprios seguem a paleta.
        void MontarIcones()
        {
            logoClaude = arquivoClaude ?? IconeLetra("C", Tema.Claude);
            logoCodex = arquivoCodex ?? IconeLetra("G", Tema.Codex);
            logoClaudeClaro = arquivoClaude == null ? logoClaude : ParaFundoClaro(logoClaude);
            logoCodexClaro = arquivoCodex == null ? logoCodex : ParaFundoClaro(logoCodex);
            logoClaudeBranco = Silhueta(logoClaude);
            logoCodexBranco = Silhueta(logoCodex);
        }

        // Ícone próprio: a letra, justa no quadro, sobre fundo transparente.
        static Image IconeLetra(string letra, Color cor)
        {
            Bitmap b = new Bitmap(64, 64);
            using (Graphics g = Graphics.FromImage(b))
            using (GraphicsPath p = new GraphicsPath())
            using (FontFamily fonte = new FontFamily("Segoe UI"))
            using (SolidBrush pincel = new SolidBrush(cor))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                p.AddString(letra, fonte, (int)FontStyle.Bold, 64f, PointF.Empty, StringFormat.GenericTypographic);
                RectangleF r = p.GetBounds();
                float k = 60f / Math.Max(r.Width, r.Height);
                g.TranslateTransform(32, 32);
                g.ScaleTransform(k, k);
                g.TranslateTransform(-(r.X + r.Width / 2), -(r.Y + r.Height / 2));
                g.FillPath(pincel, p);
            }
            return b;
        }

        // Ícone quase branco some no fundo claro: repinta de escuro, mantendo o contorno.
        static Image ParaFundoClaro(Image icone)
        {
            if (icone == null) return null;
            Bitmap b = new Bitmap(icone);
            long soma = 0, peso = 0;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                {
                    Color c = b.GetPixel(x, y);
                    soma += (c.R + c.G + c.B) / 3 * c.A;
                    peso += c.A;
                }
            if (peso == 0 || soma / peso < 200) return icone;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                    b.SetPixel(x, y, Color.FromArgb(b.GetPixel(x, y).A, 0x14, 0x16, 0x1C));
            return b;
        }

        // Mesmo contorno, todo branco.
        static Image Silhueta(Image icone)
        {
            if (icone == null) return null;
            Bitmap b = new Bitmap(icone);
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                    b.SetPixel(x, y, Color.FromArgb(b.GetPixel(x, y).A, 255, 255, 255));
            return b;
        }

        Image Logo(Fonte f)
        {
            if (f == claude) return claro ? logoClaudeClaro : logoClaude;
            return claro ? logoCodexClaro : logoCodex;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Primeiro vai ao monitor de destino, para medir o DPI dele.
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            bool lateral = config.Visual == "lateral";
            int? px = lateral ? config.LateralX : config.X, py = lateral ? config.LateralY : config.Y;
            Location = px.HasValue && py.HasValue
                ? new Point(px.Value, py.Value) : new Point(area.Left + area.Width / 2, area.Top);
            escala = Nativo.Escala(Handle) * Ampliacao;
            Posicionar();
            relogio.Start();
            vigia.Start();
            Consultar();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Nativo.Topo(Handle, config.NoTopo);
            Redesenhar();
        }

        IEnumerable<Fonte> Visiveis()
        {
            if (config.MostrarClaude) yield return claude;
            if (config.MostrarCodex) yield return codex;
        }

        // Padrão: centro superior do monitor principal. Depois de arrastar: onde o usuário deixou.
        void Posicionar()
        {
            FecharPainel(true);
            int w = Tamanho.Width, h = Tamanho.Height;
            if (config.Visual == "lateral") { PosicionarLateral(w, h); return; }
            int x, y;
            if (config.X.HasValue && config.Y.HasValue) { x = config.X.Value; y = config.Y.Value; }
            else
            {
                Rectangle a = Screen.PrimaryScreen.WorkingArea;
                x = a.Left + (a.Width - w) / 2;
                y = a.Top + P(MargemTopo / Ampliacao);
            }
            // Linha fica colada no topo do monitor; só a posição horizontal é livre.
            if (config.Visual == "linha" || config.Visual == "entalhe") y = Screen.FromPoint(new Point(x + w / 2, y)).WorkingArea.Top;
            SetBounds(x, y, w, h);
            TrazerParaTela();
            Repintar();
        }

        // Padrão: meio da borda direita. Depois de arrastar: lado e altura escolhidos.
        void PosicionarLateral(int w, int h)
        {
            bool salvo = config.LateralX.HasValue && config.LateralY.HasValue;
            Rectangle a = salvo
                ? Screen.FromPoint(new Point(config.LateralX.Value + w / 2, config.LateralY.Value + h / 2)).WorkingArea
                : Screen.PrimaryScreen.WorkingArea;
            esquerda = salvo && config.LateralX.Value + w / 2 < a.Left + a.Width / 2;
            SetBounds(esquerda ? a.Left : a.Right - w,
                salvo ? config.LateralY.Value : a.Top + (a.Height - h) / 2, w, h);
            TrazerParaTela();
            Repintar();
        }

        // Monitor removido ou resolução trocada: volta para a área visível.
        void TrazerParaTela()
        {
            Rectangle a = Screen.FromRectangle(Bounds).WorkingArea;
            int x = Math.Max(a.Left, Math.Min(Left, a.Right - Width));
            int y = Math.Max(a.Top, Math.Min(Top, a.Bottom - Height));
            if (x != Left || y != Top) Location = new Point(x, y);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x02E0)                 // WM_DPICHANGED
            {
                float nova = (m.WParam.ToInt64() & 0xFFFF) / 96f * Ampliacao;
                if (nova != escala)
                {
                    escala = nova;
                    if (arrasto.HasValue)
                    {
                        SetBounds(Marshal.ReadInt32(m.LParam, 0), Marshal.ReadInt32(m.LParam, 4),
                            Tamanho.Width, Tamanho.Height);
                        Redesenhar();
                    }
                    else Posicionar();
                }
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == 0x007E && !arrasto.HasValue)     // WM_DISPLAYCHANGE
                BeginInvoke((MethodInvoker)delegate { escala = Nativo.Escala(Handle) * Ampliacao; Posicionar(); });
        }

        void Repintar()
        {
            if (!Visible) return;
            Redesenhar();
            if (painel.Visible) { AjustarPainel(); painel.Redesenhar(); }
        }

        // Tela cheia e "sempre no topo".
        void Vigiar()
        {
            if (!NoWindows) return;
            AtualizarCor();
            bool cheia = config.OcultarTelaCheia && Nativo.TelaCheia(Screen.FromRectangle(Bounds).Bounds);
            if (cheia != ocultoTelaCheia)
            {
                ocultoTelaCheia = cheia;
                AplicarVisibilidade();
            }
            if (Visible && config.NoTopo && !menu.Visible && (ajustes == null || !ajustes.Visible) && (sobre == null || !sobre.Visible))
            {
                Nativo.Topo(Handle, true);
                if (painel.Visible) Nativo.Topo(painel.Handle, true);
            }
        }

        void AplicarVisibilidade()
        {
            bool mostrar = !ocultoPeloUsuario && !ocultoTelaCheia;
            if (mostrar && !Visible) { Show(); Nativo.Topo(Handle, config.NoTopo); TrazerParaTela(); Repintar(); }
            else if (!mostrar && Visible) { FecharPainel(true); Hide(); }
        }

        // ---- Leitura -------------------------------------------------------

        void Pulsar()
        {
            VerificarVersao();
            DateTime agora = DateTime.Now;
            foreach (Fonte f in Visiveis()) if (f.Vencida(agora)) Consultar(f);
            Repintar();
        }

        void Consultar()
        {
            foreach (Fonte f in Visiveis()) Consultar(f);
        }

        void Consultar(Fonte f)
        {
            if (f.Consultando) return;
            f.Consultando = true;
            Repintar();
            ThreadPool.QueueUserWorkItem(delegate
            {
                Resultado r;
                try { r = f.Ler(); }
                catch (Exception e)
                {
                    Config.RegistrarErro(f.Nome + ": " + e);
                    r = new Resultado(Situacao.Falhou);
                }
                try { BeginInvoke((MethodInvoker)delegate { Receber(f, r); }); }
                catch (InvalidOperationException) { }    // janela já fechada
            });
        }

        void Receber(Fonte f, Resultado r)
        {
            f.Receber(r);
            if (r.Situacao == Situacao.Ok) config.GuardarLeitura(f.Chave, f.Leitura);
            AtualizarBandeja();
            Repintar();
            ConfirmarPedido();
        }

        // Só confirma quando todas as leituras pedidas terminaram sem falha.
        void ConfirmarPedido()
        {
            if (!pedidoManual) return;
            bool ok = true;
            foreach (Fonte f in Visiveis())
            {
                if (f.Consultando) return;
                ok &= f.Situacao == Situacao.Ok;
            }
            pedidoManual = false;
            if (ok) painel.Confirmar();
        }

        void Alternar()
        {
            ocultoPeloUsuario = !ocultoPeloUsuario;
            if (!ocultoPeloUsuario) ocultoTelaCheia = false;
            AplicarVisibilidade();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Alt+F4 só oculta; "Sair" encerra.
            if (!saindo && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                if (!ocultoPeloUsuario) Alternar();
                return;
            }
            bandeja.Visible = false;
            if (ajustes != null) ajustes.Dispose();
            if (sobre != null) sobre.Dispose();
            painel.Dispose();
            base.OnFormClosing(e);
        }

        // ---- Mouse ---------------------------------------------------------

        protected override void OnMouseEnter(EventArgs e)
        {
            fora.Reset();
            mouse.Start();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { arrasto = e.Location; arrastou = false; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!arrasto.HasValue) return;
            int dx = e.X - arrasto.Value.X, dy = e.Y - arrasto.Value.Y;
            if (!arrastou && Math.Abs(dx) + Math.Abs(dy) < P(4)) return;
            arrastou = true;
            FecharPainel(true);
            Location = new Point(Left + dx, Top + dy);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right) { AbrirMenu(); return; }
            if (e.Button != MouseButtons.Left || !arrasto.HasValue) return;
            arrasto = null;
            if (!arrastou) return;
            TrazerParaTela();
            if (config.Visual == "linha" || config.Visual == "entalhe")
            {
                Rectangle a = Screen.FromRectangle(Bounds).WorkingArea;
                Top = a.Top;
                config.X = Left;
                config.Y = a.Top + P(MargemTopo / Ampliacao);     // vale para os outros temas
                Redesenhar();
            }
            else if (config.Visual == "lateral")
            {
                // Encosta na borda mais próxima.
                config.LateralX = Left;
                config.LateralY = Top;
                PosicionarLateral(Width, Height);
                config.LateralX = Left;
            }
            else { config.X = Left; config.Y = Top; }
            config.Salvar();
            mouse.Start();
        }
    }
}

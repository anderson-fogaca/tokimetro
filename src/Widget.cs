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
[assembly: System.Reflection.AssemblyVersion("1.8.0.0")]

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

    static class Nativo
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);

        public static void AtivarDpi()
        {
            try { SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch (Exception) { }
        }

        public static float Escala(IntPtr h)
        {
            try { uint d = GetDpiForWindow(h); return d == 0 ? 1f : d / 96f; }
            catch (Exception) { return 1f; }
        }

        [StructLayout(LayoutKind.Sequential)] struct Retangulo { public int Esq, Topo, Dir, Base; }
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr depois, int x, int y, int cx, int cy, uint f);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Retangulo r);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder n, int max);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);

        public static void Topo(IntPtr h, bool ligar)
        {
            // Sem mover, sem redimensionar, sem ativar.
            try { SetWindowPos(h, new IntPtr(ligar ? -1 : -2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }
            catch (Exception) { }
        }

        // A janela ativa cobre o monitor inteiro (jogo, vídeo, apresentação)?
        public static bool TelaCheia(Rectangle monitor)
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero || h == GetShellWindow()) return false;
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (pid == (uint)Process.GetCurrentProcess().Id) return false;
                StringBuilder n = new StringBuilder(64);
                GetClassName(h, n, n.Capacity);
                string c = n.ToString();
                if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "XamlExplorerHostIslandWindow")
                    return false;
                Retangulo r;
                if (!GetWindowRect(h, out r)) return false;
                if (r.Esq > monitor.Left || r.Topo > monitor.Top || r.Dir < monitor.Right || r.Base < monitor.Bottom)
                    return false;
                // Maximizada com barra de título não conta (barra de tarefas oculta).
                return (GetWindowLong(h, -16) & 0x00C00000) != 0x00C00000;
            }
            catch (Exception) { return false; }
        }

        public static void Descartar(IntPtr icone)
        {
            try { DestroyIcon(icone); } catch (Exception) { }
        }
    }

    class CoresMenu : ProfessionalColorTable
    {
        static readonly Color F = Color.FromArgb(0x2B, 0x2B, 0x2B), S = Color.FromArgb(0x3D, 0x3D, 0x3D);
        public override Color ToolStripDropDownBackground { get { return F; } }
        public override Color ImageMarginGradientBegin { get { return F; } }
        public override Color ImageMarginGradientMiddle { get { return F; } }
        public override Color ImageMarginGradientEnd { get { return F; } }
        public override Color MenuItemSelected { get { return S; } }
        public override Color MenuItemSelectedGradientBegin { get { return S; } }
        public override Color MenuItemSelectedGradientEnd { get { return S; } }
        public override Color MenuItemBorder { get { return S; } }
        public override Color MenuBorder { get { return S; } }
        public override Color SeparatorDark { get { return S; } }
        public override Color SeparatorLight { get { return F; } }
        public override Color CheckBackground { get { return Color.FromArgb(0x25, 0x7D, 0xE0); } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(0x25, 0x7D, 0xE0); } }
        public override Color ButtonSelectedBorder { get { return S; } }
    }

    // Um serviço monitorado, com o próprio ritmo de consulta.
    class Fonte
    {
        static readonly int[] EsperaMin = { 5, 10, 20, 30 };

        public string Chave, Nome, Instalar;
        public Func<Resultado> Ler;
        public Leitura Leitura;
        public Situacao Situacao = Situacao.Ok;
        public bool Consultando;
        int falhas;
        DateTime proxima = DateTime.MinValue;

        public void Receber(Resultado r)
        {
            Consultando = false;
            Situacao = r.Situacao;
            if (r.Situacao == Situacao.Ok) { falhas = 0; Leitura = r.Leitura; }
            else falhas++;
            proxima = DateTime.Now.AddMinutes(EsperaMin[Math.Min(falhas, EsperaMin.Length - 1)]);
        }

        public bool Vencida(DateTime agora)
        {
            // Relógio do Windows atrasado manualmente não pode travar a leitura.
            if (agora >= proxima || proxima - agora > TimeSpan.FromMinutes(31)) return true;
            if (falhas > 0 || Leitura == null) return false;
            // Janela virou depois da última leitura, com 10 s de folga.
            foreach (Janela j in Leitura.Janelas)
                if (j.Reinicio.HasValue && Leitura.Quando < j.Reinicio.Value &&
                    agora > j.Reinicio.Value.AddSeconds(10)) return true;
            return false;
        }

        public string Estado(DateTime agora)
        {
            string idade = Leitura == null ? "" : Textos.Idade(agora - Leitura.Quando);
            string aviso = null;
            switch (Situacao)
            {
                case Situacao.SemPrograma: aviso = Instalar; break;
                case Situacao.SemLogin: aviso = "Confira o login"; break;
                case Situacao.Falhou: aviso = "Leitura falhou"; break;
            }
            if (aviso != null) return idade.Length == 0 ? aviso : aviso + " · " + idade;
            return Leitura == null ? "lendo…" : idade;
        }
    }

    class Widget : Camada
    {
        const int MargemTopo = 6;
        int Altura
        {
            get
            {
                switch (config.Visual)
                {
                    case "aneis": return 46;
                    case "duplo": return 56;
                    case "linha": return 20;
                    case "preenchido": return 36;
                    case "lateral": return 160;
                    case "espelhado": return 32;
                    case "bolhas": return 56;
                    case "puro": return 36;
                    case "sublinhado": return 40;
                    case "marca": return 44;
                    case "torre": return Dois ? 78 : 36;   // pílulas de 36 e vão de 6
                    case "gemeos":
                    case "solido":
                    case "vidro": return 36;
                    case "vertical": return Dois ? 76 : 40;
                    case "saldo":
                    case "gomos": return 36;
                    case "micro": return 30;
                    case "entalhe": return 34;
                    case "contorno":
                    case "relogio": return 40;
                    default: return 32;
                }
            }
        }
        bool Dois { get { return config.MostrarClaude && config.MostrarCodex; } }
        int Grupo
        {
            get
            {
                switch (config.Visual)
                {
                    case "aneis": return 146;
                    case "duplo": return 116;
                    case "linha": return 129;
                    case "preenchido": return 138;     // pílula de 132 e vão de 6
                    case "espelhado": return 140;
                    case "gemeos": return 136;        // pílula de 128 e vão de 8
                    case "bolhas": return 64;         // círculo de 56 e vão de 8
                    case "puro":
                    case "sublinhado": return 92;
                    case "marca": return 98;
                    case "torre": return 120;
                    case "solido": return 138;
                    case "vidro": return 96;
                    case "vertical": return 84;
                    case "gomos": return 104;
                    case "saldo": return 132;
                    case "micro": return 48;
                    case "entalhe": return 90;
                    case "contorno": return 102;
                    case "relogio": return 130;
                    default: return 171;
                }
            }
        }
        // Tamanho da janela, já na escala do monitor.
        Size Tamanho
        {
            get
            {
                int n = Dois ? 2 : 1;
                int w = config.Visual == "lateral" ? P(n == 2 ? 60 : 34)
                    : config.Visual == "preenchido" || config.Visual == "solido" || config.Visual == "contorno" ? P(n * Grupo - 6)
                    : config.Visual == "gemeos" || config.Visual == "bolhas" ? P(n * Grupo - 8)
                    : config.Visual == "torre" ? P(Grupo)
                    : config.Visual == "vertical" ? P(Grupo) : P(n * Grupo);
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
        readonly ToolStripMenuItem itemMostrar, itemClaude, itemCodex, itemBarras, itemAneis, itemDuplo, itemLinha, itemPreenchido, itemLateral, itemEspelhado, itemSolido, itemGemeos, itemBolhas, itemTorre, itemPuro, itemSublinhado, itemMarca, itemVidro, itemVertical, itemGomos, itemContorno, itemRelogio, itemSaldo, itemMicro, itemEntalhe, itemEscuro, itemClaro, itemWindows, itemMeiaNoite, itemPapel, itemContraste, itemGrafite, itemNevoa, itemTopo, itemInicio, itemTelaCheia;

        readonly Fonte claude = new Fonte(), codex = new Fonte();
        readonly Painel painel;
        Ajustes ajustes;                            // tela de configurações
        Sobre sobre;
        readonly Image logoClaude = CarregarLogo("logo-claude.png"), logoCodex = CarregarLogo("logo-codex.png");
        Image logoClaudeClaro, logoCodexClaro;     // versões para fundo claro
        readonly Image logoClaudeBranco, logoCodexBranco;     // para o tema Sólido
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
            logoClaudeClaro = ParaFundoClaro(logoClaude);
            logoCodexClaro = ParaFundoClaro(logoCodex);
            logoClaudeBranco = Silhueta(logoClaude);
            logoCodexBranco = Silhueta(logoCodex);
            claro = config.Claro;
            cor = config.Cor;
            Tema.Aplicar(claro, cor);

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
            itemBarras = new ToolStripMenuItem("Barras", null, delegate { MudarTema("barras"); });
            itemAneis = new ToolStripMenuItem("Anéis", null, delegate { MudarTema("aneis"); });
            itemDuplo = new ToolStripMenuItem("Anel duplo", null, delegate { MudarTema("duplo"); });
            itemLinha = new ToolStripMenuItem("Linha", null, delegate { MudarTema("linha"); });
            itemPreenchido = new ToolStripMenuItem("Preenchido", null, delegate { MudarTema("preenchido"); });
            itemLateral = new ToolStripMenuItem("Lateral", null, delegate { MudarTema("lateral"); });
            itemDuplo.ForeColor = itemLinha.ForeColor = Tema.TextoMenu;
            itemPreenchido.ForeColor = itemLateral.ForeColor = Tema.TextoMenu;
            itemEspelhado = new ToolStripMenuItem("Espelhado", null, delegate { MudarTema("espelhado"); });
            itemEspelhado.ForeColor = Tema.TextoMenu;
            itemSolido = new ToolStripMenuItem("Sólido", null, delegate { MudarTema("solido"); });
            itemVidro = new ToolStripMenuItem("Vidro", null, delegate { MudarTema("vidro"); });
            itemVertical = new ToolStripMenuItem("Empilhado vertical", null, delegate { MudarTema("vertical"); });
            itemGomos = new ToolStripMenuItem("Gomos", null, delegate { MudarTema("gomos"); });
            itemContorno = new ToolStripMenuItem("Contorno", null, delegate { MudarTema("contorno"); });
            itemRelogio = new ToolStripMenuItem("Relógio", null, delegate { MudarTema("relogio"); });
            itemGomos.ForeColor = itemContorno.ForeColor = itemRelogio.ForeColor = Tema.TextoMenu;
            itemSaldo = new ToolStripMenuItem("Saldo", null, delegate { MudarTema("saldo"); });
            itemMicro = new ToolStripMenuItem("Micro", null, delegate { MudarTema("micro"); });
            itemSaldo.ForeColor = itemMicro.ForeColor = Tema.TextoMenu;
            itemEntalhe = new ToolStripMenuItem("Entalhe", null, delegate { MudarTema("entalhe"); });
            itemEntalhe.ForeColor = Tema.TextoMenu;
            itemGemeos = new ToolStripMenuItem("Gêmeos", null, delegate { MudarTema("gemeos"); });
            itemGemeos.ForeColor = Tema.TextoMenu;
            itemBolhas = new ToolStripMenuItem("Bolhas", null, delegate { MudarTema("bolhas"); });
            itemTorre = new ToolStripMenuItem("Torre", null, delegate { MudarTema("torre"); });
            itemBolhas.ForeColor = itemTorre.ForeColor = Tema.TextoMenu;
            itemPuro = new ToolStripMenuItem("Puro", null, delegate { MudarTema("puro"); });
            itemSublinhado = new ToolStripMenuItem("Sublinhado", null, delegate { MudarTema("sublinhado"); });
            itemMarca = new ToolStripMenuItem("Marca", null, delegate { MudarTema("marca"); });
            itemPuro.ForeColor = itemSublinhado.ForeColor = itemMarca.ForeColor = Tema.TextoMenu;
            itemSolido.ForeColor = itemVidro.ForeColor = itemVertical.ForeColor = Tema.TextoMenu;
            itemBarras.ForeColor = itemAneis.ForeColor = Tema.TextoMenu;
            itemTema.DropDownItems.Add(itemBarras);
            itemTema.DropDownItems.Add(itemAneis);
            itemTema.DropDownItems.Add(itemDuplo);
            itemTema.DropDownItems.Add(itemLinha);
            itemTema.DropDownItems.Add(itemPreenchido);
            itemTema.DropDownItems.Add(itemLateral);
            itemTema.DropDownItems.Add(itemEspelhado);
            itemTema.DropDownItems.Add(itemSolido);
            itemTema.DropDownItems.Add(itemGemeos);
            itemTema.DropDownItems.Add(itemBolhas);
            itemTema.DropDownItems.Add(itemTorre);
            itemTema.DropDownItems.Add(itemPuro);
            itemTema.DropDownItems.Add(itemSublinhado);
            itemTema.DropDownItems.Add(itemMarca);
            itemTema.DropDownItems.Add(itemVidro);
            itemTema.DropDownItems.Add(itemVertical);
            itemTema.DropDownItems.Add(itemGomos);
            itemTema.DropDownItems.Add(itemContorno);
            itemTema.DropDownItems.Add(itemRelogio);
            itemTema.DropDownItems.Add(itemSaldo);
            itemTema.DropDownItems.Add(itemMicro);
            itemTema.DropDownItems.Add(itemEntalhe);
            itemTema.DropDown.BackColor = menu.BackColor;
            itemTema.DropDown.Renderer = menu.Renderer;
            menu.Items.Add(itemTema);
            ToolStripMenuItem itemCor = new ToolStripMenuItem("Cor");
            itemEscuro = new ToolStripMenuItem("Escuro", null, delegate { MudarCor("escuro"); });
            itemClaro = new ToolStripMenuItem("Claro", null, delegate { MudarCor("claro"); });
            itemWindows = new ToolStripMenuItem("Igual ao Windows", null, delegate { MudarCor("windows"); });
            itemMeiaNoite = new ToolStripMenuItem("Meia-noite", null, delegate { MudarCor("meianoite"); });
            itemPapel = new ToolStripMenuItem("Papel", null, delegate { MudarCor("papel"); });
            itemNevoa = new ToolStripMenuItem("Névoa", null, delegate { MudarCor("nevoa"); });
            itemContraste = new ToolStripMenuItem("Alto contraste", null, delegate { MudarCor("contraste"); });
            itemGrafite = new ToolStripMenuItem("Grafite", null, delegate { MudarCor("grafite"); });
            foreach (ToolStripMenuItem sub in new ToolStripMenuItem[] { itemEscuro, itemClaro, itemWindows, itemMeiaNoite, itemPapel, itemContraste, itemGrafite, itemNevoa })
            {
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
                itemBarras.Checked = config.Visual == "barras";
                itemAneis.Checked = config.Visual == "aneis";
                itemDuplo.Checked = config.Visual == "duplo";
                itemLinha.Checked = config.Visual == "linha";
                itemPreenchido.Checked = config.Visual == "preenchido";
                itemLateral.Checked = config.Visual == "lateral";
                itemEspelhado.Checked = config.Visual == "espelhado";
                itemSolido.Checked = config.Visual == "solido";
                itemGemeos.Checked = config.Visual == "gemeos";
                itemBolhas.Checked = config.Visual == "bolhas";
                itemTorre.Checked = config.Visual == "torre";
                itemPuro.Checked = config.Visual == "puro";
                itemSublinhado.Checked = config.Visual == "sublinhado";
                itemMarca.Checked = config.Visual == "marca";
                itemVidro.Checked = config.Visual == "vidro";
                itemVertical.Checked = config.Visual == "vertical";
                itemGomos.Checked = config.Visual == "gomos";
                itemContorno.Checked = config.Visual == "contorno";
                itemRelogio.Checked = config.Visual == "relogio";
                itemSaldo.Checked = config.Visual == "saldo";
                itemMicro.Checked = config.Visual == "micro";
                itemEntalhe.Checked = config.Visual == "entalhe";
                itemEscuro.Checked = config.Cor == "escuro";
                itemClaro.Checked = config.Cor == "claro";
                itemWindows.Checked = config.Cor == "windows";
                itemMeiaNoite.Checked = config.Cor == "meianoite";
                itemPapel.Checked = config.Cor == "papel";
                itemContraste.Checked = config.Cor == "contraste";
                itemNevoa.Checked = config.Cor == "nevoa";
                itemGrafite.Checked = config.Cor == "grafite";
                itemTopo.Checked = config.NoTopo;
                itemTelaCheia.Checked = config.OcultarTelaCheia;
                itemInicio.Checked = config.IniciaComWindows;
            };
            menu.Opening += delegate { marcar(); };
            criarAjustes = delegate
            {
                return new Ajustes(marcar, itemTema.DropDownItems, itemCor.DropDownItems,
                    new ToolStripMenuItem[] { itemClaude, itemCodex, itemTopo, itemTelaCheia, itemInicio },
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
            Repintar();
            if (ajustes != null && !ajustes.IsDisposed) ajustes.Invalidate();
            if (sobre != null && !sobre.IsDisposed) sobre.Invalidate();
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

// Preferências e última leitura, em %LOCALAPPDATA%\Tokimetro.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace Tokimetro
{
    public class Config
    {
        const string ChaveRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string NomeRun = "Tokimetro";

        public readonly string Pasta;
        public int? X, Y;
        public int? LateralX, LateralY;              // o tema Lateral guarda posição própria
        public bool NoTopo = true;
        public bool MostrarClaude = true;           // pelo menos um dos dois fica visível
        public bool MostrarCodex = true;
        public bool OcultarTelaCheia = true;
        public string Visual = "barras";            // barras, aneis, duplo, linha, preenchido, lateral, espelhado, solido, vidro, vertical, gomos, contorno, relogio, saldo, micro, entalhe, gemeos, bolhas, torre, puro, sublinhado ou marca
        public string Cor = "escuro";               // escuro, claro, windows, meianoite, papel, contraste, grafite ou nevoa

        // Cor resolvida: no modo "windows", segue a cor dos aplicativos.
        public bool Claro
        {
            get
            {
                if (Cor != "windows") return Cor == "claro" || Cor == "papel" || Cor == "nevoa";
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                        @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                        return k != null && Equals(k.GetValue("AppsUseLightTheme"), 1);
                }
                catch (Exception) { return false; }
            }
        }
        public string Claude = "", Codex = "";      // caminhos manuais, opcionais

        static string PastaPadrao
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData), "Tokimetro");
            }
        }

        // Último erro inesperado, para diagnóstico.
        public static void RegistrarErro(object erro)
        {
            try { File.WriteAllText(Path.Combine(PastaPadrao, "erro.txt"), DateTime.Now + "\r\n" + erro); }
            catch (Exception) { }
        }

        public Config()
        {
            Pasta = PastaPadrao;
            Directory.CreateDirectory(Pasta);
            try { File.Delete(Path.Combine(Pasta, "ultima-leitura.txt")); } catch (Exception) { }   // versão 1.0
            try
            {
                if (!File.Exists(Arquivo)) return;
                foreach (string linha in File.ReadAllLines(Arquivo))
                {
                    int s = linha.IndexOf('=');
                    if (s < 0) continue;
                    string k = linha.Substring(0, s).Trim(), v = linha.Substring(s + 1).Trim();
                    int n;
                    if (k == "hud-x" && int.TryParse(v, out n)) X = n;
                    if (k == "hud-y" && int.TryParse(v, out n)) Y = n;
                    if (k == "lateral-x" && int.TryParse(v, out n)) LateralX = n;
                    if (k == "lateral-y" && int.TryParse(v, out n)) LateralY = n;
                    if (k == "topo") NoTopo = v != "0";
                    if (k == "mostrar-claude") MostrarClaude = v != "0";
                    if (k == "mostrar-codex") MostrarCodex = v != "0";
                    if (k == "tela-cheia") OcultarTelaCheia = v != "0";
                    if (k == "tema" && (v == "aneis" || v == "duplo" || v == "linha" ||
                        v == "preenchido" || v == "lateral" || v == "espelhado" ||
                        v == "solido" || v == "vidro" || v == "vertical" ||
                        v == "gomos" || v == "contorno" || v == "relogio" ||
                        v == "saldo" || v == "micro" || v == "entalhe" || v == "gemeos" || v == "bolhas" || v == "torre" || v == "puro" || v == "sublinhado" || v == "marca")) Visual = v;
                    if (k == "cor" && (v == "claro" || v == "windows" ||
                        v == "meianoite" || v == "papel" || v == "grafite" || v == "contraste" || v == "nevoa")) Cor = v;
                    if (k == "claude") Claude = v;
                    if (k == "codex") Codex = v;
                }
            }
            catch (Exception) { }
            if (!MostrarClaude && !MostrarCodex) MostrarClaude = true;
        }

        string Arquivo { get { return Path.Combine(Pasta, "config.txt"); } }
        string ArquivoLeitura(string fonte) { return Path.Combine(Pasta, "leitura-" + fonte + ".txt"); }

        public void Salvar()
        {
            List<string> l = new List<string>();
            if (X.HasValue) l.Add("hud-x=" + X.Value);
            if (Y.HasValue) l.Add("hud-y=" + Y.Value);
            if (LateralX.HasValue) l.Add("lateral-x=" + LateralX.Value);
            if (LateralY.HasValue) l.Add("lateral-y=" + LateralY.Value);
            l.Add("topo=" + (NoTopo ? "1" : "0"));
            l.Add("mostrar-claude=" + (MostrarClaude ? "1" : "0"));
            l.Add("mostrar-codex=" + (MostrarCodex ? "1" : "0"));
            l.Add("tela-cheia=" + (OcultarTelaCheia ? "1" : "0"));
            l.Add("tema=" + Visual);
            l.Add("cor=" + Cor);
            l.Add("claude=" + Claude);
            l.Add("codex=" + Codex);
            try { File.WriteAllLines(Arquivo, l.ToArray()); } catch (Exception) { }
        }

        // Primeira linha: quando. Depois, uma janela por linha: minutos;percentual;reinício.
        public void GuardarLeitura(string fonte, Leitura l)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            StringBuilder b = new StringBuilder();
            b.AppendLine(l.Quando.ToString("o", c));
            foreach (Janela j in l.Janelas)
                b.AppendLine(j.Duracao.TotalMinutes.ToString(c) + ";" + j.Percentual.ToString(c) + ";" +
                    (j.Reinicio.HasValue ? j.Reinicio.Value.ToString("s", c) : ""));
            try { File.WriteAllText(ArquivoLeitura(fonte), b.ToString()); } catch (Exception) { }
        }

        public Leitura CarregarLeitura(string fonte)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            try
            {
                string[] linhas = File.ReadAllLines(ArquivoLeitura(fonte));
                Leitura l = new Leitura();
                l.Quando = DateTime.Parse(linhas[0], c, DateTimeStyles.RoundtripKind);
                if (l.Quando > DateTime.Now) return null;
                for (int i = 1; i < linhas.Length; i++)
                {
                    string[] p = linhas[i].Split(new char[] { ';' });
                    if (p.Length != 3) continue;
                    Janela j = new Janela();
                    j.Duracao = TimeSpan.FromMinutes(double.Parse(p[0], c));
                    j.Percentual = double.Parse(p[1], c);
                    if (p[2].Length > 0) j.Reinicio = DateTime.Parse(p[2], c);
                    l.Janelas.Add(j);
                }
                return l.Janelas.Count == 0 ? null : l;
            }
            catch (Exception) { return null; }
        }

        public bool IniciaComWindows
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(ChaveRun))
                        return k != null && k.GetValue(NomeRun) != null;
                }
                catch (Exception) { return false; }
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ChaveRun))
                {
                    if (value) k.SetValue(NomeRun, "\"" + System.Windows.Forms.Application.ExecutablePath + "\"");
                    else k.DeleteValue(NomeRun, false);
                }
            }
        }
    }
}

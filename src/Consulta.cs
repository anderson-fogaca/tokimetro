// Localiza e executa os programas oficiais (Claude Code e Codex) para ler o uso.
// Não lê senha nem token: cada programa usa o próprio login.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Tokimetro
{
    public enum Situacao { Ok, SemPrograma, SemLogin, Falhou }

    public class Resultado
    {
        public Situacao Situacao;
        public Leitura Leitura;

        public Resultado(Situacao s) { Situacao = s; }
        public Resultado(Leitura l) { Leitura = l; Situacao = Situacao.Ok; }
    }

    // Processo oculto, encerrado (com os filhos) ao fim do using.
    class Processo : IDisposable
    {
        const int LimiteMs = 30000;
        readonly Process p;
        readonly Stopwatch relogio = Stopwatch.StartNew();
        readonly StringBuilder erros = new StringBuilder();

        public Processo(string programa, string argumentos, string pasta)
        {
            ProcessStartInfo i = new ProcessStartInfo();
            if (programa.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase))
            {
                i.FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe");
                i.Arguments = "/d /s /c \"\"" + programa + "\" " + argumentos + "\"";
            }
            else
            {
                i.FileName = programa;
                i.Arguments = argumentos;
            }
            i.WorkingDirectory = pasta;
            i.UseShellExecute = false;
            i.CreateNoWindow = true;
            i.RedirectStandardInput = true;
            i.RedirectStandardOutput = true;
            i.RedirectStandardError = true;
            i.StandardOutputEncoding = Encoding.UTF8;
            p = Process.Start(i);
            // Esvazia para não travar o programa; o começo fica guardado para diagnóstico.
            p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
            {
                lock (erros) if (e.Data != null && erros.Length < 16000) erros.AppendLine(e.Data);
            };
            p.BeginErrorReadLine();
        }

        T Esperar<T>(Task<T> t)
        {
            int resta = LimiteMs - (int)relogio.ElapsedMilliseconds;
            if (resta <= 0 || !t.Wait(resta)) throw new TimeoutException();
            return t.Result;
        }

        public void Enviar(string linha)
        {
            p.StandardInput.Write(linha + "\n");
            p.StandardInput.Flush();
        }

        public void FecharEntrada() { p.StandardInput.Close(); }
        public string LerLinha() { return Esperar(p.StandardOutput.ReadLineAsync()); }
        public string LerTudo() { return Esperar(p.StandardOutput.ReadToEndAsync()); }

        public string LerErros()
        {
            // A espera sem prazo, depois da saída, entrega o restante das linhas.
            if (p.WaitForExit(3000)) p.WaitForExit();
            lock (erros) return erros.ToString();
        }

        public void Dispose()
        {
            try { p.StandardInput.Close(); } catch (Exception) { }
            try
            {
                if (!p.WaitForExit(3000))
                {
                    ProcessStartInfo k = new ProcessStartInfo(
                        Path.Combine(Environment.SystemDirectory, "taskkill.exe"), "/PID " + p.Id + " /T /F");
                    k.UseShellExecute = false;
                    k.CreateNoWindow = true;
                    using (Process t = Process.Start(k)) t.WaitForExit(5000);
                }
            }
            catch (Exception) { }
            try { if (!p.HasExited) p.Kill(); } catch (Exception) { }
            p.Dispose();
        }
    }

    public static class Consulta
    {
        static string Pasta(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }

        static IEnumerable<string> NoPath(string nome)
        {
            foreach (string pasta in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(new char[] { Path.PathSeparator }))
            {
                string p = pasta.Trim().Trim(new char[] { '"' });
                if (p.Length == 0 || p.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(p)) continue;
                yield return Path.Combine(p, nome + ".exe");
                yield return Path.Combine(p, nome + ".cmd");
            }
        }

        static string LocalizarClaude(string configurado)
        {
            if (!string.IsNullOrEmpty(configurado) && File.Exists(configurado)) return configurado;
            List<string> t = new List<string>();
            t.Add(Path.Combine(Pasta(Environment.SpecialFolder.UserProfile), ".local", "bin", "claude.exe"));
            t.Add(Path.Combine(Pasta(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Links", "claude.exe"));
            t.AddRange(NoPath("claude"));
            t.Add(Path.Combine(Pasta(Environment.SpecialFolder.ApplicationData), "npm", "claude.cmd"));
            foreach (string c in t) if (File.Exists(c)) return c;
            return null;
        }

        // Pode haver várias cópias (npm, instalador, app do ChatGPT): usa a mais nova.
        static string LocalizarCodex(string configurado)
        {
            if (!string.IsNullOrEmpty(configurado) && File.Exists(configurado)) return configurado;
            string local = Pasta(Environment.SpecialFolder.LocalApplicationData);
            string npm = Path.Combine(Pasta(Environment.SpecialFolder.ApplicationData), "npm");
            List<string> t = new List<string>();
            t.Add(Path.Combine(local, @"Programs\OpenAI\Codex\bin\codex.exe"));
            foreach (string a in new string[] { @"x64\vendor\x86_64", @"arm64\vendor\aarch64" })
                t.Add(Path.Combine(npm, @"node_modules\@openai\codex\node_modules\@openai\codex-win32-" + a +
                    @"-pc-windows-msvc\bin\codex.exe"));
            try
            {
                foreach (string d in Directory.GetDirectories(Path.Combine(local, @"OpenAI\Codex\bin")))
                    t.Add(Path.Combine(d, "codex.exe"));
            }
            catch (Exception) { }
            List<string> comandos = new List<string>();
            foreach (string c in NoPath("codex"))
                (c.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? t : comandos).Add(c);

            string melhor = null;
            DateTime data = DateTime.MinValue;
            foreach (string c in t)
            {
                if (!File.Exists(c)) continue;
                DateTime d = File.GetLastWriteTimeUtc(c);
                if (melhor == null || d > data) { melhor = c; data = d; }
            }
            if (melhor != null) return melhor;
            comandos.Add(Path.Combine(npm, "codex.cmd"));
            foreach (string c in comandos) if (File.Exists(c)) return c;
            return null;
        }

        public static Resultado Claude(string configurado, string pasta)
        {
            string programa = LocalizarClaude(configurado);
            if (programa == null) return new Resultado(Situacao.SemPrograma);
            using (Processo p = new Processo(programa, "--safe-mode -p \"/usage\" --no-session-persistence", pasta))
            {
                p.FecharEntrada();
                string saida = p.LerTudo();
                Leitura l = Interprete.Ler(saida, DateTime.Now);
                // Sem linhas de limite: nunca tratar como 0%.
                if (l != null) return new Resultado(l);
                // O aviso de login pode vir pela saída de erro.
                if (Interprete.PedeLogin(saida + "\n" + p.LerErros())) return new Resultado(Situacao.SemLogin);
                Config.RegistrarErro("Claude: saída do /usage não reconhecida (" + saida.Length + " caracteres).");
                return new Resultado(Situacao.Falhou);
            }
        }

        public static Resultado Codex(string configurado, string pasta)
        {
            string programa = LocalizarCodex(configurado);
            if (programa == null) return new Resultado(Situacao.SemPrograma);
            using (Processo p = new Processo(programa, "app-server", pasta))
            {
                p.Enviar("{\"id\":1,\"method\":\"initialize\",\"params\":{\"clientInfo\":" +
                    "{\"name\":\"tokimetro\",\"title\":\"Tokimetro\",\"version\":\"" + Sobre.Versao + "\"}}}");
                if (InterpreteCodex.Objeto(Resposta(p, 1), "result") == null) return new Resultado(Situacao.Falhou);
                p.Enviar("{\"method\":\"initialized\"}");
                p.Enviar("{\"id\":2,\"method\":\"account/rateLimits/read\"}");
                IDictionary<string, object> r = Resposta(p, 2);

                IDictionary<string, object> erro = InterpreteCodex.Objeto(r, "error");
                if (erro != null)
                {
                    object m;
                    bool login = erro.TryGetValue("message", out m) && m is string &&
                        ((string)m).IndexOf("authentication required", StringComparison.OrdinalIgnoreCase) >= 0;
                    return new Resultado(login ? Situacao.SemLogin : Situacao.Falhou);
                }
                Leitura l = InterpreteCodex.Ler(InterpreteCodex.Objeto(r, "result"), DateTime.Now);
                return l == null ? new Resultado(Situacao.Falhou) : new Resultado(l);
            }
        }

        // Pula avisos até chegar a resposta com o número pedido.
        static IDictionary<string, object> Resposta(Processo p, int id)
        {
            JavaScriptSerializer json = new JavaScriptSerializer();
            string linha;
            while ((linha = p.LerLinha()) != null)
            {
                IDictionary<string, object> o;
                try { o = json.DeserializeObject(linha) as IDictionary<string, object>; }
                catch (Exception) { continue; }
                object n;
                if (o != null && !o.ContainsKey("method") && o.TryGetValue("id", out n) && Equals(n, id)) return o;
            }
            return null;
        }
    }
}

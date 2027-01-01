// Interpreta as respostas do Claude Code e do Codex e faz os cálculos das barras.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Tokimetro
{
    public class Janela
    {
        public double Percentual;
        public DateTime? Reinicio;      // hora local; pode faltar em 0%
        public TimeSpan Duracao;

        public bool Reiniciou(DateTime agora)
        {
            return Reinicio.HasValue && agora >= Reinicio.Value;
        }

        public TimeSpan? Decorrido(DateTime agora)
        {
            if (!Reinicio.HasValue) return null;
            TimeSpan d = agora - (Reinicio.Value - Duracao);
            if (d < TimeSpan.Zero) d = TimeSpan.Zero;
            if (d > Duracao) d = Duracao;
            return d;
        }

        // Posição do marcador "Agora", de 0 a 1.
        public double? Marcador(DateTime agora)
        {
            TimeSpan? d = Decorrido(agora);
            if (!d.HasValue) return null;
            return d.Value.TotalSeconds / Duracao.TotalSeconds;
        }
    }

    public class Leitura
    {
        public DateTime Quando;
        public readonly List<Janela> Janelas = new List<Janela>();

    }

    public static class Interprete
    {
        public static readonly TimeSpan CincoHoras = TimeSpan.FromHours(5);
        public static readonly TimeSpan SeteDias = TimeSpan.FromDays(7);

        static readonly string[] Meses =
            { "jan", "feb", "mar", "apr", "may", "jun", "jul", "aug", "sep", "oct", "nov", "dec" };

        static readonly Regex Reset = new Regex(
            @"resets\s+(?:(?<mes>[A-Za-z]{3})[a-z]*\s+(?<dia>\d{1,2})(?:,\s*\d{4})?(?:,|\s+at)?\s+)?" +
            @"(?<h>\d{1,2})(?::(?<m>\d{2}))?\s*(?<ap>am|pm)(?:\s*\((?<fuso>[^)]+)\))?",
            RegexOptions.IgnoreCase);

        // Sem linhas de limite: só é falta de login se a saída disser isso.
        // Qualquer outra coisa (formato novo, erro) conta como falha.
        public static bool PedeLogin(string texto)
        {
            return !string.IsNullOrEmpty(texto) && Regex.IsMatch(texto,
                @"/login|not logged in|log\s?in to|invalid api key|authentication|estimated cost|total cost",
                RegexOptions.IgnoreCase);
        }

        // Devolve null quando a saída não traz nenhum limite.
        public static Leitura Ler(string texto, DateTime agora)
        {
            if (string.IsNullOrEmpty(texto)) return null;
            Leitura l = new Leitura();
            l.Quando = agora;
            Janela sessao = LerJanela(texto, @"Current session", CincoHoras, agora);
            Janela semana = LerJanela(texto, @"Current week \(all models\)", SeteDias, agora);
            if (sessao != null) l.Janelas.Add(sessao);
            if (semana != null) l.Janelas.Add(semana);
            return l.Janelas.Count == 0 ? null : l;
        }

        static Janela LerJanela(string texto, string rotulo, TimeSpan duracao, DateTime agora)
        {
            Match m = Regex.Match(texto,
                @"^\s*" + rotulo + @":\s*(?<p>\d+(?:\.\d+)?)%\s*used(?<resto>[^\r\n]*)",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);
            if (!m.Success) return null;

            Janela j = new Janela();
            j.Duracao = duracao;
            j.Percentual = double.Parse(m.Groups["p"].Value, CultureInfo.InvariantCulture);
            j.Reinicio = LerReinicio(m.Groups["resto"].Value, agora);
            // Data fora da janela possível: melhor sem marcador que marcador errado.
            if (j.Reinicio.HasValue && j.Reinicio.Value - agora > duracao + TimeSpan.FromHours(1))
                j.Reinicio = null;
            return j;
        }

        static DateTime? LerReinicio(string resto, DateTime agora)
        {
            Match m = Reset.Match(resto);
            if (!m.Success) return null;

            bool utc = string.Equals(m.Groups["fuso"].Value, "UTC", StringComparison.OrdinalIgnoreCase);
            DateTime baseAgora = utc ? agora.ToUniversalTime() : agora;

            int hora = int.Parse(m.Groups["h"].Value) % 12;
            if (m.Groups["ap"].Value.ToLowerInvariant() == "pm") hora += 12;
            int minuto = m.Groups["m"].Success ? int.Parse(m.Groups["m"].Value) : 0;
            if (minuto > 59) return null;

            DateTime? achado = null;
            if (m.Groups["mes"].Success)
            {
                int mes = Array.IndexOf(Meses, m.Groups["mes"].Value.ToLowerInvariant()) + 1;
                int dia = int.Parse(m.Groups["dia"].Value);
                if (mes == 0) return null;
                // A saída não traz o ano: usa o que deixa a data mais perto de agora.
                for (int ano = baseAgora.Year - 1; ano <= baseAgora.Year + 1; ano++)
                {
                    if (dia < 1 || dia > DateTime.DaysInMonth(ano, mes)) continue;
                    DateTime c = new DateTime(ano, mes, dia, hora, minuto, 0, baseAgora.Kind);
                    if (!achado.HasValue || (c - baseAgora).Duration() < (achado.Value - baseAgora).Duration())
                        achado = c;
                }
            }
            else
            {
                DateTime c = baseAgora.Date.AddHours(hora).AddMinutes(minuto);
                achado = c <= baseAgora ? c.AddDays(1) : c;
            }
            if (!achado.HasValue) return null;
            return utc ? DateTime.SpecifyKind(achado.Value, DateTimeKind.Utc).ToLocalTime() : achado;
        }
    }

    // Resposta de `account/rateLimits/read` do programa oficial do Codex.
    public static class InterpreteCodex
    {
        static readonly DateTime Epoca = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public static Leitura Ler(IDictionary<string, object> resultado, DateTime agora)
        {
            // Outros limites (por modelo) ficam de fora: interessa o geral, "codex".
            IDictionary<string, object> limites =
                Objeto(Objeto(resultado, "rateLimitsByLimitId"), "codex") ?? Objeto(resultado, "rateLimits");
            if (limites == null) return null;

            Leitura l = new Leitura();
            l.Quando = agora;
            foreach (string nome in new string[] { "primary", "secondary" })
            {
                IDictionary<string, object> o = Objeto(limites, nome);
                double? usado = Numero(o, "usedPercent"), minutos = Numero(o, "windowDurationMins");
                if (!usado.HasValue || !minutos.HasValue || minutos.Value <= 0) continue;
                Janela j = new Janela();
                j.Percentual = usado.Value;
                j.Duracao = TimeSpan.FromMinutes(minutos.Value);
                double? fim = Numero(o, "resetsAt");
                if (fim.HasValue) j.Reinicio = Epoca.AddSeconds(fim.Value).ToLocalTime();
                l.Janelas.Add(j);
            }
            l.Janelas.Sort(delegate(Janela a, Janela b) { return a.Duracao.CompareTo(b.Duracao); });
            return l.Janelas.Count == 0 ? null : l;
        }

        public static IDictionary<string, object> Objeto(IDictionary<string, object> o, string chave)
        {
            object v;
            return o != null && o.TryGetValue(chave, out v) ? v as IDictionary<string, object> : null;
        }

        static double? Numero(IDictionary<string, object> o, string chave)
        {
            object v;
            if (o == null || !o.TryGetValue(chave, out v) || v == null || v is string) return null;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); }
            catch (Exception) { return null; }
        }
    }

    public static class Textos
    {
        static readonly string[] Dias =
        {
            "domingo", "segunda-feira", "terça-feira", "quarta-feira",
            "quinta-feira", "sexta-feira", "sábado"
        };

        public static string Percentual(Janela j)
        {
            return Math.Round(j.Percentual).ToString("0", CultureInfo.InvariantCulture) + "%";
        }

        // Menos de 1 dia: sessão. Até 8 dias: semana. Acima: mês.
        public static string Titulo(Janela j)
        {
            if (j.Duracao.TotalDays < 1) return "Sessão atual";
            return j.Duracao.TotalDays <= 8 ? "Esta semana" : "Este mês";
        }

        static string HoraMinuto(TimeSpan d)
        {
            int h = (int)d.TotalHours, m = d.Minutes;
            return h == 0 ? m + " min" : (m == 0 ? h + " h" : h + " h " + m + " min");
        }

        // Tempo curto até renovar: "3d", "2h05" ou "15 min".
        public static string Falta(TimeSpan t)
        {
            int min = Math.Max(0, (int)Math.Ceiling(t.TotalMinutes));
            if (min >= 1440) return (min / 1440) + "d";
            if (min >= 60) return (min / 60) + "h" + (min % 60).ToString("00");
            return min + " min";
        }

        public static string Agora(Janela j, DateTime agora)
        {
            TimeSpan d = j.Decorrido(agora).Value;
            if (j.Duracao.TotalDays < 1) return "Agora: " + HoraMinuto(d) + " de " + HoraMinuto(j.Duracao);
            int dias = (int)Math.Round(j.Duracao.TotalDays);
            return "Agora: dia " + Math.Min(dias, (int)d.TotalDays + 1) + " de " + dias;
        }

        public static string Reinicio(Janela j)
        {
            DateTime q = j.Reinicio.Value;
            if (j.Duracao.TotalDays < 1) return "Redefine às " + Hora(q);
            if (j.Duracao.TotalDays <= 8) return "Reinicia " + Dias[(int)q.DayOfWeek] + ", " + Hora(q);
            return "Reinicia " + q.Day.ToString("00") + "/" + q.Month.ToString("00") + ", " + Hora(q);
        }

        public static string Data(DateTime q)
        {
            return q.Day.ToString("00") + "/" + q.Month.ToString("00") + " às " + Hora(q);
        }

        // Faixa de cor: 0 normal (até 60%), 1 amarelo, 2 vermelho (85% ou mais).
        public static int Nivel(double percentual)
        {
            return percentual >= 85 ? 2 : percentual > 60 ? 1 : 0;
        }

        public static string Hora(DateTime q)
        {
            return q.Hour + ":" + q.Minute.ToString("00");
        }

        public static string Idade(TimeSpan i)
        {
            if (i.TotalMinutes < 1) return "agora";
            if (i.TotalMinutes < 60) return "há " + (int)i.TotalMinutes + " min";
            if (i.TotalHours < 24) return "há " + (int)i.TotalHours + " h";
            return "há " + (int)i.TotalDays + " d";
        }
    }
}

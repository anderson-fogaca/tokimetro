using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Tokimetro;

static class Testes
{
    static int falhas, total;
    static void Igual(string nome, object obtido, object esperado)
    {
        total++;
        if (Equals(obtido, esperado)) return;
        falhas++;
        Console.WriteLine("FALHOU " + nome + ": obtido [" + obtido + "], esperado [" + esperado + "]");
    }

    static Janela Achar(Leitura l, double minutos)
    {
        foreach (Janela j in l.Janelas) if (j.Duracao.TotalMinutes == minutos) return j;
        return null;
    }
    static Janela Sessao(Leitura l) { return Achar(l, 300); }
    static Janela Semana(Leitura l) { return Achar(l, 10080); }

    static Leitura Codex(string json, DateTime agora)
    {
        return InterpreteCodex.Ler((IDictionary<string, object>)new JavaScriptSerializer().DeserializeObject(json), agora);
    }

    static int Main()
    {
        // Saída real do usuário, 28/12/2026 00:16.
        string real = System.IO.File.ReadAllText(System.IO.Path.Combine(
            AppDomain.CurrentDomain.BaseDirectory, "amostra-real.txt"));
        DateTime t = new DateTime(2026, 12, 28, 0, 16, 0);
        Leitura l = Interprete.Ler(real, t);
        Igual("sessão %", Sessao(l).Percentual, 5.0);
        Igual("sessão reinício", Sessao(l).Reinicio, (DateTime?)new DateTime(2026, 12, 28, 5, 0, 0));
        Igual("sessão agora", Textos.Agora(Sessao(l), t), "Agora: 16 min de 5 h");
        Igual("semana %", Semana(l).Percentual, 27.0);
        Igual("semana reinício", Semana(l).Reinicio, (DateTime?)new DateTime(2026, 12, 31, 21, 0, 0));
        Igual("semana agora", Textos.Agora(Semana(l), t), "Agora: dia 4 de 7");
        Igual("semana texto", Textos.Reinicio(Semana(l)), "Reinicia quinta-feira, 21:00");

        // Captura de tela, 00:10: marcadores medidos na imagem em 3,3% e 44,6%.
        DateTime c = new DateTime(2026, 12, 28, 0, 10, 0);
        Igual("marcador sessão", Math.Round(Sessao(l).Marcador(c).Value * 100, 1), 3.3);
        Igual("marcador semana", Math.Round(Semana(l).Marcador(c).Value * 100, 1), 44.7);

        // Virada de ano e minutos.
        DateTime v = new DateTime(2026, 12, 31, 23, 0, 0);
        l = Interprete.Ler("Current session: 7.5% used · 1h 3m of 5h · resets Jan 1, 3:10am (America/Sao_Paulo)", v);
        Igual("virada de ano", Sessao(l).Reinicio, (DateTime?)new DateTime(2027, 1, 1, 3, 10, 0));
        Igual("semana ausente", Semana(l), null);
        l = Interprete.Ler("Current week (all models): 9% used · resets Dec 31, 9pm (X/Y)", new DateTime(2027, 1, 1, 1, 0, 0));
        Igual("reinício já passou", Semana(l).Reiniciou(new DateTime(2027, 1, 1, 1, 0, 0)), true);

        // Meio-dia e meia-noite.
        l = Interprete.Ler("Current session: 1% used · resets Dec 28, 12am", new DateTime(2026, 12, 27, 22, 0, 0));
        Igual("12am", Sessao(l).Reinicio, (DateTime?)new DateTime(2026, 12, 28, 0, 0, 0));
        l = Interprete.Ler("Current session: 1% used · resets Dec 28, 12pm", new DateTime(2026, 12, 28, 9, 0, 0));
        Igual("12pm", Sessao(l).Reinicio, (DateTime?)new DateTime(2026, 12, 28, 12, 0, 0));

        // Sem data, e em UTC.
        l = Interprete.Ler("Current session: 37% used · resets 4:59pm", new DateTime(2026, 1, 23, 13, 0, 0));
        Igual("sem data", Sessao(l).Reinicio, (DateTime?)new DateTime(2026, 1, 23, 16, 59, 0));
        DateTime u = new DateTime(2026, 12, 25, 12, 0, 0, DateTimeKind.Utc);
        l = Interprete.Ler("Current session: 7% used · resets Dec 25, 3:10pm (UTC)", u.ToLocalTime());
        Igual("UTC", Sessao(l).Reinicio.Value.ToUniversalTime(), new DateTime(2026, 12, 25, 15, 10, 0));

        // 0% sem reinício.
        l = Interprete.Ler("Current session: 0% used", t);
        Igual("0% sem reinício", Sessao(l).Reinicio, null);
        Igual("0% sem marcador", Sessao(l).Marcador(t), null);

        // Sem login: resumo de custo nunca vira 0%.
        Igual("só custo", Interprete.Ler("Estimated cost: $0.0000\nUsage: 0 input, 0 output", t), null);
        Igual("vazio", Interprete.Ler("", t), null);
        // Limite de um modelo só não é o limite geral.
        Igual("outro modelo", Interprete.Ler("Current week (Fable): 80% used · resets Dec 31, 9pm", t), null);

        Igual("idade", Textos.Idade(TimeSpan.FromMinutes(61)), "há 1 h");

        // Codex, formato do esquema oficial 0.180.0. Reinícios em segundos Unix.
        DateTime k = new DateTime(2026, 12, 28, 18, 0, 0, DateTimeKind.Local);
        long s5 = (long)(k.ToUniversalTime().AddHours(3) - new DateTime(1970, 1, 1)).TotalSeconds;
        long s7 = (long)(k.ToUniversalTime().AddDays(5) - new DateTime(1970, 1, 1)).TotalSeconds;
        string p = "{\"usedPercent\":12,\"windowDurationMins\":300,\"resetsAt\":" + s5 + "}";
        string q = "{\"usedPercent\":104,\"windowDurationMins\":10080,\"resetsAt\":" + s7 + "}";
        l = Codex("{\"rateLimits\":{\"primary\":" + p + ",\"secondary\":" + q + "}}", k);
        Igual("codex sessão", Sessao(l).Percentual, 12.0);
        Igual("codex agora", Textos.Agora(Sessao(l), k), "Agora: 2 h de 5 h");
        Igual("codex redefine", Textos.Reinicio(Sessao(l)), "Redefine às 21:00");
        Igual("codex semana acima de 100", Textos.Percentual(Semana(l)), "104%");
        Igual("codex dia", Textos.Agora(Semana(l), k), "Agora: dia 3 de 7");
        // Pro: só semana, na posição "primary".
        l = Codex("{\"rateLimits\":{\"primary\":" + q + ",\"secondary\":null}}", k);
        Igual("codex só semana", l.Janelas.Count + Textos.Titulo(l.Janelas[0]), "1Esta semana");
        // Ordem trocada.
        l = Codex("{\"rateLimits\":{\"primary\":" + q + ",\"secondary\":" + p + "}}", k);
        Igual("codex ordem", Textos.Titulo(l.Janelas[0]), "Sessão atual");
        // Plano mensal.
        l = Codex("{\"rateLimits\":{\"primary\":{\"usedPercent\":3,\"windowDurationMins\":43200,\"resetsAt\":" + s7 + "}}}", k);
        Igual("codex mês", Textos.Titulo(l.Janelas[0]) + Textos.Agora(l.Janelas[0], k) + Textos.Reinicio(l.Janelas[0]),
            "Este mêsAgora: dia 26 de 30Reinicia 02/01, 18:00");
        // Limite "codex" vale mais que o de outro modelo.
        l = Codex("{\"rateLimits\":{\"primary\":" + q + "},\"rateLimitsByLimitId\":{\"outro\":{\"primary\":" + q +
            "},\"codex\":{\"primary\":" + p + "}}}", k);
        Igual("codex por limite", l.Janelas[0].Percentual, 12.0);
        Igual("codex sem dados", Codex("{\"rateLimits\":{\"primary\":null}}", k), null);
        l = Codex("{\"rateLimits\":{\"primary\":{\"usedPercent\":0,\"windowDurationMins\":300,\"resetsAt\":null}}}", k);
        Igual("codex sem reinício", l.Janelas[0].Reinicio, null);

        Igual("cor normal até 60", Textos.Nivel(0) + Textos.Nivel(60), 0);
        Igual("cor amarela", "" + Textos.Nivel(61) + Textos.Nivel(84.9), "11");
        Igual("cor vermelha", "" + Textos.Nivel(85) + Textos.Nivel(104), "22");
        Igual("data de renovação", Textos.Data(new DateTime(2027, 1, 3, 21, 5, 0)), "03/01 às 21:05");

        Igual("falta dias", Textos.Falta(TimeSpan.FromHours(75)), "3d");
        Igual("falta horas", Textos.Falta(TimeSpan.FromMinutes(125)), "2h05");
        Igual("falta minutos", Textos.Falta(TimeSpan.FromSeconds(890)), "15 min");

        Console.WriteLine(total - falhas + " de " + total + " testes passaram");
        return falhas == 0 ? 0 : 1;
    }
}

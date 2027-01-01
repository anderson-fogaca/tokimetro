// Um serviço monitorado, com o próprio ritmo de consulta.
using System;

namespace Tokimetro
{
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
}

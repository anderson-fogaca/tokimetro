// Tabela única de temas e cores: menu, medidas e config leem daqui.
// Tema novo: uma linha aqui e um "case" em Widget.Pintar.
namespace Tokimetro
{
    public class Visual
    {
        public readonly string Id, Nome;
        public readonly int Altura, AlturaDois;    // AlturaDois: usada com os dois serviços
        public readonly int Grupo, Vao;            // largura por serviço e vão descontado no fim

        public Visual(string id, string nome, int altura, int alturaDois, int grupo, int vao)
        {
            Id = id; Nome = nome; Altura = altura; AlturaDois = alturaDois; Grupo = grupo; Vao = vao;
        }

        // Torre e Empilhado: um serviço embaixo do outro, largura fixa.
        public bool Empilhado { get { return AlturaDois > 0; } }

        public static readonly Visual[] Todos =
        {
            new Visual("barras", "Barras", 32, 0, 171, 0),
            new Visual("aneis", "Anéis", 46, 0, 146, 0),
            new Visual("duplo", "Anel duplo", 56, 0, 116, 0),
            new Visual("linha", "Linha", 20, 0, 129, 0),
            new Visual("preenchido", "Preenchido", 36, 0, 138, 6),
            new Visual("lateral", "Lateral", 160, 0, 0, 0),
            new Visual("espelhado", "Espelhado", 32, 0, 140, 0),
            new Visual("solido", "Sólido", 36, 0, 138, 6),
            new Visual("gemeos", "Gêmeos", 36, 0, 136, 8),
            new Visual("bolhas", "Bolhas", 56, 0, 64, 8),
            new Visual("torre", "Torre", 36, 78, 120, 0),
            new Visual("puro", "Puro", 36, 0, 92, 0),
            new Visual("sublinhado", "Sublinhado", 40, 0, 92, 0),
            new Visual("marca", "Marca", 44, 0, 98, 0),
            new Visual("vidro", "Vidro", 36, 0, 96, 0),
            new Visual("vertical", "Empilhado vertical", 40, 76, 84, 0),
            new Visual("gomos", "Gomos", 36, 0, 104, 0),
            new Visual("contorno", "Contorno", 40, 0, 102, 6),
            new Visual("relogio", "Relógio", 40, 0, 130, 0),
            new Visual("saldo", "Saldo", 36, 0, 132, 0),
            new Visual("micro", "Micro", 30, 0, 48, 0),
            new Visual("entalhe", "Entalhe", 34, 0, 90, 0)
        };

        public static readonly string[][] Cores =
        {
            new string[] { "escuro", "Escuro" },
            new string[] { "claro", "Claro" },
            new string[] { "windows", "Igual ao Windows" },
            new string[] { "meianoite", "Meia-noite" },
            new string[] { "papel", "Papel" },
            new string[] { "contraste", "Alto contraste" },
            new string[] { "grafite", "Grafite" },
            new string[] { "nevoa", "Névoa" }
        };

        // Id desconhecido cai no primeiro (Barras).
        public static Visual Achar(string id)
        {
            foreach (Visual v in Todos) if (v.Id == id) return v;
            return Todos[0];
        }

        public static bool ExisteCor(string id)
        {
            foreach (string[] c in Cores) if (c[0] == id) return true;
            return false;
        }
    }
}

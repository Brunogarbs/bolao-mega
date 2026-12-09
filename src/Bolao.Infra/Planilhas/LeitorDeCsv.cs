using System.Text;

namespace Bolao.Infra.Planilhas;

internal static class LeitorDeCsv
{
    /// <summary>Lê no máximo <paramref name="maximoDeLinhas"/>; aspas protegem separador e quebra de linha ("" vira ").</summary>
    public static List<string[]> Ler(string texto, char separador, int maximoDeLinhas)
    {
        var linhas = new List<string[]>();
        var celulas = new List<string>();
        var celula = new StringBuilder();
        var entreAspas = false;

        void FecharCelula()
        {
            celulas.Add(celula.ToString().Trim());
            celula.Clear();
        }

        void FecharLinha()
        {
            FecharCelula();
            linhas.Add([.. celulas]);
            celulas.Clear();
        }

        for (var i = 0; i < texto.Length && linhas.Count < maximoDeLinhas; i++)
        {
            var c = texto[i];
            if (entreAspas)
            {
                if (c != '"')
                    celula.Append(c);
                else if (i + 1 < texto.Length && texto[i + 1] == '"')
                    celula.Append(texto[++i]);
                else
                    entreAspas = false;
            }
            else if (c == '"' && celula.Length == 0)
                entreAspas = true;
            else if (c == separador)
                FecharCelula();
            else if (c is '\n' or '\r')
            {
                if (c == '\r' && i + 1 < texto.Length && texto[i + 1] == '\n')
                    i++;
                FecharLinha();
            }
            else
                celula.Append(c);
        }

        if (linhas.Count < maximoDeLinhas && (celula.Length > 0 || celulas.Count > 0))
            FecharLinha();
        return linhas;
    }
}

namespace Bolao.Api.Comum;

/// <summary>Validação de formato das requisições (campos obrigatórios, tamanhos). Regras de negócio ficam no domínio.</summary>
public sealed class Validacao
{
    private readonly Dictionary<string, List<string>> _erros = [];

    public bool Valida => _erros.Count == 0;

    public Validacao Erro(string campo, string mensagem)
    {
        if (!_erros.TryGetValue(campo, out var lista))
            _erros[campo] = lista = [];
        lista.Add(mensagem);
        return this;
    }

    public Validacao Texto(string campo, string? valor, int tamanhoMaximo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Erro(campo, "Obrigatório.");
        if (valor.Trim().Length > tamanhoMaximo)
            return Erro(campo, $"Deve ter no máximo {tamanhoMaximo} caracteres.");
        return this;
    }

    public Validacao Obrigatorio<T>(string campo, T? valor) where T : struct =>
        valor is null ? Erro(campo, "Obrigatório.") : this;

    public Validacao Obrigatorio<T>(string campo, T? valor) where T : class =>
        valor is null ? Erro(campo, "Obrigatório.") : this;

    public IResult Resultado() =>
        Results.ValidationProblem(_erros.ToDictionary(e => e.Key, e => e.Value.ToArray()));
}

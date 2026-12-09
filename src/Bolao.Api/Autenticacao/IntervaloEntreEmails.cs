namespace Bolao.Api.Autenticacao;

/// <summary>
/// No máximo um e-mail de cada tipo por minuto para cada conta (ou, nos convites, para cada endereço por bolão), para ninguém encher a caixa dos outros
/// clicando em "reenviar" (o limite por IP não basta). Em memória: com várias instâncias, vale por instância.
/// </summary>
public sealed class IntervaloEntreEmails(TimeProvider relogio)
{
    public static readonly TimeSpan Minimo = TimeSpan.FromMinutes(1);
    private const int MaximoAntesDeLimpar = 1_000;

    private readonly Dictionary<(Guid, string), DateTimeOffset> _ultimos = [];

    /// <summary>true se pode enviar agora, e já conta como enviado.</summary>
    public bool Reservar(Guid dono, string tipo)
    {
        var agora = relogio.GetUtcNow();
        lock (_ultimos)
        {
            if (_ultimos.TryGetValue((dono, tipo), out var ultimo) && agora - ultimo < Minimo)
                return false;

            if (_ultimos.Count >= MaximoAntesDeLimpar)
                foreach (var (chave, quando) in _ultimos)
                    if (agora - quando >= Minimo)
                        _ultimos.Remove(chave);

            _ultimos[(dono, tipo)] = agora;
            return true;
        }
    }
}

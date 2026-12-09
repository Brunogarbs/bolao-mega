namespace Bolao.Domain.Resultados;

public enum FonteDoResultado
{
    /// <summary>Buscado automaticamente no portal de loterias.</summary>
    Api,
    /// <summary>Buscado num serviço de terceiro que republica a Caixa, quando ela não responde. Não é oficial.</summary>
    Reserva,
    /// <summary>Digitado pelo organizador.</summary>
    Manual,
}

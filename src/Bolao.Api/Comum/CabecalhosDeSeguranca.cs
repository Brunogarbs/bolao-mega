namespace Bolao.Api.Comum;

public static class CabecalhosDeSeguranca
{
    /// <summary>
    /// Em toda resposta, inclusive as de erro (por isso só na hora de enviar: o tratador de exceções limpa os cabeçalhos).
    /// Não usa UseHsts porque a hospedagem recebe o https e repassa http, e ele só age quando vê https.
    /// </summary>
    public static void UseCabecalhosDeSeguranca(this WebApplication app) => app.Use((contexto, proximo) =>
    {
        contexto.Response.OnStarting(() =>
        {
            contexto.Response.Headers.XContentTypeOptions = "nosniff";
            if (!app.Environment.IsDevelopment())
                contexto.Response.Headers.StrictTransportSecurity = "max-age=31536000";
            return Task.CompletedTask;
        });
        return proximo(contexto);
    });
}

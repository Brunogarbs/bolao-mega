using System.Text.Json.Serialization;
using Bolao.Api.Autenticacao;
using Bolao.Api.Boloes;
using Bolao.Api.Comum;
using Bolao.Api.Jogos;
using Bolao.Api.Resultados;
using Bolao.Infra;
using Bolao.Infra.Persistencia;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// "dotnet Bolao.Api.dll --migrar": atualiza o banco e sai. Roda a cada publicação, antes da versão nova entrar no ar.
if (args.Contains("--migrar"))
{
    await MigracaoDoBanco.ExecutarAsync(builder.Configuration);
    return;
}
if (builder.Configuration.GetValue<bool>(MigracaoDoBanco.MigrarAoIniciar))
    await MigracaoDoBanco.ExecutarAsync(builder.Configuration);

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<EsquemaBearerNoOpenApi>());
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = LimitesDeUso.ExplicarEnvioGrande);
builder.Services.AddExceptionHandler<TratadorDeExcecoes>();
// Erros de leitura do corpo viram exceção em todos os ambientes, e o TratadorDeExcecoes responde 400 com "codigo".
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddInfra(builder.Configuration);
builder.Services.AddAutenticacaoJwt(builder.Configuration);
builder.Services.AddLimitesDeUso();
builder.Services.Configure<OpcoesDoApp>(builder.Configuration.GetSection(OpcoesDoApp.Secao));
builder.Services.Configure<OpcoesDosBilhetes>(builder.Configuration.GetSection(OpcoesDosBilhetes.Secao));
builder.Services.AddScoped<Acesso>();
builder.Services.AddHealthChecks().AddDbContextCheck<BolaoDbContext>("postgres");

var app = builder.Build();

app.UseCabecalhosDeSeguranca();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseAuthentication();
// Antes da autorização, para contar também quem insiste sem login; depois da autenticação, para contar por pessoa.
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();

    // Documentação interativa em /scalar (só em desenvolvimento).
    app.MapScalarApiReference(options => options
            .WithTitle("Bolão Mega API")
            .AddPreferredSecuritySchemes(EsquemaBearerNoOpenApi.Nome))
        .AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
// Só diz que o processo está de pé, sem tocar no banco: a hospedagem pergunta a toda hora e o impediria de descansar.
app.MapHealthChecks("/health/live", new() { Predicate = _ => false }).AllowAnonymous().DisableRateLimiting();
app.MapAutenticacao();
app.MapConta();
app.MapPessoas();
app.MapConvitesPorEmail();
app.MapBusca();
app.MapBoloes();
app.MapPix();
app.MapComprovantes();
app.MapJogos();
app.MapPlanilhaDeJogos();
app.MapResultados();

app.Run();

/// <summary>Exposto para os testes de ponta a ponta (WebApplicationFactory).</summary>
public partial class Program;

using System.Text.Json.Serialization;
using Bolao.Api.Autenticacao;
using Bolao.Api.Boloes;
using Bolao.Api.Comum;
using Bolao.Api.Grupos;
using Bolao.Api.Jogos;
using Bolao.Api.Resultados;
using Bolao.Infra;
using Bolao.Infra.Persistencia;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<TratadorDeExcecoes>();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddInfra(builder.Configuration);
builder.Services.AddAutenticacaoJwt(builder.Configuration);
builder.Services.Configure<OpcoesDoApp>(builder.Configuration.GetSection(OpcoesDoApp.Secao));
builder.Services.AddScoped<Acesso>();
builder.Services.AddHealthChecks().AddDbContextCheck<BolaoDbContext>("postgres");

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapHealthChecks("/health").AllowAnonymous();
app.MapAutenticacao();
app.MapGrupos();
app.MapBoloes();
app.MapJogos();
app.MapResultados();

app.Run();

/// <summary>Exposto para os testes de ponta a ponta (WebApplicationFactory).</summary>
public partial class Program;

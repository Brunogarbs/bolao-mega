using Bolao.Infra;
using Bolao.Infra.Persistencia;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfra(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<BolaoDbContext>("postgres");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapHealthChecks("/health");

app.Run();

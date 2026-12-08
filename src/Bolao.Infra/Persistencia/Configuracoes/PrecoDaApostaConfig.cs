using Bolao.Domain.Loterias;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal sealed class PrecoDaApostaConfig : IEntityTypeConfiguration<PrecoDaAposta>
{
    /// <summary>Valores iniciais (aposta simples a R$ 6,00 em 2026). Reajustes são feitos por dado, não por migration.</summary>
    private static readonly DateTimeOffset DataDaCarga = new(2026, 12, 8, 0, 0, 0, TimeSpan.Zero);

    public void Configure(EntityTypeBuilder<PrecoDaAposta> builder)
    {
        builder.ToTable("precos_da_aposta", tabela =>
            tabela.HasCheckConstraint("ck_precos_da_aposta_positivo", "preco_da_aposta_simples > 0"));
        builder.HasKey(p => p.Loteria);
        builder.Property(p => p.Loteria).ComoTexto();
        builder.Property(p => p.PrecoDaApostaSimples).HasPrecision(10, 2);

        builder.HasData(
            new PrecoDaAposta(Loteria.MegaSena, 6.00m, DataDaCarga),
            new PrecoDaAposta(Loteria.MegaDaVirada, 6.00m, DataDaCarga));
    }
}

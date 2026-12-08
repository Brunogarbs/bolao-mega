using Bolao.Domain.Jogos;
using Bolao.Domain.Resultados;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal sealed class ResultadoConfig : IEntityTypeConfiguration<Resultado>
{
    public void Configure(EntityTypeBuilder<Resultado> builder)
    {
        builder.ToTable("resultados", tabela =>
        {
            tabela.HasCheckConstraint("ck_resultados_quantidade_de_dezenas", $"cardinality(dezenas) = {MegaSena.DezenasSorteadas}");
            tabela.HasCheckConstraint("ck_resultados_concurso", "concurso > 0");
        });
        builder.ConfigurarEntidade();

        builder.Property(r => r.Loteria).ComoTexto();
        builder.Property(r => r.Fonte).ComoTexto();
        builder.Property(r => r.Dezenas).HasColumnType("integer[]").IsRequired();

        builder.HasIndex(r => new { r.Loteria, r.Concurso }).IsUnique();
    }
}

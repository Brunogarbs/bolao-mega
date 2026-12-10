using Bolao.Domain.Boloes;
using Bolao.Domain.Jogos;
using Bolao.Domain.Resultados;
using Bolao.Infra.Identidade;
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
        // Padrão no banco porque a versão anterior da Api ainda grava durante a troca, sem conhecer a coluna.
        builder.Property(r => r.CorrigeAReserva).HasDefaultValue(false);
        builder.Property(r => r.Dezenas).HasColumnType("integer[]").IsRequired();

        // Excluir a conta (LGPD) não apaga o resultado, só quem o digitou.
        builder.HasOne<Usuario>().WithMany().HasForeignKey(r => r.RegistradoPorId).OnDelete(DeleteBehavior.SetNull);

        // O digitado é do bolão e some com ele; o buscado (sem bolão) fica.
        builder.HasOne<BolaoDoGrupo>().WithMany().HasForeignKey(r => r.BolaoId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => new { r.Loteria, r.Concurso }).IsUnique().HasFilter("bolao_id IS NULL");
        builder.HasIndex(r => new { r.BolaoId, r.Loteria, r.Concurso }).IsUnique().HasFilter("bolao_id IS NOT NULL");
    }
}

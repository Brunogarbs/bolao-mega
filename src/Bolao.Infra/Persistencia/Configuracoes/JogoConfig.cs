using Bolao.Domain.Jogos;
using Bolao.Domain.Participacoes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal sealed class JogoConfig : IEntityTypeConfiguration<Jogo>
{
    // 20 dezenas × 2 dígitos + 19 hífens.
    private const int TamanhoMaximoDaChave = 59;

    public void Configure(EntityTypeBuilder<Jogo> builder)
    {
        builder.ToTable("jogos", tabela =>
        {
            tabela.HasCheckConstraint("ck_jogos_quantidade_de_dezenas",
                $"cardinality(dezenas) BETWEEN {MegaSena.MinimoDezenasPorJogo} AND {MegaSena.MaximoDezenasPorJogo}");
            tabela.HasCheckConstraint("ck_jogos_numero", "numero > 0");
        });
        builder.ConfigurarEntidade();

        builder.Property(j => j.Dezenas).HasColumnType("integer[]").IsRequired();
        builder.Property(j => j.Chave).HasMaxLength(TamanhoMaximoDaChave).IsRequired();

        // FK composta: o jogo pertence à participação E ao mesmo bolão dela.
        builder.HasOne<Participacao>().WithMany()
            .HasForeignKey(j => new { j.ParticipacaoId, j.BolaoId })
            .HasPrincipalKey(p => new { p.Id, p.BolaoId })
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Jogo>().WithMany().HasForeignKey(j => j.CopiadoDeJogoId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(j => new { j.BolaoId, j.Numero }).IsUnique();
        // Mesmo jogo não pode se repetir no bolão (ValidadorDeJogo acusa antes; o índice garante na concorrência).
        builder.HasIndex(j => new { j.BolaoId, j.Chave }).IsUnique();
        builder.HasIndex(j => j.CopiadoDeJogoId);
    }
}

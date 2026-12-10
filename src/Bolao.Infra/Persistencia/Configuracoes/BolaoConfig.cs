using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Jogos;
using Bolao.Domain.Pagamentos;
using Bolao.Infra.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal sealed class BolaoConfig : IEntityTypeConfiguration<BolaoDoGrupo>
{
    public void Configure(EntityTypeBuilder<BolaoDoGrupo> builder)
    {
        builder.ToTable("boloes", tabela =>
        {
            tabela.HasCheckConstraint("ck_boloes_dezenas_por_jogo",
                $"dezenas_por_jogo BETWEEN {MegaSena.MinimoDezenasPorJogo} AND {MegaSena.MaximoDezenasPorJogo}");
            tabela.HasCheckConstraint("ck_boloes_valor_por_pessoa", "valor_por_pessoa > 0");
            tabela.HasCheckConstraint("ck_boloes_preco_da_aposta_simples", "preco_da_aposta_simples > 0");
            tabela.HasCheckConstraint("ck_boloes_concurso", "concurso > 0");
        });
        builder.ConfigurarEntidade();

        builder.Property(b => b.Nome).HasMaxLength(BolaoDoGrupo.TamanhoMaximoDoNome).IsRequired();
        builder.Property(b => b.Loteria).ComoTexto();
        builder.Property(b => b.PrecoDaApostaSimples).HasPrecision(10, 2);
        builder.Ignore(b => b.PrecoPorJogo);

        builder.Property(b => b.TipoDaChavePix).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.ChavePix).HasMaxLength(ChavePix.TamanhoMaximo);
        builder.Property(b => b.RecebedorDoPix).HasMaxLength(BolaoDoGrupo.TamanhoMaximoDoNome);

        // Padrões no banco: dão código aos bolões antigos e deixam a versão anterior da Api criar bolão durante a troca.
        builder.Property(b => b.Codigo).HasMaxLength(8).IsRequired()
            .HasDefaultValueSql("upper(substr(replace(gen_random_uuid()::text, '-', ''), 1, 8))");
        builder.Property(b => b.NomeDeBusca).HasMaxLength(BolaoDoGrupo.TamanhoMaximoDoNome).IsRequired().HasDefaultValue("");
        builder.Property(b => b.ApareceNaBusca).HasDefaultValue(false);
        builder.HasIndex(b => b.Codigo).IsUnique();

        // Um para um: cada bolão tem as próprias pessoas.
        builder.HasOne<Grupo>().WithOne().HasForeignKey<BolaoDoGrupo>(b => b.GrupoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(b => b.CriadoPorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => b.GrupoId).IsUnique();
        builder.HasIndex(b => new { b.CriadoPorId, b.ChaveDeEnvio }).IsUnique();
        builder.HasIndex(b => new { b.Loteria, b.Concurso });
    }
}

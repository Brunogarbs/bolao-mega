using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Jogos;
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

        builder.HasOne<Grupo>().WithMany().HasForeignKey(b => b.GrupoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(b => b.CriadoPorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => b.GrupoId);
        builder.HasIndex(b => new { b.Loteria, b.Concurso });
    }
}

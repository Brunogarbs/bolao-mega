using Bolao.Domain.Boloes;
using Bolao.Domain.Participacoes;
using Bolao.Infra.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal sealed class ParticipacaoConfig : IEntityTypeConfiguration<Participacao>
{
    public void Configure(EntityTypeBuilder<Participacao> builder)
    {
        // Ou é de uma conta, ou só tem o nome de quem ainda não tem conta.
        builder.ToTable("participacoes", tabela =>
            tabela.HasCheckConstraint("ck_participacoes_conta_ou_nome", "(usuario_id is null) <> (nome is null)"));
        builder.ConfigurarEntidade();
        builder.Ignore(p => p.Pagou);
        builder.Ignore(p => p.SemConta);
        builder.Property(p => p.Nome).HasMaxLength(Participacao.TamanhoMaximoDoNome);

        // Chave alternativa usada pela FK composta de jogos (garante jogo.bolao_id = participacao.bolao_id).
        builder.HasAlternateKey(p => new { p.Id, p.BolaoId });

        builder.HasOne<BolaoDoGrupo>().WithMany().HasForeignKey(p => p.BolaoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.BolaoId, p.UsuarioId }).IsUnique();
        builder.HasIndex(p => p.UsuarioId);
    }
}

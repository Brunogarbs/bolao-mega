using Bolao.Domain.Boloes;
using Bolao.Domain.Comprovantes;
using Bolao.Infra.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal sealed class ComprovanteConfig : IEntityTypeConfiguration<Comprovante>
{
    public void Configure(EntityTypeBuilder<Comprovante> builder)
    {
        builder.ToTable("comprovantes");
        builder.ConfigurarEntidade();

        builder.Property(c => c.NomeDoArquivo).HasMaxLength(255).IsRequired();
        builder.Property(c => c.TipoDeConteudo).HasMaxLength(100).IsRequired();
        builder.Property(c => c.CaminhoNoStorage).HasMaxLength(500).IsRequired();

        builder.HasOne<BolaoDoGrupo>().WithMany().HasForeignKey(c => c.BolaoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(c => c.EnviadoPorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.BolaoId);
    }
}

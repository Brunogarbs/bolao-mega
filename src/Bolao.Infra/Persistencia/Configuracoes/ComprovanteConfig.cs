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

        builder.Property(c => c.NomeDoArquivo).HasMaxLength(Comprovante.TamanhoMaximoDoNome).IsRequired();
        builder.Property(c => c.TipoDeConteudo).HasMaxLength(100).IsRequired();

        builder.HasOne<BolaoDoGrupo>().WithMany().HasForeignKey(c => c.BolaoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(c => c.EnviadoPorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.BolaoId);
        builder.HasIndex(c => new { c.EnviadoPorId, c.BolaoId, c.ChaveDeEnvio }).IsUnique();
    }
}

internal sealed class ArquivoDoComprovanteConfig : IEntityTypeConfiguration<ArquivoDoComprovante>
{
    public void Configure(EntityTypeBuilder<ArquivoDoComprovante> builder)
    {
        builder.ToTable("arquivos_dos_comprovantes");
        builder.HasKey(a => a.ComprovanteId);
        builder.Property(a => a.ComprovanteId).ValueGeneratedNever();
        builder.Property(a => a.Conteudo).IsRequired();
        builder.HasOne<Comprovante>().WithOne().HasForeignKey<ArquivoDoComprovante>(a => a.ComprovanteId).OnDelete(DeleteBehavior.Cascade);
    }
}

using Bolao.Domain.Grupos;
using Bolao.Infra.Identidade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal sealed class GrupoConfig : IEntityTypeConfiguration<Grupo>
{
    public void Configure(EntityTypeBuilder<Grupo> builder)
    {
        builder.ToTable("grupos");
        builder.ConfigurarEntidade();
        // Sem uso: o nome é o do bolão. Fica até a versão anterior da Api, que ainda grava aqui, sair do ar.
        builder.Property<string>("Nome").HasMaxLength(100).IsRequired().HasDefaultValue("");

        builder.HasOne<Usuario>().WithMany().HasForeignKey(g => g.DonoId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(g => g.Membros).WithOne().HasForeignKey(m => m.GrupoId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(g => g.Membros).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class MembroDoGrupoConfig : IEntityTypeConfiguration<MembroDoGrupo>
{
    public void Configure(EntityTypeBuilder<MembroDoGrupo> builder)
    {
        builder.ToTable("membros_do_grupo");
        builder.ConfigurarEntidade();
        builder.Property(m => m.Papel).ComoTexto();

        builder.HasOne<Usuario>().WithMany().HasForeignKey(m => m.UsuarioId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(m => new { m.GrupoId, m.UsuarioId }).IsUnique();
        builder.HasIndex(m => m.UsuarioId);
    }
}

internal sealed class ConviteConfig : IEntityTypeConfiguration<Convite>
{
    public void Configure(EntityTypeBuilder<Convite> builder)
    {
        builder.ToTable("convites");
        builder.ConfigurarEntidade();
        builder.Property(c => c.Codigo).HasMaxLength(Convite.TamanhoMaximoDoCodigo).IsRequired();

        builder.HasOne<Grupo>().WithMany().HasForeignKey(c => c.GrupoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(c => c.CriadoPorId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.Codigo).IsUnique();
        builder.HasIndex(c => c.GrupoId);

        builder.HasOne<Usuario>().WithMany().HasForeignKey(c => c.ConvidadoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(c => c.ConvidadoId);
        // Limite diário de convites por e-mail.
        builder.HasIndex(c => new { c.CriadoPorId, c.CriadoEm });
    }
}

internal sealed class PedidoDeEntradaConfig : IEntityTypeConfiguration<PedidoDeEntrada>
{
    public void Configure(EntityTypeBuilder<PedidoDeEntrada> builder)
    {
        builder.ToTable("pedidos_de_entrada");
        builder.ConfigurarEntidade();
        // Dois organizadores respondendo, ou a pessoa desistindo, ao mesmo tempo: só o primeiro vale.
        builder.Property(p => p.Situacao).ComoTexto().IsConcurrencyToken();

        builder.HasOne<Grupo>().WithMany().HasForeignKey(p => p.GrupoId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Usuario>().WithMany().HasForeignKey(p => p.RespondidoPorId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(p => new { p.GrupoId, p.UsuarioId }).IsUnique().HasFilter("situacao = 'Pendente'");
        // Meus pedidos e o limite diário.
        builder.HasIndex(p => new { p.UsuarioId, p.PedidoEm });
    }
}

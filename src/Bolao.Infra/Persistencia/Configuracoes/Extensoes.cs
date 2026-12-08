using Bolao.Domain.Comum;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Bolao.Infra.Persistencia.Configuracoes;

internal static class Extensoes
{
    /// <summary>Id gerado no domínio: o EF nunca gera nem deduz estado pelo valor da chave.</summary>
    public static void ConfigurarEntidade<T>(this EntityTypeBuilder<T> builder) where T : Entidade
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
    }

    /// <summary>Enums gravados como texto, legíveis no banco e estáveis a reordenação.</summary>
    public static PropertyBuilder<TEnum> ComoTexto<TEnum>(this PropertyBuilder<TEnum> property) where TEnum : struct, Enum =>
        property.HasConversion<string>().HasMaxLength(20);
}

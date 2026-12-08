using Bolao.Domain.Comum;

namespace Bolao.Domain.Grupos;

public sealed class MembroDoGrupo : Entidade
{
    public Guid GrupoId { get; private init; }
    public Guid UsuarioId { get; private init; }
    public Papel Papel { get; internal set; }
    public DateTimeOffset EntrouEm { get; private init; }

    private MembroDoGrupo() { }

    internal MembroDoGrupo(Guid grupoId, Guid usuarioId, Papel papel, DateTimeOffset agora)
    {
        GrupoId = grupoId;
        UsuarioId = usuarioId;
        Papel = papel;
        EntrouEm = agora;
    }
}

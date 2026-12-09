using Bolao.Domain.Comum;

namespace Bolao.Domain.Grupos;

/// <summary>
/// As pessoas de um bolão e seus papéis. Cada bolão tem o seu grupo (um para um) e o usuário só vê "o bolão":
/// o grupo nasce e é excluído junto com ele.
/// </summary>
public sealed class Grupo : Entidade
{
    public const int TamanhoMaximoDoNome = 100;

    private readonly List<MembroDoGrupo> _membros = [];

    public string Nome { get; private set; } = null!;
    public Guid DonoId { get; private init; }
    public DateTimeOffset CriadoEm { get; private init; }
    public IReadOnlyCollection<MembroDoGrupo> Membros => _membros.AsReadOnly();

    private Grupo() { }

    public static Grupo Criar(string nome, Guid donoId, DateTimeOffset agora)
    {
        var grupo = new Grupo { DonoId = donoId, CriadoEm = agora };
        grupo.Renomear(nome);
        grupo._membros.Add(new MembroDoGrupo(grupo.Id, donoId, Papel.Dono, agora));
        return grupo;
    }

    public void Renomear(string nome)
    {
        nome = nome?.Trim() ?? "";
        if (nome.Length == 0 || nome.Length > TamanhoMaximoDoNome)
            throw new RegraDeNegocioException($"O nome do bolão deve ter entre 1 e {TamanhoMaximoDoNome} caracteres.");
        Nome = nome;
    }

    public MembroDoGrupo AdicionarMembro(Guid usuarioId, DateTimeOffset agora)
    {
        var existente = _membros.FirstOrDefault(m => m.UsuarioId == usuarioId);
        if (existente is not null)
            return existente;

        var membro = new MembroDoGrupo(Id, usuarioId, Papel.Membro, agora);
        _membros.Add(membro);
        return membro;
    }

    public void DefinirPapel(Guid usuarioId, Papel papel)
    {
        if (papel == Papel.Dono)
            throw new RegraDeNegocioException("O dono do bolão não pode ser trocado.");

        var membro = _membros.FirstOrDefault(m => m.UsuarioId == usuarioId)
            ?? throw new RegraDeNegocioException("Usuário não é membro do bolão.");
        if (membro.Papel == Papel.Dono)
            throw new RegraDeNegocioException("O papel do dono não pode ser alterado.");

        membro.Papel = papel;
    }

    /// <summary>Cada um pode sair; organizador tira membro comum; só o dono tira admin. O dono nunca sai: exclui o bolão.</summary>
    public bool PodeRemover(Guid quemRemove, Guid usuarioId)
    {
        if (quemRemove == usuarioId)
            return EhMembro(usuarioId);
        var alvo = _membros.FirstOrDefault(m => m.UsuarioId == usuarioId);
        return alvo?.Papel switch
        {
            Papel.Membro => PodeOrganizar(quemRemove),
            Papel.Admin => quemRemove == DonoId,
            _ => false,
        };
    }

    public void RemoverMembro(Guid usuarioId)
    {
        var membro = _membros.FirstOrDefault(m => m.UsuarioId == usuarioId)
            ?? throw new RegraDeNegocioException("Usuário não é membro do bolão.");
        if (membro.Papel == Papel.Dono)
            throw new RegraDeNegocioException("Quem criou o bolão não pode sair dele, só excluí-lo.");
        _membros.Remove(membro);
    }

    public bool PodeOrganizar(Guid usuarioId) =>
        _membros.Any(m => m.UsuarioId == usuarioId && m.Papel is Papel.Dono or Papel.Admin);

    public bool EhMembro(Guid usuarioId) => _membros.Any(m => m.UsuarioId == usuarioId);
}

using Bolao.Domain.Comum;
using Bolao.Domain.Grupos;

namespace Bolao.Tests.Grupos;

public class GrupoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Dono = Guid.NewGuid();

    [Fact]
    public void Criar_adiciona_o_criador_como_dono()
    {
        var grupo = Grupo.Criar("  Família  ", Dono, Agora);

        Assert.Equal("Família", grupo.Nome);
        var membro = Assert.Single(grupo.Membros);
        Assert.Equal(Dono, membro.UsuarioId);
        Assert.Equal(Papel.Dono, membro.Papel);
        Assert.True(grupo.PodeOrganizar(Dono));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Nome_vazio_lanca(string nome) =>
        Assert.Throws<RegraDeNegocioException>(() => Grupo.Criar(nome, Dono, Agora));

    [Fact]
    public void Nome_longo_demais_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() => Grupo.Criar(new string('a', Grupo.TamanhoMaximoDoNome + 1), Dono, Agora));

    [Fact]
    public void Novo_membro_entra_como_membro_e_nao_organiza()
    {
        var grupo = Grupo.Criar("Trabalho", Dono, Agora);
        var ana = Guid.NewGuid();

        grupo.AdicionarMembro(ana, Agora);

        Assert.True(grupo.EhMembro(ana));
        Assert.False(grupo.PodeOrganizar(ana));
    }

    [Fact]
    public void Adicionar_membro_existente_nao_duplica()
    {
        var grupo = Grupo.Criar("Trabalho", Dono, Agora);
        var ana = Guid.NewGuid();

        var primeiro = grupo.AdicionarMembro(ana, Agora);
        var segundo = grupo.AdicionarMembro(ana, Agora.AddDays(1));

        Assert.Same(primeiro, segundo);
        Assert.Equal(2, grupo.Membros.Count);
    }

    [Fact]
    public void Admin_pode_organizar()
    {
        var grupo = Grupo.Criar("Trabalho", Dono, Agora);
        var ana = Guid.NewGuid();
        grupo.AdicionarMembro(ana, Agora);

        grupo.DefinirPapel(ana, Papel.Admin);

        Assert.True(grupo.PodeOrganizar(ana));
    }

    [Fact]
    public void Nao_e_possivel_promover_a_dono_nem_rebaixar_o_dono()
    {
        var grupo = Grupo.Criar("Trabalho", Dono, Agora);
        var ana = Guid.NewGuid();
        grupo.AdicionarMembro(ana, Agora);

        Assert.Throws<RegraDeNegocioException>(() => grupo.DefinirPapel(ana, Papel.Dono));
        Assert.Throws<RegraDeNegocioException>(() => grupo.DefinirPapel(Dono, Papel.Membro));
    }

    [Fact]
    public void Definir_papel_de_quem_nao_e_membro_lanca()
    {
        var grupo = Grupo.Criar("Trabalho", Dono, Agora);

        Assert.Throws<RegraDeNegocioException>(() => grupo.DefinirPapel(Guid.NewGuid(), Papel.Admin));
    }

    [Fact]
    public void Cada_um_sai_organizador_tira_membro_e_so_o_dono_tira_admin()
    {
        var grupo = Grupo.Criar("Trabalho", Dono, Agora);
        var (admin, outroAdmin, membro, outro) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        foreach (var id in new[] { admin, outroAdmin, membro, outro })
            grupo.AdicionarMembro(id, Agora);
        grupo.DefinirPapel(admin, Papel.Admin);
        grupo.DefinirPapel(outroAdmin, Papel.Admin);

        Assert.True(grupo.PodeRemover(membro, membro));
        Assert.True(grupo.PodeRemover(admin, membro));
        Assert.True(grupo.PodeRemover(Dono, admin));
        Assert.False(grupo.PodeRemover(membro, outro));
        Assert.False(grupo.PodeRemover(admin, outroAdmin));
        Assert.False(grupo.PodeRemover(admin, Dono));
        Assert.False(grupo.PodeRemover(Guid.NewGuid(), membro));
    }

    [Fact]
    public void Removido_deixa_de_ser_membro_e_o_dono_nunca_sai()
    {
        var grupo = Grupo.Criar("Trabalho", Dono, Agora);
        var ana = Guid.NewGuid();
        grupo.AdicionarMembro(ana, Agora);

        grupo.RemoverMembro(ana);

        Assert.False(grupo.EhMembro(ana));
        Assert.Throws<RegraDeNegocioException>(() => grupo.RemoverMembro(ana));
        Assert.Throws<RegraDeNegocioException>(() => grupo.RemoverMembro(Dono));
    }
}

using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Loterias;
using Bolao.Domain.Participacoes;
using Bolao.Infra.Identidade;

namespace Bolao.Infra.Tests;

/// <summary>Monta e grava um grupo com um bolão e uma participação do dono.</summary>
internal sealed record Cenario(Usuario Dono, Grupo Grupo, BolaoDoGrupo Bolao, Participacao Participacao)
{
    /// <summary>Data fixa no passado: os prazos do bolão ficam sempre no futuro em relação a ela.</summary>
    public static readonly DateTimeOffset Agora = new(2026, 12, 1, 9, 30, 0, TimeSpan.FromHours(-3));

    public static async Task<Cenario> CriarAsync(PostgresFixture banco, int dezenasPorJogo = 6)
    {
        var dono = await banco.CriarUsuarioAsync();
        var grupo = Grupo.Criar("Família", dono.Id, Agora);
        var bolao = BolaoDoGrupo.Criar(
            grupo.Id, "Virada 2026", Loteria.MegaDaVirada, 2_955, dezenasPorJogo,
            precoDaApostaSimples: 6.00m, valorPorPessoa: 50.00m,
            prazoParaJogos: new DateTimeOffset(2026, 12, 30, 18, 0, 0, TimeSpan.FromHours(-3)),
            prazoParaPagamento: new DateTimeOffset(2026, 12, 29, 18, 0, 0, TimeSpan.FromHours(-3)),
            criadoPorId: dono.Id, agora: Agora);
        var participacao = new Participacao(bolao.Id, dono.Id, Agora);

        await using var contexto = banco.CriarContexto();
        contexto.AddRange(grupo, bolao, participacao);
        await contexto.SaveChangesAsync();

        return new Cenario(dono, grupo, bolao, participacao);
    }
}

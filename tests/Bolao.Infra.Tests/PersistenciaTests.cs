using Bolao.Domain.Boloes;
using Bolao.Domain.Grupos;
using Bolao.Domain.Jogos;
using Bolao.Domain.Loterias;
using Bolao.Domain.Participacoes;
using Bolao.Domain.Resultados;
using Microsoft.EntityFrameworkCore;

namespace Bolao.Infra.Tests;

[Collection(ColecaoPostgres.Nome)]
public class PersistenciaTests(PostgresFixture banco)
{
    private static readonly DateTimeOffset Agora = Cenario.Agora;

    [Fact]
    public async Task Grupo_e_gravado_com_o_dono_como_membro_e_aceita_novos_membros()
    {
        var cenario = await Cenario.CriarAsync(banco);
        var novo = await banco.CriarUsuarioAsync();

        await using (var contexto = banco.CriarContexto())
        {
            var grupo = await contexto.Grupos.Include(g => g.Membros).SingleAsync(g => g.Id == cenario.Grupo.Id);
            Assert.Equal(Papel.Dono, Assert.Single(grupo.Membros).Papel);

            grupo.AdicionarMembro(novo.Id, Agora);
            grupo.DefinirPapel(novo.Id, Papel.Admin);
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
        {
            var grupo = await contexto.Grupos.Include(g => g.Membros).AsNoTracking().SingleAsync(g => g.Id == cenario.Grupo.Id);
            Assert.Equal(2, grupo.Membros.Count);
            Assert.True(grupo.PodeOrganizar(novo.Id));
        }
    }

    [Fact]
    public async Task Bolao_preserva_valores_e_grava_datas_em_utc()
    {
        var cenario = await Cenario.CriarAsync(banco, dezenasPorJogo: 8);

        await using var contexto = banco.CriarContexto();
        var bolao = await contexto.Boloes.AsNoTracking().SingleAsync(b => b.Id == cenario.Bolao.Id);

        Assert.Equal(Loteria.MegaDaVirada, bolao.Loteria);
        Assert.Equal(50.00m, bolao.ValorPorPessoa);
        Assert.Equal(168.00m, bolao.PrecoPorJogo);
        Assert.Equal(cenario.Bolao.PrazoParaJogos, bolao.PrazoParaJogos); // mesmo instante
        Assert.Equal(TimeSpan.Zero, bolao.PrazoParaJogos.Offset);           // lido em UTC
    }

    [Fact]
    public async Task Jogo_grava_dezenas_como_array_ordenado_e_a_chave()
    {
        var cenario = await Cenario.CriarAsync(banco);
        var jogo = new Jogo(cenario.Bolao.Id, cenario.Participacao.Id, 1, [42, 4, 23, 8, 16, 15], 6, Agora);
        var importado = new Jogo(cenario.Bolao.Id, cenario.Participacao.Id, 2, [1, 2, 3, 4, 5, 6], 6, Agora, copiadoDeJogoId: jogo.Id);

        await using (var contexto = banco.CriarContexto())
        {
            contexto.Jogos.AddRange(jogo, importado);
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
        {
            var jogos = await contexto.Jogos.AsNoTracking()
                .Where(j => j.BolaoId == cenario.Bolao.Id).OrderBy(j => j.Numero).ToListAsync();

            Assert.Equal([4, 8, 15, 16, 23, 42], jogos[0].Dezenas);
            Assert.Equal("04-08-15-16-23-42", jogos[0].Chave);
            Assert.Equal(jogo.Id, jogos[1].CopiadoDeJogoId);

            // Consulta por elemento do array traduzida para SQL (dezenas @> ...).
            Assert.Equal(1, await contexto.Jogos.CountAsync(j => j.BolaoId == cenario.Bolao.Id && j.Dezenas.Contains(42)));
        }
    }

    [Fact]
    public async Task Jogo_apostado_grava_a_data_em_utc_e_desmarcado_volta_a_nulo()
    {
        var cenario = await Cenario.CriarAsync(banco);
        var jogo = new Jogo(cenario.Bolao.Id, cenario.Participacao.Id, 1, [1, 2, 3, 4, 5, 6], 6, Agora);
        jogo.MarcarApostado(Agora);

        await using (var contexto = banco.CriarContexto())
        {
            contexto.Jogos.Add(jogo);
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
        {
            var lido = await contexto.Jogos.SingleAsync(j => j.Id == jogo.Id);
            Assert.Equal(Agora, lido.ApostadoEm);
            Assert.Equal(TimeSpan.Zero, lido.ApostadoEm!.Value.Offset);
            Assert.Equal(1, await contexto.Jogos.CountAsync(j => j.BolaoId == cenario.Bolao.Id && j.ApostadoEm != null));
            lido.DesmarcarApostado();
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
            Assert.Null((await contexto.Jogos.AsNoTracking().SingleAsync(j => j.Id == jogo.Id)).ApostadoEm);
    }

    [Fact]
    public async Task Participacao_sem_conta_grava_o_nome_e_o_banco_exige_conta_ou_nome()
    {
        var cenario = await Cenario.CriarAsync(banco);
        var semConta = Participacao.SemContaComNome(cenario.Bolao.Id, "Tia Cida", Agora);

        await using (var contexto = banco.CriarContexto())
        {
            contexto.Participacoes.Add(semConta);
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
        {
            var lida = await contexto.Participacoes.SingleAsync(p => p.Id == semConta.Id);
            Assert.Null(lida.UsuarioId);
            Assert.Equal("Tia Cida", lida.Nome);
            // Nem sem os dois, nem com conta e nome ao mesmo tempo.
            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => contexto.Database.ExecuteSqlRawAsync(
                "update participacoes set nome = null where id = {0}", semConta.Id));
            await Assert.ThrowsAsync<Npgsql.PostgresException>(() => contexto.Database.ExecuteSqlRawAsync(
                "update participacoes set usuario_id = {0} where id = {1}", cenario.Dono.Id, semConta.Id));
        }
    }

    [Fact]
    public async Task Jogo_repetido_no_mesmo_bolao_e_recusado_pelo_banco()
    {
        var cenario = await Cenario.CriarAsync(banco);

        await using var contexto = banco.CriarContexto();
        contexto.Jogos.AddRange(
            new Jogo(cenario.Bolao.Id, cenario.Participacao.Id, 1, [1, 2, 3, 4, 5, 6], 6, Agora),
            new Jogo(cenario.Bolao.Id, cenario.Participacao.Id, 2, [6, 5, 4, 3, 2, 1], 6, Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Mesmo_jogo_e_permitido_em_outro_bolao()
    {
        var virada = await Cenario.CriarAsync(banco);
        var outro = await Cenario.CriarAsync(banco);
        int[] dezenas = [1, 2, 3, 4, 5, 6];

        await using var contexto = banco.CriarContexto();
        contexto.Jogos.AddRange(
            new Jogo(virada.Bolao.Id, virada.Participacao.Id, 1, dezenas, 6, Agora),
            new Jogo(outro.Bolao.Id, outro.Participacao.Id, 1, dezenas, 6, Agora));

        await contexto.SaveChangesAsync();
    }

    [Fact]
    public async Task Cada_grupo_de_pessoas_tem_um_bolao_so()
    {
        var cenario = await Cenario.CriarAsync(banco);

        await using var contexto = banco.CriarContexto();
        contexto.Boloes.Add(BolaoDoGrupo.Criar(
            cenario.Grupo.Id, "Segundo", Loteria.MegaSena, 3_010, 6, 6.00m, 50.00m, Agora.AddDays(5), Agora.AddDays(5), cenario.Dono.Id, Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Numero_do_jogo_e_unico_no_bolao()
    {
        var cenario = await Cenario.CriarAsync(banco);

        await using var contexto = banco.CriarContexto();
        contexto.Jogos.AddRange(
            new Jogo(cenario.Bolao.Id, cenario.Participacao.Id, 1, [1, 2, 3, 4, 5, 6], 6, Agora),
            new Jogo(cenario.Bolao.Id, cenario.Participacao.Id, 1, [7, 8, 9, 10, 11, 12], 6, Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Jogo_nao_pode_apontar_para_bolao_diferente_do_da_participacao()
    {
        var cenario = await Cenario.CriarAsync(banco);
        var outro = await Cenario.CriarAsync(banco);

        await using var contexto = banco.CriarContexto();
        contexto.Jogos.Add(new Jogo(outro.Bolao.Id, cenario.Participacao.Id, 1, [1, 2, 3, 4, 5, 6], 6, Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Usuario_participa_uma_vez_por_bolao()
    {
        var cenario = await Cenario.CriarAsync(banco);

        await using var contexto = banco.CriarContexto();
        contexto.Participacoes.Add(new Participacao(cenario.Bolao.Id, cenario.Dono.Id, Agora));

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }

    [Fact]
    public async Task Pagamento_e_recebimento_sao_persistidos()
    {
        var cenario = await Cenario.CriarAsync(banco);

        await using (var contexto = banco.CriarContexto())
        {
            var participacao = await contexto.Participacoes.SingleAsync(p => p.Id == cenario.Participacao.Id);
            participacao.MarcarPago(Agora);
            participacao.MarcarPremioRecebido(Agora.AddDays(40));
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
        {
            var participacao = await contexto.Participacoes.AsNoTracking().SingleAsync(p => p.Id == cenario.Participacao.Id);
            Assert.True(participacao.Pagou);
            Assert.Equal(Agora.AddDays(40), participacao.PremioRecebidoEm);
        }
    }

    [Fact]
    public async Task Resultado_buscado_e_unico_por_concurso_e_o_digitado_por_bolao()
    {
        var concurso = Random.Shared.Next(100_000, 900_000);
        var cenario = await Cenario.CriarAsync(banco);
        Resultado Digitado() => Resultado.InformadoManualmente(
            cenario.Bolao.Id, Loteria.MegaSena, concurso, [42, 4, 23, 8, 16, 15], cenario.Bolao.CriadoPorId, Agora);

        await using (var contexto = banco.CriarContexto())
        {
            contexto.Resultados.Add(Resultado.ObtidoDaApi(Loteria.MegaSena, concurso, [1, 2, 3, 4, 5, 6], Agora));
            contexto.Resultados.Add(Digitado());
            await contexto.SaveChangesAsync();
        }

        await using (var contexto = banco.CriarContexto())
        {
            var digitado = await contexto.Resultados.AsNoTracking().SingleAsync(r => r.BolaoId == cenario.Bolao.Id);
            Assert.Equal([4, 8, 15, 16, 23, 42], digitado.ParaConferencia().Dezenas);
        }

        foreach (var repetido in new[] { Digitado(), Resultado.ObtidoDaApi(Loteria.MegaSena, concurso, [1, 2, 3, 4, 5, 7], Agora) })
        {
            await using var contexto = banco.CriarContexto();
            contexto.Resultados.Add(repetido);
            await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Email_e_unico_no_banco()
    {
        var existente = await banco.CriarUsuarioAsync();

        await using var contexto = banco.CriarContexto();
        contexto.Users.Add(new Identidade.Usuario
        {
            Nome = "Outro",
            UserName = "outro" + Guid.NewGuid().ToString("N")[..8],
            NormalizedUserName = "OUTRO" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            Email = existente.Email,
            NormalizedEmail = existente.NormalizedEmail,
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => contexto.SaveChangesAsync());
    }
}

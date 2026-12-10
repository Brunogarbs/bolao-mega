using Bolao.Domain.Loterias;
using Bolao.Infra.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace Bolao.Infra.Tests;

[Collection(ColecaoPostgres.Nome)]
public class MigrationsTests(PostgresFixture banco)
{
    [Fact]
    public async Task Modelo_nao_tem_mudancas_sem_migration()
    {
        await using var contexto = banco.CriarContexto();

        Assert.False(contexto.Database.HasPendingModelChanges(),
            "O modelo mudou sem migration. Rode: dotnet ef migrations add <Nome> --project src/Bolao.Infra --output-dir Persistencia/Migrations");
        Assert.Empty(await contexto.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Grupo_com_varios_boloes_e_separado_sem_perder_pessoas_nem_jogos()
    {
        var conexao = new NpgsqlConnectionStringBuilder(banco.ConnectionString) { Database = "separacao_" + Guid.NewGuid().ToString("N") };
        var options = new DbContextOptionsBuilder<BolaoDbContext>();
        BolaoDbContext.Configurar(options, conexao.ConnectionString);
        await using var contexto = new BolaoDbContext(options.Options);
        await contexto.GetService<IMigrator>().MigrateAsync("AutenticacaoEResultadoManual");

        await contexto.Database.ExecuteSqlRawAsync("""
            INSERT INTO usuarios (id, nome, user_name, email_confirmed, phone_number_confirmed, two_factor_enabled, lockout_enabled, access_failed_count)
            SELECT ('00000000-0000-0000-0000-00000000000' || n)::uuid, 'u' || n, 'u' || n, true, false, false, true, 0 FROM generate_series(1, 2) n;
            INSERT INTO grupos VALUES ('10000000-0000-0000-0000-000000000000', 'Família', '00000000-0000-0000-0000-000000000001', now());
            INSERT INTO membros_do_grupo (id, grupo_id, usuario_id, papel, entrou_em) VALUES
                (gen_random_uuid(), '10000000-0000-0000-0000-000000000000', '00000000-0000-0000-0000-000000000001', 'Dono', now()),
                (gen_random_uuid(), '10000000-0000-0000-0000-000000000000', '00000000-0000-0000-0000-000000000002', 'Membro', now());
            INSERT INTO boloes (id, grupo_id, nome, loteria, concurso, dezenas_por_jogo, preco_da_aposta_simples, valor_por_pessoa,
                prazo_para_jogos, prazo_para_pagamento, criado_por_id, criado_em)
            SELECT ('20000000-0000-0000-0000-00000000000' || n)::uuid, '10000000-0000-0000-0000-000000000000', 'Bolão ' || n, 'MegaSena', n, 6, 6, 50,
                now(), now(), '00000000-0000-0000-0000-000000000001', now() + n * interval '1 minute' FROM generate_series(1, 2) n;
            INSERT INTO participacoes (id, bolao_id, usuario_id, entrou_em)
            SELECT b.id, b.id, '00000000-0000-0000-0000-000000000002', now() FROM boloes b;
            INSERT INTO jogos (id, bolao_id, participacao_id, numero, dezenas, chave, precisa_de_ajuste, criado_em, atualizado_em)
            SELECT gen_random_uuid(), b.id, b.id, 1, ARRAY[1,2,3,4,5,6], '01-02-03-04-05-06', false, now(), now() FROM boloes b;
            """);

        await contexto.Database.MigrateAsync();

        var boloes = await contexto.Boloes.AsNoTracking().OrderBy(b => b.Concurso).ToListAsync();
        Assert.Equal(new Guid("10000000-0000-0000-0000-000000000000"), boloes[0].GrupoId);   // o mais antigo fica com o original
        Assert.NotEqual(boloes[0].GrupoId, boloes[1].GrupoId);
        foreach (var bolao in boloes)
        {
            var grupo = await contexto.Grupos.Include(g => g.Membros).AsNoTracking().SingleAsync(g => g.Id == bolao.GrupoId);
            Assert.Equal(bolao.Nome, grupo.Nome);
            Assert.Equal(2, grupo.Membros.Count);
            Assert.Single(grupo.Membros, m => m.Papel == Domain.Grupos.Papel.Dono);
            Assert.Equal(1, await contexto.Jogos.CountAsync(j => j.BolaoId == bolao.Id));
        }
    }

    [Fact]
    public async Task Resultado_digitado_fica_so_no_bolao_de_quem_digitou()
    {
        var conexao = new NpgsqlConnectionStringBuilder(banco.ConnectionString) { Database = "digitado_" + Guid.NewGuid().ToString("N") };
        var options = new DbContextOptionsBuilder<BolaoDbContext>();
        BolaoDbContext.Configurar(options, conexao.ConnectionString);
        await using var contexto = new BolaoDbContext(options.Options);
        await contexto.GetService<IMigrator>().MigrateAsync("PixEBilhetes");

        await contexto.Database.ExecuteSqlRawAsync("""
            INSERT INTO usuarios (id, nome, user_name, email_confirmed, phone_number_confirmed, two_factor_enabled, lockout_enabled, access_failed_count)
            SELECT ('00000000-0000-0000-0000-00000000000' || n)::uuid, 'u' || n, 'u' || n, true, false, false, true, 0 FROM generate_series(1, 2) n;
            INSERT INTO grupos (id, nome, dono_id, criado_em)
            SELECT ('10000000-0000-0000-0000-00000000000' || n)::uuid, 'g' || n, ('00000000-0000-0000-0000-00000000000' || n)::uuid, now() FROM generate_series(1, 2) n;
            INSERT INTO membros_do_grupo (id, grupo_id, usuario_id, papel, entrou_em) SELECT gen_random_uuid(), id, dono_id, 'Dono', now() FROM grupos;
            INSERT INTO boloes (id, grupo_id, nome, loteria, concurso, dezenas_por_jogo, preco_da_aposta_simples, valor_por_pessoa,
                prazo_para_jogos, prazo_para_pagamento, criado_por_id, criado_em)
            SELECT id, id, nome, 'MegaSena', 100, 6, 6, 50, now() - interval '1 day', now(), dono_id, now() FROM grupos;
            INSERT INTO resultados (id, loteria, concurso, dezenas, fonte, registrado_por_id, registrado_em) VALUES
                (gen_random_uuid(), 'MegaSena', 100, ARRAY[1,2,3,4,5,6], 'Manual', '00000000-0000-0000-0000-000000000001', now()),
                (gen_random_uuid(), 'MegaSena', 101, ARRAY[1,2,3,4,5,6], 'Api', NULL, now());
            """);

        await contexto.Database.MigrateAsync();

        var resultados = await contexto.Resultados.AsNoTracking().OrderBy(r => r.Concurso).ToListAsync();
        Assert.Equal([new Guid("10000000-0000-0000-0000-000000000001"), null], resultados.Select(r => r.BolaoId));
        Assert.Equal([1, 2, 3, 4, 5, 6], resultados[0].Dezenas);
    }

    [Fact]
    public async Task Precos_da_aposta_simples_vem_carregados()
    {
        await using var contexto = banco.CriarContexto();

        var precos = await contexto.PrecosDaAposta.AsNoTracking().ToDictionaryAsync(p => p.Loteria, p => p.PrecoDaApostaSimples);

        Assert.Equal(6.00m, precos[Loteria.MegaSena]);
        Assert.Equal(6.00m, precos[Loteria.MegaDaVirada]);
    }
}

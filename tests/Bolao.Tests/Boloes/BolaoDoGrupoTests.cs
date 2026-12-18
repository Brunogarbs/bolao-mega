using Bolao.Domain.Boloes;
using Bolao.Domain.Comum;
using Bolao.Domain.Loterias;
using Bolao.Domain.Resultados;
using Bolao.Domain.Participacoes;

namespace Bolao.Tests.Boloes;

public class BolaoDoGrupoTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Prazo = new(2026, 12, 30, 21, 0, 0, TimeSpan.Zero);

    private static BolaoDoGrupo Criar(
        string nome = "Virada 2026", int concurso = 2955, int dezenas = 8, decimal preco = 6m,
        decimal valorPorPessoa = 50m, DateTimeOffset? prazoJogos = null, DateTimeOffset? prazoPagamento = null) =>
        BolaoDoGrupo.Criar(Guid.NewGuid(), nome, Loteria.MegaDaVirada, concurso, dezenas, preco, valorPorPessoa,
            prazoJogos ?? Prazo, prazoPagamento ?? Prazo, Guid.NewGuid(), Agora);

    [Fact]
    public void Bolao_valido_calcula_o_preco_por_jogo()
    {
        var bolao = Criar(dezenas: 8);

        Assert.Equal(168m, bolao.PrecoPorJogo);
        Assert.Equal(50m, bolao.ValorPorPessoa);
        Assert.Null(bolao.ValorDoPremio);
    }

    [Fact]
    public void So_e_recusado_o_valor_que_o_banco_nao_guarda()
    {
        Assert.Equal(9_999_999_999.99m, Criar(valorPorPessoa: 9_999_999_999.99m).ValorPorPessoa);
        Assert.Throws<RegraDeNegocioException>(() => Criar(valorPorPessoa: 10_000_000_000m));
        Assert.Throws<RegraDeNegocioException>(() => Criar(preco: 100_000_000m));

        var bolao = Criar();
        bolao.InformarPremio(9_999_999_999.99m, Agora);
        Assert.Throws<RegraDeNegocioException>(() => bolao.InformarPremio(10_000_000_000m, Agora));
    }

    [Fact]
    public void Jogos_cabem_ate_o_teto_do_bolao()
    {
        BolaoDoGrupo.GarantirQueJogosCabem(0, BolaoDoGrupo.MaximoDeJogos);
        BolaoDoGrupo.GarantirQueJogosCabem(BolaoDoGrupo.MaximoDeJogos - 1, 1);
        BolaoDoGrupo.GarantirQueJogosCabem(BolaoDoGrupo.MaximoDeJogos + 5, 0); // bolão antigo, acima do teto, sem nada novo
    }

    [Theory]
    [InlineData(2_000, 1, "não cabe mais nenhum")]
    [InlineData(1_999, 2, "só cabe mais 1.")]
    [InlineData(1_500, 501, "só cabem mais 500")]
    public void Acima_do_teto_de_jogos_e_erro_que_diz_quantos_cabem(int existentes, int novos, string trecho) =>
        Assert.Contains(trecho, Assert.Throws<RegraDeNegocioException>(() => BolaoDoGrupo.GarantirQueJogosCabem(existentes, novos)).Message);

    [Fact]
    public void Cada_pessoa_cria_bolao_ate_o_teto()
    {
        BolaoDoGrupo.GarantirQuePodeCriarMais(BolaoDoGrupo.MaximoPorCriador - 1);
        Assert.Throws<RegraDeNegocioException>(() => BolaoDoGrupo.GarantirQuePodeCriarMais(BolaoDoGrupo.MaximoPorCriador));
    }

    [Fact]
    public void Aceita_jogos_somente_antes_do_prazo()
    {
        var bolao = Criar();

        Assert.True(bolao.AceitaJogos(Prazo.AddTicks(-1)));
        Assert.False(bolao.AceitaJogos(Prazo));
    }

    [Fact]
    public void Sorteio_antes_do_dia_do_prazo_e_suspeito()
    {
        // 23h59 do dia 30 em Brasília já é dia 31 em UTC.
        var bolao = Criar(prazoJogos: new DateTimeOffset(2026, 12, 31, 2, 59, 0, TimeSpan.Zero));

        Assert.True(bolao.SorteadoAntesDoPrazo(new DateOnly(2026, 12, 29)));
        Assert.False(bolao.SorteadoAntesDoPrazo(new DateOnly(2026, 12, 30)));
    }

    [Fact]
    public void So_quem_criou_pode_excluir()
    {
        var bolao = Criar();

        Assert.True(bolao.PodeSerExcluidoPor(bolao.CriadoPorId));
        Assert.False(bolao.PodeSerExcluidoPor(Guid.NewGuid()));
    }

    [Fact]
    public void Nome_de_busca_acompanha_o_nome_sem_acentos()
    {
        var bolao = Criar(nome: "Bolão da  Família");
        Assert.Equal("bolao da familia", bolao.NomeDeBusca);
        Assert.False(bolao.ApareceNaBusca);

        bolao.Editar(Dados(bolao) with { Nome = "Virada Ótima" }, temJogos: false, temPagantes: false, resultadoAtual: null, resultadoDoNovo: null, Agora);

        Assert.Equal("virada otima", bolao.NomeDeBusca);
    }

    private static DadosDoBolao Dados(BolaoDoGrupo b) => new(
        b.Nome, b.Loteria, b.Concurso, b.DezenasPorJogo, b.PrecoDaApostaSimples, b.ValorPorPessoa, b.PrazoParaJogos, b.PrazoParaPagamento, b.ApareceNaBusca);

    private static Resultado Sorteado(int concurso, DateTimeOffset em, DateOnly? data = null) =>
        Resultado.ObtidoDaApi(Loteria.MegaDaVirada, concurso, [1, 2, 3, 4, 5, 6], em, data);

    [Fact]
    public void Trocar_o_concurso_e_voltar_nao_reabre_os_jogos_depois_do_sorteio()
    {
        var bolao = Criar();
        var certo = Dados(bolao);
        var depois = Prazo.AddDays(2);
        // Pela hora em que o resultado foi gravado e, se ela for tardia, pela data do sorteio.
        foreach (var resultado in new[] { Sorteado(certo.Concurso, Prazo.AddDays(1)), Sorteado(certo.Concurso, Prazo.AddDays(90), DateOnly.FromDateTime(Prazo.AddDays(1).Date)) })
        {
            var reaberto = certo with { Concurso = 9999, PrazoParaJogos = depois.AddDays(1) };
            Assert.Throws<RegraDeNegocioException>(() => bolao.Editar(reaberto, true, true, resultado, null, depois));
            bolao.Editar(certo with { Concurso = 9999 }, true, true, resultado, null, depois);
            bolao.Editar(reaberto, true, true, null, null, depois);

            Assert.Throws<RegraDeNegocioException>(() => bolao.Editar(reaberto with { Concurso = certo.Concurso }, true, true, null, resultado, depois));

            bolao = Criar();
        }
    }

    [Fact]
    public void Resultado_so_e_digitado_depois_do_prazo_dos_jogos()
    {
        var bolao = Criar();

        Assert.Throws<RegraDeNegocioException>(() => bolao.GarantirQueAceitaResultado(Prazo.AddSeconds(-1)));
        bolao.GarantirQueAceitaResultado(Prazo);
    }

    [Fact]
    public void Editar_sem_travas_muda_tudo()
    {
        var bolao = Criar();
        var novos = new DadosDoBolao("Outro", Loteria.MegaSena, 3000, 6, 7m, 20m, Prazo.AddDays(1), Prazo.AddDays(2), ApareceNaBusca: true);

        bolao.Editar(novos, temJogos: false, temPagantes: false, resultadoAtual: null, resultadoDoNovo: null, Agora);

        Assert.Equal(novos, Dados(bolao));
    }

    [Fact]
    public void Com_jogos_pagamentos_e_prazos_vencidos_ainda_corrige_nome_e_concurso()
    {
        var bolao = Criar();

        bolao.Editar(Dados(bolao) with { Nome = "Certo", Concurso = 3104 }, temJogos: true, temPagantes: true, resultadoAtual: Sorteado(2955, Prazo.AddDays(2)), resultadoDoNovo: Sorteado(3104, Prazo.AddDays(2)), Prazo.AddDays(3));

        Assert.Equal("Certo", bolao.Nome);
        Assert.Equal(3104, bolao.Concurso);
    }

    [Fact]
    public void Editar_respeita_o_que_ja_foi_combinado()
    {
        var bolao = Criar();
        var antes = Dados(bolao);
        void Recusa(DadosDoBolao dados, bool jogos = false, bool pagantes = false, bool resultado = false) =>
            Assert.Throws<RegraDeNegocioException>(() => bolao.Editar(dados, jogos, pagantes, resultado ? Sorteado(antes.Concurso, Agora) : null, null, Agora));

        Recusa(antes with { DezenasPorJogo = 9 }, jogos: true);
        Recusa(antes with { ValorPorPessoa = 60m }, pagantes: true);
        Recusa(antes with { PrazoParaJogos = Prazo.AddDays(1) }, resultado: true);
        Recusa(antes with { PrazoParaJogos = Agora });
        Recusa(antes with { PrazoParaPagamento = Agora.AddDays(-1) });
        Recusa(antes with { Nome = "Não pode ficar pela metade", Concurso = 0 });

        Assert.Equal(antes, Dados(bolao));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(21)]
    public void Modalidade_fora_de_6_a_20_lanca(int dezenas) =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(dezenas: dezenas));

    [Fact]
    public void Nome_vazio_lanca() => Assert.Throws<RegraDeNegocioException>(() => Criar(nome: " "));

    [Fact]
    public void Nome_longo_demais_lanca() =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(nome: new string('a', BolaoDoGrupo.TamanhoMaximoDoNome + 1)));

    [Fact]
    public void Concurso_invalido_lanca() => Assert.Throws<RegraDeNegocioException>(() => Criar(concurso: 0));

    [Theory]
    [InlineData("0")]
    [InlineData("6.001")]
    public void Preco_da_aposta_invalido_lanca(string preco) =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(preco: decimal.Parse(preco, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void Valor_por_pessoa_invalido_lanca() => Assert.Throws<RegraDeNegocioException>(() => Criar(valorPorPessoa: 0m));

    [Fact]
    public void Prazos_no_passado_lancam()
    {
        Assert.Throws<RegraDeNegocioException>(() => Criar(prazoJogos: Agora));
        Assert.Throws<RegraDeNegocioException>(() => Criar(prazoPagamento: Agora.AddDays(-1)));
    }

    [Fact]
    public void Informar_premio_registra_valor_e_data()
    {
        var bolao = Criar();

        bolao.InformarPremio(12_345.67m, Prazo.AddDays(5));

        Assert.Equal(12_345.67m, bolao.ValorDoPremio);
        Assert.Equal(Prazo.AddDays(5), bolao.PremioInformadoEm);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("10.001")]
    public void Premio_invalido_lanca(string valor) =>
        Assert.Throws<RegraDeNegocioException>(() =>
            Criar().InformarPremio(decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture), Agora));

    [Fact]
    public void Sai_quem_nao_pagou_e_nao_tem_jogo_que_possa_ter_sido_apostado()
    {
        var bolao = Criar();
        var participacao = new Participacao(bolao.Id, Guid.NewGuid(), Agora);

        bolao.GarantirQuePodeSair(participacao, temJogos: true, temJogoApostado: false, Prazo.AddTicks(-1));
        bolao.GarantirQuePodeSair(participacao, temJogos: false, temJogoApostado: false, Prazo);
        Assert.Throws<RegraDeNegocioException>(() => bolao.GarantirQuePodeSair(participacao, temJogos: true, temJogoApostado: false, Prazo));
        // Apostado antes do prazo também prende: o jogo já está no bilhete.
        Assert.Throws<RegraDeNegocioException>(() => bolao.GarantirQuePodeSair(participacao, temJogos: true, temJogoApostado: true, Agora));

        participacao.MarcarPago(Agora);
        Assert.Throws<RegraDeNegocioException>(() => bolao.GarantirQuePodeSair(participacao, temJogos: false, temJogoApostado: false, Agora));
    }
}

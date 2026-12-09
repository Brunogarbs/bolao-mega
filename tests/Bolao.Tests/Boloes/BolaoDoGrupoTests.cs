using Bolao.Domain.Boloes;
using Bolao.Domain.Comum;
using Bolao.Domain.Loterias;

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
    public void Aceita_jogos_somente_antes_do_prazo()
    {
        var bolao = Criar();

        Assert.True(bolao.AceitaJogos(Prazo.AddTicks(-1)));
        Assert.False(bolao.AceitaJogos(Prazo));
    }

    [Fact]
    public void So_quem_criou_pode_excluir()
    {
        var bolao = Criar();

        Assert.True(bolao.PodeSerExcluidoPor(bolao.CriadoPorId));
        Assert.False(bolao.PodeSerExcluidoPor(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(21)]
    public void Modalidade_fora_de_6_a_20_lanca(int dezenas) =>
        Assert.Throws<RegraDeNegocioException>(() => Criar(dezenas: dezenas));

    [Fact]
    public void Nome_vazio_lanca() => Assert.Throws<RegraDeNegocioException>(() => Criar(nome: " "));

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
}

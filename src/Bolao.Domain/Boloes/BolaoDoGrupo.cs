using Bolao.Domain.Comum;
using Bolao.Domain.Importacao;
using Bolao.Domain.Participacoes;
using Bolao.Domain.Jogos;
using Bolao.Domain.Loterias;
using Bolao.Domain.Pagamentos;
using Bolao.Domain.Resultados;

namespace Bolao.Domain.Boloes;

/// <summary>O bolão: um concurso jogado pelas pessoas do seu grupo, que é só dele ("Bolao" colide com o namespace raiz, daí o nome). Todos os jogos têm a mesma quantidade de dezenas e todos pagam o mesmo valor.</summary>
public sealed class BolaoDoGrupo : Entidade
{
    public const int TamanhoMaximoDoNome = 100;
    public const int MaximoDeJogos = 2_000;
    /// <summary>Quantos bolões a mesma pessoa pode ter criado (participar dos outros não conta).</summary>
    public const int MaximoPorCriador = 50;

    public Guid GrupoId { get; private init; }
    public string Nome { get; private set; } = null!;
    public Loteria Loteria { get; private set; }
    public int Concurso { get; private set; }
    public int DezenasPorJogo { get; private set; }
    public decimal PrecoDaApostaSimples { get; private set; }
    public decimal ValorPorPessoa { get; private set; }
    public DateTimeOffset PrazoParaJogos { get; private set; }
    public DateTimeOffset PrazoParaPagamento { get; private set; }

    /// <summary>Código curto para achar o bolão na busca. Gerado pelo banco (aleatório e único); não dá acesso, só deixa pedir.</summary>
    public string Codigo { get; private init; } = null!;

    /// <summary>O organizador deixa qualquer pessoa com conta achar o bolão pelo nome.</summary>
    public bool ApareceNaBusca { get; private set; }

    /// <summary>Nome sem acentos nem maiúsculas, para a busca.</summary>
    public string NomeDeBusca { get; private set; } = "";

    public Guid CriadoPorId { get; private init; }

    /// <summary>Identifica o envio do formulário: o mesmo envio repetido (toque duplo, internet ruim) não cria outro bolão.</summary>
    public Guid? ChaveDeEnvio { get; private init; }
    public DateTimeOffset CriadoEm { get; private init; }

    /// <summary>Valor total recebido (líquido), informado pelo organizador depois do sorteio.</summary>
    public decimal? ValorDoPremio { get; private set; }
    public DateTimeOffset? PremioInformadoEm { get; private set; }

    /// <summary>Para onde cada um manda a sua parte. O app só mostra a chave; o dinheiro não passa por ele.</summary>
    public TipoDeChavePix? TipoDaChavePix { get; private set; }
    public string? ChavePix { get; private set; }
    public string? RecebedorDoPix { get; private set; }

    public decimal PrecoPorJogo => PrecoDoJogo.Calcular(DezenasPorJogo, PrecoDaApostaSimples);

    private BolaoDoGrupo() { }

    public static BolaoDoGrupo Criar(
        Guid grupoId,
        string nome,
        Loteria loteria,
        int concurso,
        int dezenasPorJogo,
        decimal precoDaApostaSimples,
        decimal valorPorPessoa,
        DateTimeOffset prazoParaJogos,
        DateTimeOffset prazoParaPagamento,
        Guid criadoPorId,
        DateTimeOffset agora,
        bool apareceNaBusca = false,
        Guid? chaveDeEnvio = null)
    {
        if (prazoParaJogos <= agora || prazoParaPagamento <= agora)
            throw new RegraDeNegocioException("Os prazos devem ser no futuro.");

        var bolao = new BolaoDoGrupo { GrupoId = grupoId, CriadoPorId = criadoPorId, CriadoEm = agora, ChaveDeEnvio = chaveDeEnvio };
        bolao.Definir(new DadosDoBolao(
            nome, loteria, concurso, dezenasPorJogo, precoDaApostaSimples, valorPorPessoa, prazoParaJogos, prazoParaPagamento, apareceNaBusca));
        return bolao;
    }

    /// <summary>
    /// Corrige os dados sem mudar o que já foi combinado: o tamanho dos jogos trava no primeiro jogo e o valor, no
    /// primeiro pagamento. Com o resultado conhecido o prazo dos jogos não muda, senão daria para jogar sabendo as
    /// dezenas; trocar o concurso e depois voltar também não serve para isso.
    /// </summary>
    /// <param name="resultadoAtual">O que vale para o concurso que o bolão tem hoje.</param>
    /// <param name="resultadoDoNovo">O que vale para o concurso informado em <paramref name="dados"/>.</param>
    public void Editar(DadosDoBolao dados, bool temJogos, bool temPagantes, Resultado? resultadoAtual, Resultado? resultadoDoNovo, DateTimeOffset agora)
    {
        if (temJogos && dados.DezenasPorJogo != DezenasPorJogo)
            throw new RegraDeNegocioException("O bolão já tem jogos: a quantidade de dezenas não pode mais mudar.");
        if (temPagantes && dados.ValorPorPessoa != ValorPorPessoa)
            throw new RegraDeNegocioException("Já tem gente que pagou: o valor por pessoa não pode mais mudar.");

        // Prazo que já passou pode continuar como está; o que muda tem que ir para o futuro.
        if ((dados.PrazoParaJogos != PrazoParaJogos && dados.PrazoParaJogos <= agora)
            || (dados.PrazoParaPagamento != PrazoParaPagamento && dados.PrazoParaPagamento <= agora))
            throw new RegraDeNegocioException("Os prazos devem ser no futuro.");
        if ((resultadoAtual ?? resultadoDoNovo) is not null && dados.PrazoParaJogos != PrazoParaJogos)
            throw new RegraDeNegocioException("Este concurso já tem resultado: o prazo para jogos não pode mais mudar.");
        var mudouDeConcurso = dados.Loteria != Loteria || dados.Concurso != Concurso;
        if (mudouDeConcurso && temJogos && resultadoDoNovo is not null && ConhecidoAntesDoPrazo(resultadoDoNovo))
            throw new RegraDeNegocioException("O resultado desse concurso saiu quando este bolão ainda aceitava jogos, então ele não pode ser usado aqui.");

        Definir(dados);
    }

    private void Definir(DadosDoBolao dados)
    {
        var nome = dados.Nome?.Trim() ?? "";
        if (nome.Length == 0 || nome.Length > TamanhoMaximoDoNome)
            throw new RegraDeNegocioException($"O nome do bolão deve ter entre 1 e {TamanhoMaximoDoNome} caracteres.");
        if (dados.Concurso <= 0)
            throw new RegraDeNegocioException("Número do concurso inválido.");
        if (!MegaSena.QuantidadeDeDezenasPorJogoValida(dados.DezenasPorJogo))
            throw new RegraDeNegocioException($"O bolão deve ter entre {MegaSena.MinimoDezenasPorJogo} e {MegaSena.MaximoDezenasPorJogo} dezenas por jogo.");
        if (dados.PrecoDaApostaSimples is <= 0 or > Dinheiro.MaximoDoPrecoDaAposta || !Dinheiro.EstaEmCentavos(dados.PrecoDaApostaSimples))
            throw new RegraDeNegocioException("Preço da aposta simples inválido.");
        Arrecadacao.GarantirValorPorPessoa(dados.ValorPorPessoa);
        if (dados.ValorPorPessoa > Dinheiro.Maximo)
            throw new RegraDeNegocioException("Valor por pessoa inválido.");

        Nome = nome;
        NomeDeBusca = BuscaDeNome.Normalizar(nome);
        ApareceNaBusca = dados.ApareceNaBusca;
        Loteria = dados.Loteria;
        Concurso = dados.Concurso;
        DezenasPorJogo = dados.DezenasPorJogo;
        PrecoDaApostaSimples = dados.PrecoDaApostaSimples;
        ValorPorPessoa = dados.ValorPorPessoa;
        PrazoParaJogos = dados.PrazoParaJogos;
        PrazoParaPagamento = dados.PrazoParaPagamento;
    }

    /// <summary>
    /// Sair apaga a participação e os jogos dela. Não dá com pagamento registrado (há dinheiro a devolver) nem com
    /// jogos depois do prazo (podem já ter sido apostados).
    /// </summary>
    public void GarantirQuePodeSair(Participacao participacao, bool temJogos, bool temJogoApostado, DateTimeOffset agora)
    {
        if (participacao.Pagou)
            throw new RegraDeNegocioException("O pagamento está registrado. Antes, o organizador precisa devolver o valor e desfazer o pagamento.");
        if (temJogoApostado)
            throw new RegraDeNegocioException("Há jogos já apostados na lotérica. Antes, o organizador precisa desmarcá-los.");
        if (temJogos && !AceitaJogos(agora))
            throw new RegraDeNegocioException("O prazo dos jogos já acabou e eles podem ter sido apostados. Quem tem jogos fica no bolão.");
    }

    public bool AceitaJogos(DateTimeOffset agora) => agora < PrazoParaJogos;

    /// <summary>
    /// O sorteio foi antes do dia em que os jogos fecham: quase sempre é número de concurso errado, e o bolão
    /// aceitaria jogo com resultado conhecido. O dia é o de Brasília.
    /// </summary>
    public bool SorteadoAntesDoPrazo(DateOnly dataDoSorteio) =>
        dataDoSorteio < DateOnly.FromDateTime(PrazoParaJogos.ToOffset(TimeSpan.FromHours(-3)).DateTime);

    /// <summary>Havia como cadastrar jogo já sabendo as dezenas.</summary>
    private bool ConhecidoAntesDoPrazo(Resultado resultado) =>
        resultado.RegistradoEm < PrazoParaJogos || (resultado.DataDoSorteio is { } data && SorteadoAntesDoPrazo(data));

    /// <summary>O organizador só digita o resultado depois que o bolão para de aceitar jogos.</summary>
    public void GarantirQueAceitaResultado(DateTimeOffset agora)
    {
        if (AceitaJogos(agora))
            throw new RegraDeNegocioException("O resultado só pode ser informado depois do prazo dos jogos.");
    }

    /// <summary>Só quem criou o bolão pode excluí-lo; nem os admins podem.</summary>
    public bool PodeSerExcluidoPor(Guid usuarioId) => usuarioId == CriadoPorId;

    public static void GarantirQuePodeCriarMais(int jaCriados)
    {
        if (jaCriados >= MaximoPorCriador)
            throw new RegraDeNegocioException($"Você já criou {MaximoPorCriador} bolões, o máximo por pessoa. Exclua algum antigo para criar outro.");
    }

    /// <param name="existentes">Jogos já gravados no bolão, sem contar os novos.</param>
    public static void GarantirQueJogosCabem(int existentes, int novos)
    {
        if (novos == 0 || existentes + novos <= MaximoDeJogos)
            return;
        var cabem = Math.Max(0, MaximoDeJogos - existentes);
        throw new RegraDeNegocioException($"Cada bolão guarda até {MaximoDeJogos} jogos, e neste " + cabem switch
        {
            0 => "não cabe mais nenhum.",
            1 => "só cabe mais 1.",
            _ => $"só cabem mais {cabem}.",
        });
    }

    /// <summary>Só quem criou: um admin não pode desviar os pagamentos para a própria chave.</summary>
    public bool PodeDefinirPix(Guid usuarioId) => usuarioId == CriadoPorId;

    public void DefinirPix(ChavePix chave, string recebedor)
    {
        recebedor = recebedor?.Trim() ?? "";
        if (recebedor.Length > TamanhoMaximoDoNome || PixCopiaECola.NomeDoRecebedor(recebedor).Length == 0)
            throw new RegraDeNegocioException("Informe o nome de quem recebe o Pix.");
        (TipoDaChavePix, ChavePix, RecebedorDoPix) = (chave.Tipo, chave.Valor, recebedor);
    }

    public void RemoverPix() => (TipoDaChavePix, ChavePix, RecebedorDoPix) = (null, null, null);

    public void InformarPremio(decimal valorTotalRecebido, DateTimeOffset agora)
    {
        if (valorTotalRecebido is < 0 or > Dinheiro.Maximo || !Dinheiro.EstaEmCentavos(valorTotalRecebido))
            throw new RegraDeNegocioException("Valor do prêmio inválido.");

        ValorDoPremio = valorTotalRecebido;
        PremioInformadoEm = agora;
    }
}

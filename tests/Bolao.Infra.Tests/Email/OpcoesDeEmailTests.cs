using Bolao.Infra.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bolao.Infra.Tests.Email;

public class OpcoesDeEmailTests
{
    private static OpcoesDeEmail Validas() =>
        new() { Servidor = "smtp.exemplo.com", Usuario = "u", Senha = "s", Remetente = "bolao@exemplo.com" };

    [Fact]
    public void Configuracao_completa_nao_tem_problema() => Assert.Null(Validas().Problema());

    [Fact]
    public void Aponta_o_que_falta_ou_e_inseguro()
    {
        void Acusa(string trecho, Action<OpcoesDeEmail> mudar)
        {
            var opcoes = Validas();
            mudar(opcoes);
            Assert.Contains(trecho, opcoes.Problema());
        }

        Acusa("Email:Servidor", o => o.Servidor = "");
        Acusa("Email:Remetente", o => o.Remetente = "");
        Acusa("juntos", o => o.Senha = "");
        Acusa("sem criptografia", o => o.Seguranca = SegurancaDoSmtp.Nenhuma);
    }

    [Fact]
    public void AddInfra_sem_email_configurado_nao_sobe()
    {
        var configuracao = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Bolao"] = "Host=x" })
            .Build();

        var ex = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddInfra(configuracao));

        Assert.Contains("Email:Servidor", ex.Message);
    }
}

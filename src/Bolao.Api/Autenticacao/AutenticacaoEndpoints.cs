using System.Security.Claims;
using Bolao.Api.Boloes;
using Bolao.Api.Comum;
using Bolao.Infra.Identidade;
using Bolao.Infra.Persistencia;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Bolao.Api.Autenticacao;

public static class AutenticacaoEndpoints
{
    public sealed record RegistrarRequest(string? Nome, string? Usuario, string? Email, string? Senha, string? Convite);
    public sealed record LoginRequest(string? Login, string? Senha);
    public sealed record ConfirmarEmailRequest(Guid UsuarioId, string? Token, string? Senha, string? Convite);
    /// <param name="Usuario">Para o site já entrar com a senha que a pessoa acabou de digitar.</param>
    /// <param name="BolaoId">O bolão em que a pessoa entrou pelo convite que a trouxe; nulo sem convite ou com ele vencido.</param>
    public sealed record EmailConfirmadoResponse(string Usuario, Guid? BolaoId);
    public sealed record EmailRequest(string? Email);
    public sealed record ReenviarConfirmacaoRequest(string? Email, string? Convite);
    public sealed record RedefinirSenhaRequest(Guid UsuarioId, string? Token, string? NovaSenha);

    public sealed record UsuarioResponse(Guid Id, string Nome, string Usuario, string Email);
    public sealed record LoginResponse(string Token, DateTimeOffset ExpiraEm, UsuarioResponse Usuario);

    private static readonly Usuario SemConta = new();
    /// <summary>De uma senha aleatória que ninguém sabe; serve só para gastar o mesmo tempo.</summary>
    private static string? _hashDeNinguem;

    public static void MapAutenticacao(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth")
            .AllowAnonymous()
            .RequireRateLimiting(LimitesDeUso.PoliticaDaAutenticacao)
            .WithTags("Autenticação");

        auth.MapPost("/register", Registrar);
        auth.MapPost("/login", Entrar);
        auth.MapPost("/confirm-email", ConfirmarEmail);
        auth.MapPost("/resend-confirmation", ReenviarConfirmacao);
        auth.MapPost("/forgot-password", EsqueciASenha);
        auth.MapPost("/reset-password", RedefinirSenha);

        app.MapGet("/me", Eu).WithTags("Autenticação");
    }

    private static async Task<IResult> Registrar(
        RegistrarRequest req, UserManager<Usuario> usuarios, EmailsDeConta emails, CancellationToken ct)
    {
        var validacao = new Validacao()
            .Texto("nome", req.Nome, Usuario.TamanhoMaximoDoNome)
            .Texto("usuario", req.Usuario, 50)
            .Texto("email", req.Email, 256)
            .Texto("senha", req.Senha, 128);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuario = new Usuario { Nome = req.Nome!.Trim(), UserName = req.Usuario!.Trim(), Email = req.Email!.Trim() };
        IdentityResult criacao;
        try
        {
            criacao = await usuarios.CreateAsync(usuario, req.Senha!);
        }
        // Dois cadastros iguais no mesmo instante passam pela checagem do Identity; o índice único do banco barra o segundo.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } repetido)
        {
            criacao = IdentityResult.Failed(repetido.ConstraintName == "ix_usuarios_normalized_user_name"
                ? usuarios.ErrorDescriber.DuplicateUserName(usuario.UserName)
                : usuarios.ErrorDescriber.DuplicateEmail(usuario.Email));
        }
        if (!criacao.Succeeded)
            return ErrosDoIdentity(criacao);

        await emails.EnviarConfirmacaoAsync(usuario, req.Convite, ct);
        return Results.Created("/me", ParaResponse(usuario));
    }

    /// <summary>
    /// Login por nome de usuário ou e-mail. O e-mail precisa estar confirmado. Conta inexistente, senha errada e conta
    /// bloqueada têm a mesma resposta e fazem o mesmo cálculo demorado de senha, para não revelar quem tem conta.
    /// Durante o bloqueio nem a senha certa muda a resposta: se mudasse, daria para continuar testando senhas.
    /// </summary>
    private static async Task<IResult> Entrar(
        LoginRequest req, UserManager<Usuario> usuarios, IPasswordHasher<Usuario> embaralhador, GeradorDeToken tokens)
    {
        var validacao = new Validacao().Texto("login", req.Login, 256).Texto("senha", req.Senha, 128);
        if (!validacao.Valida)
            return validacao.Resultado();

        var login = req.Login!.Trim();
        var usuario = login.Contains('@')
            ? await usuarios.FindByEmailAsync(login)
            : await usuarios.FindByNameAsync(login);

        var credenciaisInvalidas = Problemas.Erro(StatusCodes.Status401Unauthorized, "credenciais_invalidas",
            "Usuário ou senha incorretos. Depois de várias tentativas erradas, a entrada fica bloqueada por alguns minutos; redefinir a senha libera na hora.");
        if (usuario is null || await usuarios.IsLockedOutAsync(usuario))
        {
            embaralhador.VerifyHashedPassword(SemConta, _hashDeNinguem ??= embaralhador.HashPassword(SemConta, Guid.NewGuid().ToString()), req.Senha!);
            return credenciaisInvalidas;
        }

        if (!await usuarios.CheckPasswordAsync(usuario, req.Senha!))
        {
            await usuarios.AccessFailedAsync(usuario);
            return credenciaisInvalidas;
        }

        // Só depois da senha certa, para não revelar quais contas existem.
        if (!usuario.EmailConfirmed)
            return Problemas.Erro(StatusCodes.Status403Forbidden, "email_nao_confirmado",
                "Confirme seu e-mail pelo link que enviamos antes de entrar.");

        await usuarios.ResetAccessFailedCountAsync(usuario);
        var token = tokens.Gerar(usuario);
        return Results.Ok(new LoginResponse(token.Token, token.ExpiraEm, ParaResponse(usuario)));
    }

    /// <summary>
    /// Além do link, pede a senha: só ela prova que quem recebeu o e-mail é quem fez o cadastro. Sem isso, um clique
    /// distraído ativaria uma conta criada por outra pessoa, que continuaria sabendo a senha. Idempotente.
    /// Quem veio por um convite já entra no bolão aqui: depois a pessoa pode abrir o site em outro navegador (o link do
    /// e-mail costuma abrir dentro do app de e-mail), onde o caminho de volta ao convite se perde.
    /// </summary>
    private static async Task<IResult> ConfirmarEmail(
        ConfirmarEmailRequest req, UserManager<Usuario> usuarios, BolaoDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var validacao = new Validacao().Texto("senha", req.Senha, 128);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuario = await usuarios.FindByIdAsync(req.UsuarioId.ToString());
        var token = EmailsDeConta.Decodificar(req.Token);
        // O link antes da senha: sem ele, esta rota não serve para testar senhas.
        if (usuario is null || token is null || !await usuarios.VerifyUserTokenAsync(
                usuario, usuarios.Options.Tokens.EmailConfirmationTokenProvider, UserManager<Usuario>.ConfirmEmailTokenPurpose, token))
            return TokenInvalido();

        if (await SenhaDaConta.ConferirAsync(usuarios, usuario, req.Senha!,
                "Senha incorreta. Se não lembra dela ou não foi você quem criou a conta, use “Esqueci a senha”.") is { } recusa)
            return recusa;

        var confirmacao = await usuarios.ConfirmEmailAsync(usuario, token);
        if (!confirmacao.Succeeded)
            return TokenInvalido();

        Guid? bolaoId = null;
        if (CodigoDeConvite.Valido(req.Convite))
        {
            await using var transacao = await db.Database.BeginTransactionAsync(ct);
            await db.TravarBolaoDoConviteAsync(req.Convite!, ct);
            bolaoId = (await EntradaNoBolao.PorConviteAsync(db, req.Convite!, usuario.Id, relogio.GetUtcNow(), ct))?.Id;
            await db.SaveChangesAsync(ct);
            await transacao.CommitAsync(ct);
        }
        return Results.Ok(new EmailConfirmadoResponse(usuario.UserName!, bolaoId));
    }

    /// <summary>Sempre 202, exista ou não a conta (não revela e-mails cadastrados).</summary>
    private static async Task<IResult> ReenviarConfirmacao(
        ReenviarConfirmacaoRequest req, UserManager<Usuario> usuarios, EmailsDeConta emails, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(req.Email)
            && await usuarios.FindByEmailAsync(req.Email.Trim()) is { EmailConfirmed: false } usuario)
        {
            await emails.EnviarConfirmacaoAsync(usuario, req.Convite, ct);
        }

        return Results.Accepted();
    }

    /// <summary>
    /// Sempre 202, exista ou não a conta (não revela e-mails cadastrados). Vale também sem e-mail confirmado: é como o
    /// dono do endereço assume uma conta que outra pessoa criou com ele.
    /// </summary>
    private static async Task<IResult> EsqueciASenha(
        EmailRequest req, UserManager<Usuario> usuarios, EmailsDeConta emails, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(req.Email)
            && await usuarios.FindByEmailAsync(req.Email.Trim()) is { ExcluidaEm: null } usuario)
        {
            await emails.EnviarRedefinicaoDeSenhaAsync(usuario, ct);
        }

        return Results.Accepted();
    }

    private static async Task<IResult> RedefinirSenha(RedefinirSenhaRequest req, UserManager<Usuario> usuarios)
    {
        var validacao = new Validacao().Texto("novaSenha", req.NovaSenha, 128);
        if (!validacao.Valida)
            return validacao.Resultado();

        var usuario = await usuarios.FindByIdAsync(req.UsuarioId.ToString());
        var token = EmailsDeConta.Decodificar(req.Token);
        if (usuario is null || token is null)
            return TokenInvalido();

        var redefinicao = await usuarios.ResetPasswordAsync(usuario, token, req.NovaSenha!);
        if (!redefinicao.Succeeded)
        {
            return redefinicao.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                ? TokenInvalido()
                : ErrosDoIdentity(redefinicao);
        }

        // O link chegou pelo e-mail: ele está confirmado, e só quem o recebeu sabe a senha nova.
        usuario.EmailConfirmed = true;
        await usuarios.ResetAccessFailedCountAsync(usuario);
        await usuarios.SetLockoutEndDateAsync(usuario, null);
        await usuarios.UpdateAsync(usuario);
        return Results.NoContent();
    }

    private static async Task<IResult> Eu(ClaimsPrincipal principal, UserManager<Usuario> usuarios)
    {
        var usuario = await usuarios.FindByIdAsync(principal.UsuarioId().ToString());
        return usuario is null ? Results.Unauthorized() : Results.Ok(ParaResponse(usuario));
    }

    private static UsuarioResponse ParaResponse(Usuario u) => new(u.Id, u.Nome, u.UserName!, u.Email!);

    private static IResult TokenInvalido() =>
        Problemas.Erro(StatusCodes.Status400BadRequest, "token_invalido", "Link inválido ou expirado. Peça um novo.");

    /// <summary>Erros do Identity viram erros de validação por campo, para o formulário do front.</summary>
    private static IResult ErrosDoIdentity(IdentityResult resultado)
    {
        var validacao = new Validacao();
        foreach (var erro in resultado.Errors)
        {
            var campo = erro.Code switch
            {
                var c when c.Contains("UserName", StringComparison.Ordinal) => "usuario",
                var c when c.Contains("Email", StringComparison.Ordinal) => "email",
                var c when c.StartsWith("Password", StringComparison.Ordinal) => "senha",
                _ => "geral",
            };
            validacao.Erro(campo, erro.Description);
        }

        return validacao.Resultado();
    }
}

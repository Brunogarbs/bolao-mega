namespace Bolao.Domain.Comum;

/// <summary>Base das entidades persistidas. O Id é gerado no domínio (Guid v7, ordenável no tempo).</summary>
public abstract class Entidade
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();
}

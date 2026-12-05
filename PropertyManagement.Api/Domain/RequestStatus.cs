namespace PropertyManagement.Api.Domain;

public static class RequestStatus
{
    public const string Abierta = "Abierta";
    public const string Asignada = "Asignada";
    public const string EnProgreso = "EnProgreso";
    public const string Cerrada = "Cerrada";
    public const string Cancelada = "Cancelada";

    // Regla 3.
    private static readonly Dictionary<string, string[]> AllowedTransitions = new()
    {
        [Abierta] = [Asignada, Cancelada],
        [Asignada] = [EnProgreso, Cancelada],
        [EnProgreso] = [Cerrada],
        [Cerrada] = [],
        [Cancelada] = []
    };

    public static bool CanTransition(string from, string to) =>
        AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to);
}

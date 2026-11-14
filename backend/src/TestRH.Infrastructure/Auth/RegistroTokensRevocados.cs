using System.Collections.Concurrent;
using TestRH.Application.Auth;

namespace TestRH.Infrastructure.Auth;

/// <summary>Lista en memoria de tokens JWT revocados por logout hasta su fecha de expiración (H-02 / #39).</summary>
public sealed class RegistroTokensRevocados(TimeProvider reloj) : IRegistroTokensRevocados
{
    private readonly ConcurrentDictionary<string, DateTime> revocados = new(StringComparer.Ordinal);

    public void Revocar(string jti, DateTime expiraUtc)
    {
        if (string.IsNullOrWhiteSpace(jti)) return;

        var ahora = reloj.GetUtcNow().UtcDateTime;
        LimpiarExpirados(ahora);
        if (expiraUtc > ahora) revocados[jti] = expiraUtc;
    }

    public bool EstaRevocado(string jti)
    {
        if (string.IsNullOrWhiteSpace(jti)) return false;
        if (!revocados.TryGetValue(jti, out var expiraUtc)) return false;

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (expiraUtc <= ahora)
        {
            revocados.TryRemove(jti, out _);
            return false;
        }
        return true;
    }

    private void LimpiarExpirados(DateTime ahora)
    {
        foreach (var par in revocados)
        {
            if (par.Value <= ahora) revocados.TryRemove(par.Key, out _);
        }
    }
}

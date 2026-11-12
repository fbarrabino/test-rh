using System.Text.RegularExpressions;

namespace TestRH.Domain.Gestion;

/// <summary>
/// Empresa cliente que publica puestos y agrupa reclutadores (esquema <c>gestion</c>, RF-02, RNF-01).
/// La baja es siempre lógica (<see cref="Activa"/>).
/// </summary>
public sealed partial class Empresa
{
    private static readonly int[] PesosCuit = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];

    private Empresa() { }

    public Guid Id { get; private set; }
    public string RazonSocial { get; private set; } = "";
    public string Cuit { get; private set; } = "";
    public bool Activa { get; private set; }
    public DateTime FechaAlta { get; private set; }
    public Guid? UsuarioId { get; private set; }

    public static Empresa Crear(
        string razonSocial,
        string cuit,
        DateTime fechaAltaUtc,
        Guid? usuarioId = null,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(razonSocial))
            throw new ArgumentException("La razón social es obligatoria.", nameof(razonSocial));

        var cuitNormalizado = ValidarYNormalizarCuit(cuit);

        return new Empresa
        {
            Id = id ?? Guid.NewGuid(),
            RazonSocial = razonSocial.Trim(),
            Cuit = cuitNormalizado,
            Activa = true,
            FechaAlta = fechaAltaUtc,
            UsuarioId = usuarioId,
        };
    }

    public void Actualizar(string razonSocial, string cuit)
    {
        if (string.IsNullOrWhiteSpace(razonSocial))
            throw new ArgumentException("La razón social es obligatoria.", nameof(razonSocial));

        RazonSocial = razonSocial.Trim();
        Cuit = ValidarYNormalizarCuit(cuit);
    }

    public void CambiarEstado(bool activa) => Activa = activa;

    public void AsociarUsuario(Guid usuarioId)
    {
        if (usuarioId == Guid.Empty)
            throw new ArgumentException("El identificador de usuario no es válido.", nameof(usuarioId));
        UsuarioId = usuarioId;
    }

    public static string ValidarYNormalizarCuit(string cuit)
    {
        if (string.IsNullOrWhiteSpace(cuit))
            throw new ArgumentException("El CUIT es obligatorio.", nameof(cuit));

        var limpio = cuit.Trim();
        string soloDigitos;
        if (RegexCuitConGuiones().IsMatch(limpio))
        {
            soloDigitos = limpio.Replace("-", "");
        }
        else if (RegexOnceDigitos().IsMatch(limpio))
        {
            soloDigitos = limpio;
        }
        else
        {
            throw new ArgumentException("El CUIT debe tener el formato 00-00000000-0.", nameof(cuit));
        }

        if (!TieneDigitoVerificadorValido(soloDigitos))
            throw new ArgumentException("El CUIT ingresado tiene un dígito verificador inválido.", nameof(cuit));

        return $"{soloDigitos[..2]}-{soloDigitos.Substring(2, 8)}-{soloDigitos[10]}";
    }

    public static bool TieneDigitoVerificadorValido(string onceDigitos)
    {
        if (string.IsNullOrEmpty(onceDigitos) || onceDigitos.Length != 11)
            return false;

        var suma = 0;
        for (var i = 0; i < 10; i++)
        {
            if (!char.IsDigit(onceDigitos[i])) return false;
            suma += (onceDigitos[i] - '0') * PesosCuit[i];
        }

        if (!char.IsDigit(onceDigitos[10])) return false;
        var verificadorIngresado = onceDigitos[10] - '0';
        var resto = suma % 11;
        var verificadorEsperado = resto switch
        {
            0 => 0,
            1 => 9,
            _ => 11 - resto,
        };

        return verificadorIngresado == verificadorEsperado;
    }

    public static string FormatearConDigitoVerificador(string prefijoDosDigitos, string ochoDigitos)
    {
        var baseDiez = $"{prefijoDosDigitos}{ochoDigitos}";
        if (baseDiez.Length != 10 || !baseDiez.All(char.IsDigit))
            throw new ArgumentException("Se requieren 2 dígitos de prefijo y 8 dígitos de número.");

        var suma = 0;
        for (var i = 0; i < 10; i++)
            suma += (baseDiez[i] - '0') * PesosCuit[i];

        var resto = suma % 11;
        var digito = resto switch
        {
            0 => 0,
            1 => 9,
            _ => 11 - resto,
        };

        return $"{prefijoDosDigitos}-{ochoDigitos}-{digito}";
    }

    [GeneratedRegex(@"^\d{2}-\d{8}-\d$")]
    private static partial Regex RegexCuitConGuiones();

    [GeneratedRegex(@"^\d{11}$")]
    private static partial Regex RegexOnceDigitos();
}

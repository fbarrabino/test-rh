using TestRH.Domain.Gestion;

namespace TestRH.Application.Tests;

public sealed class GestionEmpresasReclutadoresTests
{
    [Fact]
    public void Empresa_crear_con_cuit_valido_normaliza_formato()
    {
        var cuit = Empresa.FormatearConDigitoVerificador("30", "71234567");
        var empresa = Empresa.Crear(
            razonSocial: "  Empresa Demo S.A. ",
            cuit: cuit.Replace("-", ""),
            fechaAltaUtc: DateTime.UtcNow);

        Assert.Equal(cuit, empresa.Cuit);
        Assert.Equal("Empresa Demo S.A.", empresa.RazonSocial);
        Assert.True(empresa.Activa);
    }

    [Theory]
    [InlineData("30-71234567-0")]
    [InlineData("30-00000001-0")]
    [InlineData("20-12345678-0")]
    [InlineData("99-71234567-8")]
    [InlineData("12345")]
    [InlineData("")]
    public void Empresa_crear_con_cuit_invalido_lanza_excepcion(string cuitInvalido)
    {
        Assert.Throws<ArgumentException>(() =>
            Empresa.Crear("Empresa S.A.", cuitInvalido, DateTime.UtcNow));
    }

    [Fact]
    public void Empresa_cambiar_estado_actualiza_activa()
    {
        var cuit = Empresa.FormatearConDigitoVerificador("30", "71234567");
        var empresa = Empresa.Crear("Empresa S.A.", cuit, DateTime.UtcNow);

        empresa.CambiarEstado(false);
        Assert.False(empresa.Activa);

        empresa.CambiarEstado(true);
        Assert.True(empresa.Activa);
    }

    [Fact]
    public void Reclutador_crear_y_actualizar_normaliza_campos()
    {
        var reclutador = Reclutador.Crear(
            usuarioId: Guid.NewGuid(),
            empresaId: Guid.NewGuid(),
            nombre: "  Ana ",
            apellido: " Gomez ");

        Assert.Equal("Ana", reclutador.Nombre);
        Assert.Equal("Gomez", reclutador.Apellido);
        Assert.True(reclutador.Activo);

        reclutador.Actualizar("Ana Maria", "Gomez");
        Assert.Equal("Ana Maria", reclutador.Nombre);

        reclutador.CambiarEstado(false);
        Assert.False(reclutador.Activo);
    }

    [Fact]
    public void Candidato_registrar_actualizar_y_anonimizar()
    {
        var candidato = Candidato.RegistrarCompleto(
            usuarioId: Guid.NewGuid(),
            nombre: "Juan",
            apellido: "Perez",
            tipoDocumento: "dni",
            numeroDocumento: " 35123456 ",
            telefono: "1155556666");

        Assert.Equal("DNI", candidato.TipoDocumento);
        Assert.Equal("35123456", candidato.NumeroDocumento);
        Assert.False(candidato.Anonimizado);

        candidato.ActualizarDatos("Juan Carlos", "Perez", "DNI", "35123456", "1199998888");
        Assert.Equal("Juan Carlos", candidato.Nombre);
        Assert.Equal("1199998888", candidato.Telefono);

        candidato.Anonimizar(DateTime.UtcNow);
        Assert.True(candidato.Anonimizado);
        Assert.Null(candidato.Nombre);
        Assert.Null(candidato.Apellido);
        Assert.Null(candidato.TipoDocumento);
        Assert.Null(candidato.NumeroDocumento);
        Assert.Null(candidato.Telefono);

        Assert.Throws<InvalidOperationException>(() =>
            candidato.ActualizarDatos("Juan", "Perez", null, null, null));
    }
}

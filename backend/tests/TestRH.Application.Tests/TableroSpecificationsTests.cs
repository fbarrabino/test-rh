using TestRH.Domain.Especificaciones;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Tests;

public sealed class TableroSpecificationsTests
{
    private static IReadOnlyList<FilaTableroConsulta> MuestraFicticia(Guid empA, Guid empB, Guid puestoDev, Guid puestoQa) =>
    [
        new()
        {
            PostulacionId = Guid.NewGuid(),
            EmpresaId = empA,
            PuestoId = puestoDev,
            PuestoTitulo = "Backend .NET",
            CandidatoId = Guid.NewGuid(),
            CandidatoNombre = "Martina",
            CandidatoApellido = "Sosa",
            CandidatoDocumento = "38111222",
            CandidatoEmail = "martina@ficticio.test",
            EstadoPostulacion = Postulacion.EnEvaluacion,
            FechaAlta = DateTime.UtcNow,
        },
        new()
        {
            PostulacionId = Guid.NewGuid(),
            EmpresaId = empA,
            PuestoId = puestoQa,
            PuestoTitulo = "Analista QA",
            CandidatoId = Guid.NewGuid(),
            CandidatoNombre = "Ramiro",
            CandidatoApellido = "Vega",
            CandidatoDocumento = "39222333",
            CandidatoEmail = "ramiro@ficticio.test",
            EstadoPostulacion = Postulacion.Evaluada,
            FechaAlta = DateTime.UtcNow,
        },
        new()
        {
            PostulacionId = Guid.NewGuid(),
            EmpresaId = empB,
            PuestoId = puestoDev,
            PuestoTitulo = "Backend .NET",
            CandidatoId = Guid.NewGuid(),
            CandidatoNombre = "Martina",
            CandidatoApellido = "Intrusa",
            CandidatoDocumento = "40999888",
            CandidatoEmail = "intrusa@ficticio.test",
            EstadoPostulacion = Postulacion.EnEvaluacion,
            FechaAlta = DateTime.UtcNow,
        },
    ];

    [Fact]
    public void Especificaciones_individuales_y_combinadas_And_Or_Not_filtran_en_memoria_y_queryable()
    {
        var empA = Guid.NewGuid();
        var empB = Guid.NewGuid();
        var puestoDev = Guid.NewGuid();
        var puestoQa = Guid.NewGuid();
        var filas = MuestraFicticia(empA, empB, puestoDev, puestoQa);

        var deEmpA = new DeLaEmpresaSpecification(empA);
        var porPuestoDev = new PorPuestoSpecification(puestoDev);
        var porCandidatoMartina = new PorCandidatoSpecification("martina");
        var porEtapaEvaluada = new PorEtapaSpecification("Corregida"); // mapea a Postulacion.Evaluada

        // Combinación And: Empresa A + Puesto Dev + Candidato Martina -> solo 1 fila (excluye la de Empresa B)
        var compuestaAnd = deEmpA.And(porPuestoDev).And(porCandidatoMartina);
        var resultadoAnd = filas.AsQueryable().Where(compuestaAnd.Criterio).ToList();
        Assert.Single(resultadoAnd);
        Assert.Equal("Sosa", resultadoAnd[0].CandidatoApellido);

        // Combinación Or y Not: Empresa A y (Etapa Evaluada o NO Puesto QA)
        var compuestaOrNot = deEmpA.And(porEtapaEvaluada.Or(new PorPuestoSpecification(puestoQa).Not()));
        var resultadoOrNot = filas.AsQueryable().Where(compuestaOrNot.Criterio).ToList();
        Assert.Equal(2, resultadoOrNot.Count);
        Assert.All(resultadoOrNot, f => Assert.Equal(empA, f.EmpresaId));
    }
}

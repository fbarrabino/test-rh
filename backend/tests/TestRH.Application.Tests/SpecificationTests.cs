using System.Linq.Expressions;
using TestRH.Domain.Especificaciones;

namespace TestRH.Application.Tests;

// Datos ficticios.
public class SpecificationTests
{
    private sealed record RegistroFicticio(Guid EmpresaId, string Etapa, bool Activo);

    private sealed class DeEmpresaSpec(Guid empresaId) : Specification<RegistroFicticio>
    {
        public override Expression<Func<RegistroFicticio, bool>> Criterio => r => r.EmpresaId == empresaId;
    }

    private sealed class PorEtapaSpec(string etapa) : Specification<RegistroFicticio>
    {
        public override Expression<Func<RegistroFicticio, bool>> Criterio => r => r.Etapa == etapa;
    }

    private sealed class ActivoSpec : Specification<RegistroFicticio>
    {
        public override Expression<Func<RegistroFicticio, bool>> Criterio => r => r.Activo;
    }

    [Fact]
    public void Specification_evalua_y_compone_And_Or_Not_en_memoria_y_en_IQueryable()
    {
        var empresaA = Guid.NewGuid();
        var empresaB = Guid.NewGuid();

        var datos = new[]
        {
            new RegistroFicticio(empresaA, "Evaluada", true),
            new RegistroFicticio(empresaA, "Registrada", true),
            new RegistroFicticio(empresaA, "Evaluada", false),
            new RegistroFicticio(empresaB, "Evaluada", true),
        };

        var specCompuesta = new DeEmpresaSpec(empresaA)
            .And(new PorEtapaSpec("Evaluada").Or(new PorEtapaSpec("EnEntrevista")))
            .And(new ActivoSpec().Not().Not());

        var enMemoria = datos.Where(specCompuesta.EsSatisfechaPor).ToList();
        var enQueryable = datos.AsQueryable().Where(specCompuesta.Criterio).ToList();

        Assert.Single(enMemoria);
        Assert.Equal(datos[0], enMemoria[0]);
        Assert.Equal(enMemoria, enQueryable);
    }
}

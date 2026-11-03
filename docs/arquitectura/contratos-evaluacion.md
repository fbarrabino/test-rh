# Contratos REST de Evaluación hacia el frontend

Estado: **Propuesto** por el consumidor (Lautaro, EVA-08) para trabajar contra mocks. El proveedor (Franco, EVA-05 y EVA-06) lo confirma o lo ajusta y actualiza este archivo; si cambia, se avisa en la tarea del consumidor el mismo día (subpágina «Contratos entre módulos»).

Sigue C-9: JWT Bearer, errores con ProblemDetails, fechas UTC ISO-8601, ids uuid, 404 para recursos de otra empresa o de otra postulación. Base: `/api`. Los campos salen del diccionario de datos (`docs/db/diccionario-psicometria.md`, `diccionario-gestion.md`).

## C-6 REST: perfil calculado vs. perfil requerido (RF-06, RF-07)

Versión REST de `IPerfilCalculadoLectura` para la pantalla del reclutador. El contraste se calcula en el servidor y no se guarda (RF-06); el frontend solo lo muestra.

| Método y ruta | Rol | Respuestas |
|---|---|---|
| `GET /evaluaciones/{evaluacionId}/perfil` | Reclutador (sus postulaciones), Empresa (las suyas), Administrador | 200 `PerfilEvaluacionDto` · 409 si la evaluación no está `Corregida` · 404 |

```ts
type EstadoDimension = 'Coincide' | 'Brecha' | 'AProfundizar'

type PerfilEvaluacionDto = {
  evaluacionId: string
  fechaCorreccion: string
  dimensiones: {
    instrumentoCodigo: string          // PuestoDimension se vincula por código (ADR 0002)
    dimensionCodigo: string
    dimensionNombre: string
    valorBruto: number                 // Puntaje.ValorBruto
    percentil: number | null           // Puntaje.Percentil; null sin baremo
    descriptor: string | null          // Baremo.Descriptor
    requeridoMinimo: number | null     // PuestoDimension.ValorMin; null si el puesto no define esa dimensión
    requeridoMaximo: number | null     // PuestoDimension.ValorMax
    estado: EstadoDimension | null     // null si no hay rango requerido o no hay percentil
  }[]
  validez: {                           // ResultadoValidez, uno por detector aplicado
    detector: string
    valor: number
    umbral: number
    marcado: boolean                   // true: superó el umbral (protocolo para revisión)
    detalle: string                    // sin datos de identificación
  }[]
}
```

### Decisiones para confirmar con el proveedor

1. **Escala del contraste:** la propuesta compara el **percentil** (0 a 100) con `ValorMin` y `ValorMax`, porque los puntajes brutos no son comparables entre instrumentos. El gráfico de EVA-08 dibuja todo sobre esa escala. Si EVA-06 compara sobre el puntaje bruto, el DTO tendría que indicar la escala de cada dimensión.
2. **Cuándo es `AProfundizar`:** lo decide EVA-06; el frontend no recalcula el estado.
3. **Sin identidad:** el DTO no trae candidato, puesto ni empresa (ADR 0001). La pantalla los toma del listado de evaluaciones.

Ejemplo FICTICIO: `frontend/src/api/mocks/perfilFicticio.ts`, servido por la ruta falsa `GET /api/evaluaciones/:id/perfil` con `VITE_API_MOCKS=true`. Se quita en la integración (INT-02).

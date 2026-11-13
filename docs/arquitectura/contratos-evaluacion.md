# Contratos REST de Evaluación hacia el frontend

Estado: C-6 REST **Propuesto** por el consumidor (Lautaro, EVA-08) para trabajar contra mocks; la validez ya es el contrato **real** de EVA-05. El proveedor (Franco, EVA-05 y EVA-06) lo confirma o lo ajusta y actualiza este archivo; si cambia, se avisa en la tarea del consumidor el mismo día (subpágina «Contratos entre módulos»).

Sigue C-9: JWT Bearer, errores con ProblemDetails, fechas UTC ISO-8601, ids uuid, 404 para recursos de otra empresa o de otra postulación. Base: `/api`. Los campos salen del diccionario de datos (`docs/db/diccionario-psicometria.md`, `diccionario-gestion.md`).

## C-6 REST: perfil calculado vs. perfil requerido (RF-06)

Versión REST de `IPerfilCalculadoLectura` para la pantalla del reclutador. El contraste se calcula en el servidor y no se guarda (RF-06); el frontend solo lo muestra.

| Método y ruta | Rol | Respuestas |
|---|---|---|
| `GET /evaluaciones/{evaluacionId}/perfil` | Reclutador (sus postulaciones), Empresa (las suyas), Administrador | 200 `PerfilEvaluacionDto` · 409 si la evaluación no está `Corregida` · 404 |

```ts
type EstadoDimension = 'Coincide' | 'Brecha' | 'AProfundizar'   // mismo vocabulario que usa el módulo de IA (ServicioAnalisisIA)

type PerfilEvaluacionDto = {
  evaluacionId: string
  fechaCorreccion: string
  dimensiones: {
    instrumentoCodigo: string          // PuestoDimension se vincula por código (ADR 0002)
    dimensionCodigo: string
    dimensionNombre: string
    valorBruto: number | null          // Puntaje.ValorBruto; null si el puesto requiere la dimensión y la batería no la evaluó
    percentil: number | null           // Puntaje.Percentil; null sin baremo o sin puntaje
    descriptor: string | null          // Baremo.Descriptor
    requeridoMinimo: number | null     // PuestoDimension.ValorMin; null si el puesto no define esa dimensión
    requeridoMaximo: number | null     // PuestoDimension.ValorMax
    estado: EstadoDimension | null     // null si no hay rango requerido o no hay percentil
  }[]
}
```

La validez **no** viaja en este DTO: ya la publica EVA-05 (ver abajo) y la pantalla la pide aparte.

### Decisiones para confirmar con el proveedor

1. **Escala del contraste:** la propuesta compara el **percentil** (0 a 100) con `ValorMin` y `ValorMax`, porque los puntajes brutos no son comparables entre instrumentos. El gráfico de EVA-08 dibuja todo sobre esa escala. Si EVA-06 compara sobre el puntaje bruto, el DTO tendría que indicar la escala de cada dimensión.
2. **Cuándo es `AProfundizar`:** lo decide EVA-06; el frontend no recalcula el estado.
3. **Sin identidad:** el DTO no trae candidato, puesto ni empresa (ADR 0001). La pantalla los toma del listado de evaluaciones.
4. **Dimensiones requeridas no evaluadas:** se proponen como filas con `valorBruto`, `percentil` y `estado` en `null` y el rango requerido presente.

### Cómo lo presenta EVA-08

- **Posición** de cada dimensión, derivada en el frontend del percentil y el rango (la misma comparación que dibuja el gráfico, límites incluidos): `Coincide`, `Por debajo`, `Por encima` o `No evaluada` (sin percentil o sin rango). Se muestra siempre con texto e ícono, nunca solo por color.
- **Brecha:** distancia en puntos de percentil al límite más cercano del rango (0 dentro del rango).
- **Aspectos a profundizar:** dimensiones fuera del rango, de mayor a menor brecha; luego las que el servidor marca `AProfundizar` dentro del rango; al final las requeridas que no se pudieron contrastar.

## Validez del protocolo (RF-07): contrato real de EVA-05

Publicado por EVA-05 (ADR 0006). EVA-08 lo consume tal cual; hasta INT-02 lo sirve una ruta falsa con la misma forma.

| Método y ruta | Rol | Respuestas |
|---|---|---|
| `GET /evaluaciones/{evaluacionId}/validez` | Reclutador (sus postulaciones), Administrador | 200 `ValidezEvaluacionDto` (lista vacía antes del envío) · 404 · 403 Empresa y Candidato |

```ts
type ValidezEvaluacionDto = {
  evaluacionId: string
  estado: string
  tieneMarcasValidez: boolean          // algún resultado con marcado = true
  aviso: string                        // texto fijo del servidor: no es un veredicto, decide el reclutador
  resultados: {                        // uno por detector y por instrumento
    detector: string                   // código: DESEABILIDAD_SOCIAL, LATENCIA, PATRON_MECANICO, CONSISTENCIA_INTERNA
    valor: number
    umbral: number
    marcado: boolean                   // true: superó el umbral (protocolo para revisión profesional)
    detalle: string                    // «Instrumento <Código> v<Versión>. …»; «No evaluable: …» si no se pudo calcular
  }[]
}
```

Ejemplos FICTICIOS: `frontend/src/api/mocks/perfilFicticio.ts`, con tres escenarios (coincide, con brechas y con dimensiones no evaluadas) elegidos por id de evaluación, servidos por las rutas falsas `GET /api/evaluaciones/:id/perfil` y `GET /api/evaluaciones/:id/validez` con `VITE_API_MOCKS=true`. Se quitan en la integración (INT-02).

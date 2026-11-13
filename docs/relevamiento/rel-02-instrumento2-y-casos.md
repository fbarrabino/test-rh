# Relevamiento de Instrumento 2, 20 Casos de Prueba y Unidad del Perfil Requerido (REL-02)

**Responsable:** Facundo Jáuregui  
**Requerimientos vinculados:** `RF-03`, `RF-05`, `RF-06`, `RNF-07`  
**Estado:** Completo con instrumentos y 20 casos sintéticos verificados sin discrepancias (`0 / 20`); cerrado con escenario y datos **FICTICIOS** conforme al criterio de cátedra del 13/11/2026 (ver [motor.md](../validacion/motor.md) y [validacion-experta-valeria.md](../validacion/validacion-experta-valeria.md)), ante la imposibilidad de retomar contacto con la profesional externa.

---

## 1. Definición Metodológica del Perfil Requerido y Detectores de Sesgo (`D-08`)

Como resultado del relevamiento técnico-funcional para habilitar los contratos **C-3** (`IPerfilRequeridoLectura`) y **C-6** (`IVA-06` contraste perfil vs. puesto), se fijaron las siguientes definiciones operativas:

### 1.1. Unidad de Análisis de `PuestoDimension`
- **Unidad adoptada:** **Percentil (`0` a `100`)**, con rango `[ValorMin, ValorMax]` tal que $0 \le \text{ValorMin} \le \text{ValorMax} \le 100$.
- **Justificación técnica y psicométrica:**
  - Los distintos instrumentos del catálogo (`SUMA_SIMPLE`, `SUMA_PONDERADA`, `PROMEDIO_DIMENSION`) poseen escalas brutas heterogéneas (por ejemplo, `[3..15]` vs. `[1.00..4.00]`).
  - Expresar el perfil requerido en **percentil** permite comparar de forma homogénea múltiples instrumentos dentro de una misma batería y evaluar brechas/coincidencias en EVA-06 independientemente de la cantidad de ítems de cada escala.
  - La entidad de dominio `TestRH.Domain.Gestion.PuestoDimension` normaliza los códigos de instrumento y dimensión en mayúsculas y garantiza el invariante `ValorMin <= ValorMax` (y en el frontend/API el rango `[0, 100]`).

### 1.2. Reglas de Superación de Umbral en Detectores de Sesgo (`RF-07`)
De acuerdo con los detectores implementados en `Chain of Responsibility` (`TestRH.Application.Psicometria.DetectoresValidez`):

| Detector | Regla de disparo implementada | Fundamento operativo |
| :--- | :--- | :--- |
| **Deseabilidad Social** (`DetectorDeseabilidadSocial`) | `proporcion >= umbral` (o superación del umbral configurado en escala `DESEABILIDAD_SOCIAL`) | Marca protocolos donde el candidato elige sistemáticamente la opción socialmente más deseable en ítems de control. |
| **Latencia Anómala** (`DetectorLatencia`) | `latenciaPromedioMs < umbralMinMs` | Marca respuestas excesivamente rápidas que sugieren falta de lectura comprensiva. |
| **Patrón Mecánico** (`DetectorPatronMecanico`) | `rachaMaximaConsecutiva >= umbralRacha` | Marca selección repetitiva de la misma posición de respuesta u oscilaciones mecánicas consecutivas. |
| **Consistencia Interna** (`DetectorConsistenciaInterna`) | `diferenciaAbsoluta > umbralTolerancia` en pares de ítems equivalentes/invertidos | Marca contradicciones significativas dentro de la misma dimensión. |

> **Principio rector:** Las marcas de sesgo son alertas descriptivas para inspección clínica del profesional reclutador; nunca invalidan automáticamente un proceso ni emiten un veredicto *"apto / no apto"*.

---

## 2. Instrumento 2 y Estrategias Adicionales en Formato C-12

En `backend/tests/TestRH.Application.Tests/ValidacionMotor/Instrumentos/` se encuentran modelados e importados vía `InstrumentoService.ImportarJsonAsync` (contrato **C-12**) tres instrumentos **FICTICIOS** que cubren las tres estrategias del motor de corrección determinístico (`TestRH.Domain.Psicometria.MotorCorreccion`):

1. **Instrumento 1 (`FICT-SUMA-01` — `SUMA_SIMPLE`):** 3 dimensiones (`ORG`, `COM`, `ADA`), 8 ítems Likert 1–5, ítems invertidos (3, 5, 8) e ítem multi-dimensión (ítem 6 en `COM` y `ADA`).
2. **Instrumento 2 (`FICT-POND-01` — `SUMA_PONDERADA`):**
   - **Dimensiones:** `LID` (Liderazgo situacional), `PLA` (Planificación operativa), `REL` (Relacionamiento).
   - **Estructura:** 9 ítems con opciones de orden `1..4` mapeadas a valores `0..3` (desacoplando orden visual de puntaje), pesos diferenciales (`0.5`, `1.0`, `1.5`, `2.0`, `2.5`, `3.0`), ítems inversos (3 y 6) y baremos con intervalos discontínuos para probar ausencia de tramo (`null` explícito en percentil/descriptor).
3. **Instrumento 3 (`FICT-PROM-01` — `PROMEDIO_DIMENSION`):** 3 dimensiones (`EST`, `INI`, `COL`), 7 ítems valor 1–4, pesos que generan promedios periódicos y mitades exactas (`7/3`, `17/8`, `25/8`) validando redondeo `MidpointRounding.AwayFromZero` a 2 decimales.

---

## 3. Ejemplo de Perfil Requerido por Puesto (Ficticio)

Para el puesto ficticio **"Analista Administrativo / Coordinación Operativa"**, el perfil requerido en `PuestoDimension` queda definido en percentiles `[0..100]`:

| Instrumento (`InstrumentoCodigo`) | Dimensión (`DimensionCodigo`) | Mínimo Requerido (`ValorMin`) | Máximo Deseable (`ValorMax`) | Lectura de Contraste (`C-6`) |
| :--- | :--- | :---: | :---: | :--- |
| `FICT-SUMA-01` | `ORG` (Organización) | **60** | **90** | Dentro de rango = coincidencia; $< 60$ = brecha por debajo; $> 90$ = excedente a indagar en entrevista. |
| `FICT-SUMA-01` | `COM` (Comunicación) | **50** | **85** | Rango amplio de compatibilidad comunicacional. |
| `FICT-POND-01` | `PLA` (Planificación) | **55** | **85** | Clave operativa para cumplimiento de plazos. |
| `FICT-POND-01` | `REL` (Relacionamiento) | **45** | **80** | Nivel moderado a alto de interacción interpersonal. |

---

## 4. Trazabilidad de los 20 Casos de Prueba (`casos.json`)

El conjunto de 20 casos anónimos sintéticos (`S01–S07`, `P01–P07`, `M01–M06`) cubre todos los escenarios de borde solicitados en `REL-02`:

| Categoría de borde | Casos asignados | Resultado esperado | Evidencia verificada (`EjecutorCasosValidacionTests`) |
| :--- | :--- | :--- | :--- |
| Respuestas extremas (mínimos y máximos) | `S01`, `S02`, `P01`, `P02`, `M01`, `M02` | Coincidencia exacta por dimensión y total | **6/6 Coinciden (`0` discrepancias)** |
| Ítems inversos y pesos heterogéneos | `S01`, `S06`, `P01`, `P06`, `M01`, `M04` | Inversión `(min + max) - valor` dentro de la escala | **6/6 Coinciden (`0` discrepancias)** |
| Valores en el límite exacto de un baremo / fuera de tramo | `S03`, `S04`, `P03`, `P04`, `P05`, `M02`, `M05` | Inclusión cerrada `[Desde, Hasta]` o `null` entre tramos | **7/7 Coinciden (`0` discrepancias)** |
| Clave compartida en múltiples dimensiones y redondeos | `S05`, `M03`, `M04` | Total calculado por dimensión redondeada | **3/3 Coinciden (`0` discrepancias)** |
| Protocolos incompletos (ítem omitido o nulo) | `S07`, `P07`, `M06` | Error de validación controlado, sin corrección parcial | **3/3 Coinciden (`0` discrepancias)** |

> **Verificación:** Los 20 casos corren automáticamente en `backend/tests/TestRH.Application.Tests/ValidacionMotor/EjecutorCasosValidacionTests.cs` y se reportan con detalle en [validacion/motor.md](../validacion/motor.md).

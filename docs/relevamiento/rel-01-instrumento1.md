# Relevamiento del Instrumento 1 y plantilla de carga (REL-01)

**Requerimientos vinculados:** `RF-03`, `RF-05`, `RF-07`
**Estado:** cerrado con datos **FICTICIOS**, por criterio de cátedra del 13/11/2026 (sin contacto con la profesional externa). No hay datos reales ni autorización de versionado.

## 1. Entregable
[`carga/instrumento-1-FICTICIO.json`](carga/instrumento-1-FICTICIO.json): formato **C-12** (`ImportarInstrumentoRequest`, ver [contratos-evaluacion.md](../arquitectura/contratos-evaluacion.md)). El encabezado es el campo `"origen": "FICTICIO"` (JSON no admite comentarios y el importador valida ese campo).

| Aspecto | Valor ficticio |
|---|---|
| Código / nombre | `INST-01-FICT` / Hábitos de trabajo (ficticio) |
| `TipoCorreccion` | `SUMA_SIMPLE` |
| Dimensiones | `ORG`, `COM`, `ADA` |
| Ítems | 9, Likert 1–5 (Nunca … Siempre) |
| Inversos | 3, 5 y 8 |
| Deseabilidad social | ítem 9 (solo control: no puntúa en ninguna dimensión) |
| Ítem en dos dimensiones | ítem 6 (`COM` y `ADA`) |
| Baremos | por dimensión: 3–6 Bajo (P15), 7–11 Medio (P50), 12–15 Alto (P90) |
| Umbrales | `DESEABILIDAD_SOCIAL` 0,9 · `LATENCIA_MIN_MS` 1500 · `LATENCIA_PROP_MAX` 0,5 · `PATRON_LONGITUD_MAX` 6 |

## 2. Validación contra el diccionario de datos
Verificada con un chequeo estructural ([diccionario-psicometria.md](../db/diccionario-psicometria.md)): ítems con orden único, claves que referencian ítems y dimensiones existentes, baremos sin solapamiento por dimensión, tipos de umbral que leen los detectores (`TiposUmbralValidez`). No se corrió la importación real por el endpoint (queda para EVA-01/EVA-03, fuera de alcance).

## 3. Reglas de corrección, borde y redondeo
Se adoptan las «reglas vigentes» de [ADR 0006](../adr/0006-motor-de-evaluacion.md); siguen **pendientes de validación** con la psicóloga:

| Tema | Regla adoptada | Estado |
|---|---|---|
| Puntuación | Suma simple por dimensión; inverso = (mín + máx) − valor | Ficticia |
| Borde de baremo | Tramo cerrado `[Desde, Hasta]`; paso de 1 punto | Pendiente |
| Redondeo | 2 decimales, `AwayFromZero` | Pendiente |
| Superar umbral | Estrictamente mayor | Pendiente |
| Puntaje sin tramo | Sin percentil ni descriptor | Pendiente |

## 4. Preguntas abiertas (13/11/2026)
Se mantienen las 14 preguntas de ADR 0006 («Preguntas abiertas para la psicóloga»). Sin respuesta real; no se completaron con suposiciones salvo lo marcado ficticio arriba. Además:
1. ¿Los umbrales de validez los define ella por instrumento? ¿Qué significa superarlos (alerta descriptiva, nunca descarte)?
2. ¿Los baremos son locales (población argentina) o del manual del test?
3. ¿Se puede versionar el material real en el repo? **Sin autorización: los datos reales quedan fuera del repo.**

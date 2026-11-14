# Acta VAL-04: contraste perfil vs requerido y detección de sesgo

> Escenario **FICTICIO** autorizado por la cátedra el `13/11/2026` (sin contacto con la psicóloga externa). Sigue [acta-plantilla.md](./acta-plantilla.md) y se registra junto a [acta-cierre-escenario-ficticio.md](./acta-cierre-escenario-ficticio.md) (VAL-02). Cubre RF-06 (contraste) y RF-07 (detectores). Fuera de alcance: informe IA y reporte devolutivo (VAL-01).

| Campo | Valor |
|---|---|
| Fecha | `2026-11-13` |
| Modalidad | Revisión interna del equipo con rol de criterio profesional; sin firma externa |
| Material | `Val04ContrasteYSesgoTests` (3 perfiles, 3 protocolos, umbrales de las plantillas) |

## 1. Material

**Perfiles** (rango requerido ficticio 60–80, regla de `ContrasteDimension`):

| Perfil | Percentil | Contraste | Lectura para el reclutador |
|---|---|---|---|
| A | 70 | Coincide | Dentro del rango requerido |
| B | 45 | Brecha | Por debajo del mínimo; indagar |
| C | 92 | AProfundizar | Excede el máximo; indagar en entrevista |

**Protocolos** (umbrales: deseabilidad 0.80, latencia 1500 ms / 30 %, patrón 5 ítems, consistencia 0.50):

| Protocolo | Detectores marcados | Esperado |
|---|---|---|
| Normal | Ninguno | Sí |
| Patrón mecánico (misma opción ×10, 600 ms) | `PATRON_MECANICO`, `LATENCIA` | Sí |
| Deseabilidad social alta | `DESEABILIDAD_SOCIAL` (solo ese) | Sí |

## 2. Checklist

- [x] El contraste es interpretable (tres estados, sin números ocultos).
- [x] Las brechas se ordenan de forma coherente con el percentil.
- [x] Ninguna salida suena a veredicto: todos los textos dicen «se marca para revisión profesional».
- [x] Los umbrales marcan lo esperado y no marcan de más (protocolo normal sin marcas).

## 3. Observaciones y ajustes

| ID | Observación | Decisión | Estado |
|---|---|---|---|
| `VAL04-OBS-01` | Las 4 plantillas solo definían `DESEABILIDAD_SOCIAL` y `CONSISTENCIA_DIF_MAX`: sin umbral, `LATENCIA` y `PATRON_MECANICO` nunca marcaban. | Se agregan como **datos** `LATENCIA_MIN_MS=1500`, `LATENCIA_PROP_MAX=0.30`, `PATRON_LONGITUD_MAX=5` en las plantillas. Sin cambio de lógica. | Cerrada |
| `VAL04-OBS-02` | Instrumentos ya instalados conservan sus umbrales anteriores. | Se ajustan desde la edición de instrumento (datos). No requiere código ni Issue. | Cerrada |

Cambios de código pedidos: **ninguno** (no corresponde abrir Issues).

## 4. Verificación tras el ajuste

`dotnet test`: Application 276/276, API 174 OK + 1 omitido (Gemini real sin clave).

## 5. Conformidad

| Rol | Responsable | Estado | Fecha |
|---|---|---|---|
| Profesional asesora externa | — | No aplica (escenario ficticio avalado por la cátedra) | `2026-11-13` |
| Coordinación de validación | Equipo TEST RH | Pendiente de firma del acta por el responsable | `2026-11-13` |

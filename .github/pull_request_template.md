## Qué hace este PR

<!-- Describí brevemente los cambios realizados y el problema o requerimiento que resuelven. -->

## Tarea asociada

- **ID de tarea (Plan / Notion):** <!-- Ej.: GES-01, EVA-02, IA-01 -->
- **Requerimientos (RF / RNF):** <!-- Ej.: RF-01, RNF-01 -->

## Cómo se probó

<!-- Comandos ejecutados y pasos realizados para verificar el funcionamiento. -->

- [ ] `dotnet build` y `dotnet test` pasan sin errores ni advertencias.
- [ ] `npm run lint`, `npm run build` y `npm test` pasan en verde (si hubo cambios en frontend).

## Checklist de criterios

- [ ] Respeta el principio rector: ninguna salida emite un veredicto «apto / no apto».
- [ ] No se exponen datos personales hacia los esquemas `psicometria` ni `ia` (ADR 0001).
- [ ] No se incluyen credenciales, claves ni secretos en el código ni en archivos de configuración versionados.
- [ ] Los datos de ejemplo o semilla están marcados explícitamente como `FICTICIO`.
- [ ] La documentación (`docs/`) fue actualizada si cambió algún contrato, modelo o requerimiento verificado.

# ADR 0002 — Reloj de pared, suspensión y bloqueo sin kill

- Estado: aceptado
- Fecha: 2026-11-26
- Contexto: el cuenta atrás debe sobrevivir a suspensiones del equipo y el bloqueo de distracciones no debe destruir trabajo sin guardar.

## Decisión

- `IClock` expone hora UTC y `TickMs`. El tiempo restante se calcula con reloj de pared.
- Si el bucle detecta un hueco anómalo entre ticks, la sesión se pausa en el último instante observado: el tiempo dormido no se descuenta. El bloqueo de la sesión de Windows (`SessionSwitch`) también pausa de inmediato. El regreso del usuario nunca reanuda automáticamente.
- El bloqueo solo actúa durante un enfoque en curso: minimizar por defecto; cerrar amablemente mediante `WM_CLOSE`. Nunca se usa `Process.Kill`.
- Los avisos visual/sonoro se limitan por aplicación, pero cada intercepción se registra en la base de datos.

## Alternativas rechazadas

- `DispatcherTimer` como única fuente de tiempo: se desincroniza tras suspender.
- Terminar procesos: riesgo de pérdida de datos del usuario.

## Consecuencias

- La pausa por suspensión/bloqueo es conservadora: puede pausar una sesión aunque el hueco se debiera a una carga puntual del sistema.
- Las apps elevadas no se pueden manipular desde un proceso estándar (UIPI); se registran pero no se cierran.

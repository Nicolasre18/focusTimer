# Focus Timer

Aplicación de escritorio para Windows que gestiona bloques de enfoque/descanso, registra la aplicación activa durante las sesiones, bloquea distracciones y muestra métricas diarias. Los datos se guardan solo en `%LOCALAPPDATA%\FocusTimer\focus.db`: sin capturas de pantalla, teclado ni red.

## Requisitos

- Windows 10/11.
- .NET 8 SDK para compilar y ejecutar desde código fuente. La publicación es autocontenida `win-x64` y no requiere .NET instalado en el equipo destino.

## Uso

- **Enfoque / descanso:** bloques simples, sin ciclos Pomodoro. Pausa manual y automática por inactividad (5 min por defecto, configurable). El bloqueo de la sesión de Windows o una suspensión pausan el bloque; el regreso del usuario no lo reanuda automáticamente.
- **Atajo global:** `Ctrl+Alt+F` por defecto para iniciar, pausar o reanudar el enfoque; no actúa durante el descanso. Se puede cambiar en **Ajustes**.
- **Bandeja:** cerrar la ventana oculta la app en la bandeja y la sesión continúa. Para salir, usar **Salir** en el menú del icono. Arranque automático opcional, desactivado por defecto.
- **Reglas:** bloqueo por proceso y, opcionalmente, por texto en el título. Minimizar es la acción por defecto; cerrar usa `WM_CLOSE` (cierre amable, nunca `Kill`). Solo actúa durante un enfoque en curso.
- **Panel:** cinta del día, KPIs, aplicaciones principales, tiempo en distractores, intercepciones, tendencia de 7 días y exportación CSV.

## Comandos

```powershell
dotnet build FocusTimer.sln -c Release --nologo
dotnet test FocusTimer.sln --nologo
openspec validate --all
dotnet publish src/FocusTimer.App -c Release -r win-x64 --self-contained true -o publish
```

El ejecutable publicado queda en `publish/FocusTimer.exe`.

Comprobaciones de escritorio (con la publicación ya generada):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools/smoke.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File tools/ui-qa.ps1
```

`tools/ProbeHarness` permite verificar manualmente el proceso en primer plano, la inactividad, la ventana, el arranque automático y el registro del atajo global.

## Estado y verificación

| Comprobación | Resultado |
|---|---|
| Build Release | 0 errores, 0 advertencias |
| Pruebas unitarias | 34/34 |
| `openspec validate --all` | 5 especificaciones válidas |
| `tools/smoke.ps1` | arranque, ventana visible, instancia única |
| `tools/ui-qa.ps1` | 19/19 comprobaciones de UI Automation |
| Exportación CSV | verificada con el nombre propuesto por el diálogo nativo |

El detalle de QA, incluidos los casos no ejecutados en entorno automatizado, está en `docs/qa.md`.

## Especificación y decisiones

- `openspec/specs/`: especificaciones vigentes de las cinco capacidades.
- `openspec/changes/archive/2026-11-26-add-focus-timer-mvp/`: propuesta, diseño, deltas y tareas del MVP archivado.
- `docs/adr/`: decisiones de arquitectura (stack y límites; reloj, suspensión y bloqueo).
- `docs/qa.md`: checklist y resultados de verificación.

## Limitaciones del MVP

- No se bloquean procesos elevados ni se garantiza la interceptación en juegos a pantalla completa.
- No hay sincronización en la nube ni instalador.
- Pendiente de comprobación manual en entorno real: overlay/sonido al interceptar, suspensión/reanudación, cambio de sesión de Windows, DST real y guardado del CSV en una ruta elegida interactivamente.

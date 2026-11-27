# Focus Timer

Aplicación de escritorio para Windows que gestiona bloques de enfoque, registra la aplicación activa durante las sesiones, bloquea distracciones y muestra métricas diarias. Los datos se guardan solo en `%LOCALAPPDATA%\FocusTimer\focus.db`.

## Requisitos

- Windows 10/11
- .NET 8 SDK para compilar y ejecutar desde código fuente (la publicación es autocontenida)

## Comandos

```powershell
dotnet build FocusTimer.sln
dotnet test FocusTimer.sln
dotnet publish src/FocusTimer.App -c Release -r win-x64 --self-contained true -o publish
```

El ejecutable publicado queda en `publish/FocusTimer.exe`. Cerrar la ventana oculta la app en la bandeja; para salir, usar el menú del icono.

## Especificación

El alcance y el estado de implementación viven en `openspec/changes/add-focus-timer-mvp/`:

- `proposal.md`: motivación y capabilities.
- `design.md`: arquitectura y decisiones técnicas.
- `specs/`: contratos de comportamiento por capability.
- `tasks.md`: lista de tareas y su progreso.

## Limitaciones del MVP

No se bloquean procesos elevados ni se garantiza la interceptación en juegos a pantalla completa. No hay sincronización en la nube ni instalador.

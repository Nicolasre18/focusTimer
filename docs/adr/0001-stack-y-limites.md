# ADR 0001 — Stack Windows y límites entre capas

- Estado: aceptado
- Fecha: 2026-11-26
- Contexto: el MVP es una aplicación de escritorio para Windows que necesita integración nativa (bandeja, hotkey global, ventana activa), persistencia local y una interfaz de precisión, sin dependencias externas innecesarias.

## Decisión

- .NET 8 + WPF, con `UseWindowsForms` para `NotifyIcon`; Windows-only en el MVP.
- Cuatro proyectos: `Core` (sin WPF/SQLite/Win32), `Infrastructure` (adaptadores y SQLite), `App` (WPF + composición root), `Tests`.
- `Microsoft.Data.Sqlite`, `CommunityToolkit.Mvvm`, `Microsoft.Extensions.DependencyInjection`, xUnit; gráficas dibujadas con primitivas WPF, sin librerías de charting.
- Los datos se guardan en `%LOCALAPPDATA%\FocusTimer\focus.db`; la publicación es autocontenida `win-x64`.
- La orquestación de sesión vive en `Core`; `AppController` solo gestiona bandeja, hotkey, IPC, overlay y el bucle de monitoreo.

## Alternativas rechazadas

- Multiplataforma/Avalonia: retrasaría el MVP y añadiría adaptadores que Windows ya resuelve de forma nativa.
- Generic Host y librerías de bandeja/charting de terceros: más dependencias sin beneficio funcional.

## Consecuencias

- Portar a otro sistema operativo exige reimplementar los adaptadores y la capa de presentación, no la lógica de sesión ni las métricas.
- La UI depende de WPF y no puede ejecutarse en pruebas automatizadas sin UI Automation.

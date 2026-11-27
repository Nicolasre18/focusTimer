# Tasks

## 1. Scaffolding y configuración

- [x] 1.1 Crear `FocusTimer.sln` con los proyectos `Core` (net8.0), `Infrastructure` (net8.0-windows), `App` (WPF, `UseWindowsForms=true`) y `Tests` (xUnit); añadir `Microsoft.Data.Sqlite`, `CommunityToolkit.Mvvm`, `Microsoft.Extensions.DependencyInjection`, `xunit` y `Microsoft.NET.Test.Sdk`. Verificar con `dotnet build FocusTimer.sln` sin errores.
- [x] 1.2 Añadir `.gitignore` para `bin/`, `obj/` y publicaciones, y un `README.md` inicial con requisitos y comandos. Verificar que `dotnet build` tras `git clean` no dependa de artefactos generados.

## 2. Dominio y reglas (`Core`)

- [x] 2.1 Definir entidades y enumeraciones: `Session`, `UsageInterval`, `IdlePeriod`, `BlockEvent`, `AppRule`, `SessionKind`, `SessionStatus`, `BlockAction`, `Hotkey`. Verificar que `Core` no referencia WPF, SQLite ni Win32 mediante inspección de los `.csproj`.
- [x] 2.2 Implementar `IClock`, `SessionStateMachine` (inicio, pausa manual, reanudación, pausa por inactividad, finalización, detención) con invariante de una sola sesión activa. Verificar con tests xUnit de todas las transiciones, incluido el rechazo a iniciar una segunda sesión.
- [x] 2.3 Implementar `DistractionRuleMatcher`: comparación de procesos sin distinción de mayúsculas, `Contains` sobre título, preferencia de regla con patrón, ignorar reglas desactivadas. Verificar con tests para cada caso, incluida la ausencia de coincidencia.
- [x] 2.4 Implementar `IdlePolicy` con umbral configurable y decisión de bloqueo por fase (solo `FocusRunning`). Verificar con tests que descansos, pausas y fuera de sesión no bloquean.
- [x] 2.5 Implementar `DailyAggregator`: total monitoreado, reparto enfoque/descanso, ranking de apps, tiempo en distractores, intercepciones, sesiones completadas y reparto de intervalos que cruzan medianoche en hora local. Verificar con tests de agregación incluido el cruce de medianoche y el día sin datos.

## 3. Persistencia (`Infrastructure`)

- [x] 3.1 Crear `Database` con ruta `%LOCALAPPDATA%\FocusTimer\focus.db`, `WAL`, `PRAGMA user_version = 1` y las seis tablas del diseño. Verificar con un test que crea la base en una ruta temporal y comprueba esquema y versión.
- [x] 3.2 Implementar repositorios de sesión, intervalos de uso, periodos inactivos y eventos de bloqueo con escrituras incrementales y consultas por rango de fechas. Verificar con tests de ida y vuelta (guardar → leer) y de persistencia parcial antes de cerrar la conexión.
- [x] 3.3 Implementar `SettingsStore` y `AppRuleStore` con valores por defecto (25/5 min, umbral 5 min, sonido activado, sin arranque automático) y reglas iniciales vacías. Verificar con tests de persistencia de ajustes y reglas tras reiniciar el repositorio.

## 4. Adaptadores de Windows (`Infrastructure`)

- [x] 4.1 Implementar `IForegroundWindowProbe` con `GetForegroundWindow`, `GetWindowThreadProcessId`, `GetWindowText`, recorte del título a 256 caracteres y exclusión del propio proceso/shell. Verificar manualmente con una pequeña ejecución que imprima el proceso activo al cambiar entre dos apps (QA registrado en `docs/qa.md`).
- [x] 4.2 Implementar `IIdleProbe` con `GetLastInputInfo` y detección de bloqueo de sesión vía `SystemEvents.SessionSwitch`. Verificar manualmente que el estado inactivo aparece tras el umbral y al bloquear Windows.
- [x] 4.3 Implementar `IWindowController` con minimizar (`SW_MINIMIZE`) y cierre amable (`WM_CLOSE`), más `GlobalHotkey` con `RegisterHotKey` y detección de suspensión por hueco de ticks. Verificar manualmente que Chrome se minimiza y que un cierre amable no mata el proceso.
- [x] 4.4 Implementar `INotificationService` con `NotifyIcon` de WinForms (texto con tiempo restante), `SystemSounds` y `AutoStart` mediante `HKCU\...\Run`. Verificar manualmente notificación, icono con tooltip y activación/desactivación del arranque automático.

## 5. Orquestación (`Core` + `App`)

- [x] 5.1 Implementar `MonitoringService`: bucle de 1 s que consulta ventana e inactividad, acumula intervalos contiguos, hace flush cada 15 s y al pausar/detener. Verificar con tests de acumulación, cambio de título, exclusión de la propia app y pausa por inactividad.
- [x] 5.2 Implementar `SessionCoordinator`: comandos de inicio/pausa/reanudación/detención, persistencia de la sesión, auditoría de eventos de bloqueo y recuperación de sesiones huérfanas como `Interrupted` al arrancar. Verificar con tests de ciclo de vida completo y de recuperación.
- [x] 5.3 Implementar `BlockingService`: evaluar regla sobre la ventana activa, aplicar acción solo en enfoque, registrar evento y limitar overlay/sonido a 5 s por proceso. Verificar con tests de decisión (enfoque vs descanso, primera vez vs repetido).

## 6. Interfaz WPF

- [x] 6.1 Crear `App.xaml` con el sistema de colores y tipografía del diseño, ventana principal con rail lateral y navegación entre Enfoque/Panel/Reglas/Ajustes; `OnClosing` oculta en bandeja. Verificar arranque visual y que cerrar no termina el proceso.
- [x] 6.2 Implementar `FocusView` y su ViewModel: dial con graduaciones dibujado en WPF, tiempo restante, botones Iniciar/Pausar/Reanudar/Descansar/Detener y aplicación activa en vivo. Verificar visualmente el barrido del dial y que la pausa congela el valor.
- [x] 6.3 Implementar `RulesView` con selector de procesos en ejecución, edición de proceso/patrón/acción y activación; `SettingsView` con duraciones, umbral, sonido, atajo, arranque automático, ruta de datos y borrado de historial. Verificar que los cambios persisten tras reiniciar y que los valores inválidos se rechazan.
- [x] 6.4 Implementar `DashboardView`: cinta del día, KPIs, ranking de apps, tendencia de 7 días, selector de fecha y exportación CSV. Verificar visualmente con datos semilla y comprobando el fichero CSV generado (columnas y ausencia de fichero si no hay datos).
- [x] 6.5 Implementar `BlockOverlayWindow` (siempre encima, mensaje y nombre de app) y conectar menú de bandeja y atajo global con los comandos del coordinador; instancia única con `Mutex` + pipe con nombre. Verificar que un segundo inicio muestra la ventana existente y que el atajo funciona con la app en bandeja.

## 7. Verificación final y entrega

- [x] 7.1 Escribir `docs/qa.md` con el checklist manual de Win32 (ventana activa, minimizar, cerrar amable, inactividad, suspensión, bandeja, atajo, DST/medianoche), ejecutar los casos posibles en el entorno y registrar resultados y limitaciones. Verificar que cada caso tenga resultado observado o una limitación explicada (suspensión real, DST y avisos reales quedan documentados como no ejecutados).
- [x] 7.2 Ejecutar `dotnet build FocusTimer.sln -c Release`, `dotnet test FocusTimer.sln` y `openspec validate add-focus-timer-mvp --strict`; publicar con `dotnet publish src/FocusTimer.App -c Release -r win-x64 --self-contained true -o publish`. Verificar que los tres comandos pasan y que `publish/FocusTimer.exe` inicia sin .NET instalado en la máquina de destino (comprobación manual).

## Workflow follow-up

- Revisión `code-review` completada (estándares y especificación): se corrigieron la edición de reglas, la pausa al bloquear la sesión y tras suspensión, el texto del overlay, el refresco de la bandeja, el alcance del atajo, el recorte del CSV al día, las transacciones multisedente, la exclusión de la ventana del shell y los artefactos de depuración versionados. Las decisiones de arquitectura se registraron en `docs/adr/`.
- Archivar el cambio con `openspec archive add-focus-timer-mvp` cuando la revisión y la QA estén completas.

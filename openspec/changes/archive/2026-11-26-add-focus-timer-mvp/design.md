# Design

## Context

El repositorio está vacío salvo el scaffold de OpenSpec. El entorno es Windows con .NET 8 SDK instalado; no hay Rust ni código previo que condicione la arquitectura. La app debe vivir en segundo plano durante toda la jornada, observar la ventana activa y actuar sobre ella, por lo que el acceso a Win32 y el consumo en segundo plano son restricciones de primer orden. La motivación y el alcance funcional están en `proposal.md`; los requisitos observables en `specs/`.

## Goals / Non-Goals

**Goals:**

- Aislar la lógica de negocio (sesiones, inactividad, reglas, agregación) de WPF y de Win32 para poder probarla sin escritorio.
- Mantener un único bucle de 1 s para muestrear ventana activa, inactividad y tiempo de sesión, con bajo consumo.
- Persistir cada cambio relevante (intervalos, eventos, sesión, ajustes) de forma incremental.
- Construir una identidad visual propia sin depender de una librería de gráficas.

**Non-Goals:**

- Soporte de macOS/Linux, bloqueo por red/archivo `hosts`, bloqueo por extensión de navegador.
- Ciclos Pomodoro con descansos largos, objetivos, puntuación de productividad ni tendencias mensuales (evolución futura).
- Ejecutar como administrador, burlar juegos a pantalla completa ni bloquear procesos elevados.
- Instalador, actualizaciones automáticas ni sincronización en la nube.

## Decisions

### 1. .NET 8 + WPF, Windows-only

Se eligió WPF frente a Electron y Tauri: da acceso directo a P/Invoke sin módulos nativos, consume menos memoria en segundo plano y el SDK ya está instalado. Tauri habría exigido instalar Rust; Electron habría requerido un helper nativo para tracking/bloqueo. Las interfaces de `Core` permiten añadir otros SO después sin tocar la lógica.

### 2. Solución de cuatro proyectos

```
FocusTimer.sln
├─ src/FocusTimer.Core          net8.0   dominio, reglas, agregación, puertos
├─ src/FocusTimer.Infrastructure net8.0-windows  Win32, SQLite, avisos, ajustes
├─ src/FocusTimer.App           net8.0-windows  WPF, MVVM, tray, overlays
└─ tests/FocusTimer.Tests       net8.0  xUnit (dominio + persistencia)
```

`Core` no referencia WPF ni SQLite. `App` compone dependencias mediante `Microsoft.Extensions.DependencyInjection`, sin `Generic Host`. No se añade una capa de Application independiente: los servicios de orquestación viven en `Core` detrás de interfaces y los adaptadores en `Infrastructure`. Alternativa rechazada: un proyecto único, imposible de testear sin escritorio.

### 3. SQLite simple, sin ORM

`Microsoft.Data.Sqlite` con repositorios y SQL explícito. EF Core añadiría dependencias y una capa de migraciones innecesaria para seis tablas. Esquema:

- `session(id, kind, started_at, ended_at, planned_seconds, status, auto_paused_seconds, last_heartbeat_at)`
- `usage_interval(id, session_id, process_name, window_title, started_at, ended_at, kind)`
- `idle_period(id, session_id, started_at, ended_at)`
- `block_event(id, session_id, process_name, window_title, occurred_at, action)`
- `app_rule(id, process_name, title_pattern, action, enabled, created_at)`
- `setting(key, value)`

Fechas en UTC (ISO-8601); la agregación convierte a hora local y reparte intervalos que cruzan medianoche. `PRAGMA user_version` controla la versión del esquema. Las operaciones que agrupan varias sentencias (creación del esquema, guardado de ajustes, cierre de registros abiertos y borrado de historial) usan transacciones cortas; las escrituras de una sola sentencia son atómicas por sí mismas. Se activa `WAL`.

### 4. Reloj y detección de suspensión

`IClock` expone hora UTC y `Stopwatch` para el cuenta atrás. El tiempo restante se calcula con reloj de pared (sobrevivir a suspensiones), y el bucle detecta huecos anómalos entre ticks: si el equipo durmió, la sesión se pausa en lugar de consumir el tiempo. Alternativa rechazada: `DispatcherTimer` puro, que se desincroniza tras suspender.

### 5. Tracking con un sondeo por segundo

`GetForegroundWindow` + `GetWindowThreadProcessId` + `GetWindowText`, y `GetLastInputInfo` para inactividad. Cada segundo se compara la identidad observada con el intervalo abierto; si cambia, se cierra y se abre otro. Se hace flush cada 15 s y al pausar/detener/cerrar. El título se recorta a 256 caracteres. Se excluyen el propio proceso y la ventana del shell. Alternativa rechazada: hook de eventos de ventana, más frágil y con más código nativo.

### 6. Inactividad

Umbral configurable (5 min por defecto). Al superarse: pausa automática de la sesión, cierre del intervalo, inserción de `idle_period`, desactivación del bloqueo. `SystemEvents.SessionSwitch` pausa de inmediato al bloquear la sesión de Windows. El regreso del input NO reanuda la sesión: requiere acción manual.

### 7. Bloqueo sin kill

Coincidencia case-insensitive por proceso y `Contains` sobre el título; gana la regla con patrón de título. Solo en `FocusRunning`. Acciones: `SW_MINIMIZE` (por defecto) o `WM_CLOSE` (cierre amable, que puede pedir guardar). Se descartó `Process.Kill` por riesgo de pérdida de datos. Anti-spam: una sola ventana overlay y sonido cada 5 s por proceso; el evento sí se registra siempre. Sin elevación de permisos: las apps elevadas no son manipulatebles desde un proceso estándar (UIPI).

### 8. Bandeja, instancia única y atajo

`System.Windows.Forms.NotifyIcon` habilitado con `<UseWindowsForms>true</UseWindowsForms>` en el proyecto WPF evita una dependencia de terceros. La instancia única usa un `Mutex` con nombre y un pipe con nombre para pedir a la instancia existente que muestre su ventana. `RegisterHotKey` registra el atajo global; se libera al salir. Autostart mediante `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (sin admin).

### 9. Avisos

Notificación de bandeja + `SystemSounds` con tres sonidos distintos (fin de enfoque, fin de descanso, intercepción), silenciables. Se descartó WinRT toast porque exige paquetes adicionales y reglas de identidad de app.

### 10. UI y sistema visual

MVVM con `CommunityToolkit.Mvvm`. Una ventana principal con rail lateral (Enfoque, Panel, Reglas, Ajustes) y una ventana overlay siempre encima. Tamaño base 1120×720, mínimo 900×620.

Tokens: grafito cálido `#15171A`, superficie `#1C1F23`, línea `#33383F`, texto `#EDE9E1`, ámbar `#E3A33C`, cobre `#C46B45`, alerta `#C4503C`; bandas de datos teal `#4F7F78`, pizarra `#5E7391`, oliva `#8C8A4E`, rosa `#A8626E`. Tipografía: Bahnschrift para numerales y etiquetas, Segoe UI Variable para texto (ambas del sistema; sin fuentes empaquetadas).

Elemento de firma: dial con graduaciones para el temporizador y "cinta del día" (bands por aplicación, corchetes de sesión, pulso por intercepción). Se dibujan con `DrawingVisual`/`Canvas` en WPF; se descartó LiveCharts2 porque una librería genérica no permite ese lenguaje visual y añade una dependencia. Se respeta `SystemParameters.ClientAreaAnimation`.

### 11. Pruebas

Tests de dominio: transiciones de estado, pausa por inactividad, coincidencia de reglas, reparto por medianoche, agregación y decisión de bloqueo. Test de persistencia con base de datos temporal. QA manual para Win32 (minimizar, cerrar, apps elevadas, suspensión, bandeja). No se automatiza la interacción con ventanas reales: sería frágil y lento.

## Risks / Trade-offs

- **Apps elevadas / juegos exclusivos no se pueden bloquear de forma fiable** → documentar limitación; no ejecutar como admin en el MVP.
- **El sondeo de 1 s puede perderse si el equipo se suspende** → detección de hueco anómalo + pausa de la sesión.
- **Los títulos pueden contener información sensible** → se guardan solo en local; la UI permite borrar el historial desde Ajustes.
- **`NotifyIcon` de WinForms dentro de WPF** → se habilita interop en el proyecto; es una combinación soportada y evita dependencias externas.
- **Bahnschrift no está disponible en compilaciones antiguas de Windows 10** → fallback a Segoe UI Semibold en XAML.
- **Bloqueo "cerrar" puede mostrar diálogos de guardado que capturan el foco** → tras `WM_CLOSE` se muestra el overlay; se recomienda "minimizar" por defecto.
- **Cambios de zona horaria o DST** → agregación siempre en hora local del momento; las fechas se calculan desde UTC convertido con `TimeZoneInfo.Local`.

## Migration Plan

No hay datos previos: al iniciar se crea el directorio `%LOCALAPPDATA%\FocusTimer`, la base y el esquema (`user_version = 1`). Para desinstalar basta cerrar la app desde la bandeja y borrar la carpeta de publicación; los datos se conservan a menos que se eliminen explícitamente desde Ajustes. Rollback = volver a la versión anterior del ejecutable; el esquema solo se amplía con columnas opcionales en futuras versiones.

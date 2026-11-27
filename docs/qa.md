# QA — Focus Timer MVP

Fecha: 2026-11-26. Entorno: Windows, .NET 8 SDK, publicación `win-x64` autocontenida.

## 1. Comandos automatizados

| Comando | Resultado observado |
|---|---|
| `dotnet build FocusTimer.sln -c Release --nologo` | Compilación correcta: 0 errores, 0 advertencias. Actúa como typechecker de C# y valida XAML; el repo no tiene un linter independiente configurado. |
| `dotnet test FocusTimer.sln --nologo` | `Passed! - Failed: 0, Passed: 34, Skipped: 0, Total: 34`. |
| `openspec validate add-focus-timer-mvp --strict` | `Change 'add-focus-timer-mvp' is valid`. |
| `dotnet publish src/FocusTimer.App -c Release -r win-x64 --self-contained true -o publish` | Genera `publish/FocusTimer.exe` y el runtime completo sin depender del SDK en el equipo destino. |

## 2. Arranque e instancia única (`tools/smoke.ps1`)

| Caso | Resultado observado |
|---|---|
| Iniciar `publish/FocusTimer.exe` | Proceso estable tras 5 s; ventana visible con título `Focus Timer`. |
| Salida estándar / error | Sin mensajes de error en tiempo de ejecución. |
| Segundo lanzamiento | El segundo proceso termina en menos de 3 s; el primero permanece vivo y con su ventana. |
| Cerrar la ventana (`WM_CLOSE`) | El proceso sigue vivo (se oculta en la bandeja). |

Durante el QA se detectaron y corrigieron tres defectos:

1. Ciclo de DI `AppController -> MainViewModel -> SettingsViewModel -> AppController`. Resuelto con `Lazy<AppController>`.
2. La navegación por UI no refrescaba Panel/Reglas/Ajustes: la lógica estaba solo en el comando `Navigate`. Movida a `OnSelectedItemChanged`.
3. Consultas SQLite mezclaban offsets (`-05:00` vs `+00:00`) y comparaban texto, excluyendo intervalos del día. `Db.Format` normaliza todo a UTC y se añadió un test de regresión.

Tras la revisión de código (`code-review`, ejes estándares y especificación) se corrigieron además:

- Edición de reglas existentes desde la UI (antes solo se podían añadir, activar y eliminar).
- Pausa inmediata al bloquear la sesión de Windows y pausa en el último tick observado tras una suspensión, para que el tiempo dormido no consuma el enfoque; dos tests de regresión nuevos.
- Texto del overlay «Vuelve al enfoque», refresco del tiempo restante en la bandeja y alcance del atajo global limitado al enfoque.
- Exportación CSV recortada al día seleccionado (incluidos intervalos que cruzan medianoche).
- Transacciones cortas en escrituras multisedente, exclusión de la ventana del shell, ADRs en `docs/adr/` y eliminación de `err.txt`/`out.txt`.

## 3. Adaptadores Win32 (`tools/ProbeHarness`)

Salida observada:

```
Foreground: ForegroundInfo { Handle = 526056, ProcessName = chrome.exe, Title = ... , IsEmpty = False }
IdleTime: 00:00:01.9530000
WindowController: OK
AutoStart enabled: False
Hotkey registered: True
```

| Caso | Resultado |
|---|---|
| Proceso/título en primer plano | OK (`chrome.exe` con título real). |
| Tiempo de inactividad | OK (valor creciente leído de `GetLastInputInfo`). |
| `WindowController` | OK con `IntPtr.Zero` (sin acción). No se minimizó/cerró una ventana ajena para no interferir con el escritorio; el cierre amable usa `WM_CLOSE`, nunca `Kill`. |
| Arranque automático | OK (lectura de `HKCU\...\Run`, desactivado). |
| Registro de hotkey | OK (`Ctrl+Alt+F` disponible). |
| Grabación de intervalos | OK: 10 intervalos reales de `chrome.exe` y `Notepad.exe` persistidos en `%LOCALAPPDATA%\FocusTimer\focus.db`. |

## 4. Interfaz (`tools/ui-qa.ps1`)

19/19 comprobaciones con UI Automation sobre la publicación:

- Ventana principal visible y estado inicial `LISTO`.
- `Iniciar enfoque` → `ENFOQUE EN CURSO`.
- `Pausar` → `ENFOQUE EN PAUSA`.
- `Reanudar` → `ENFOQUE EN CURSO`.
- `Detener` → `LISTO`.
- Navegación a `Panel`, `Reglas` y `Ajustes`, con sus vistas renderizadas.
- Guardar con duración `999` → mensaje `Duraciones inválidas...`; `Recargar` restaura el valor válido.

## 5. Panel y exportación CSV

Tras corregir la normalización UTC, el Panel muestra `top apps` (`chrome.exe`, `Notepad.exe`) con los intervalos grabados. La exportación se ejecutó desde el botón **Exportar CSV**; el diálogo nativo se completó aceptando el nombre propuesto (`focustimer-2026-11-26.csv`) y se generó un archivo con cabecera:

```
fecha,fase,proceso,titulo,duracion_segundos,distractora
2026-11-26 20:08:00,enfoque,chrome.exe,Taller_Comparacion_Modelos_ML (1).ipynb - Colab - Google Chrome,1,no
...
```

La automatización no logró enfocar de forma fiable el campo de ruta del diálogo común de Windows; el flujo se validó aceptando el nombre propuesto. La escritura en una ruta arbitraria queda como comprobación manual pendiente.

## 6. Cobertura por pruebas unitarias

- Máquina de estados: inicio, pausa manual/automática, reanudación, finalización, rechazo de segunda sesión.
- Reglas de distracción: proceso, patrón en título, prioridad, reglas desactivadas.
- `IdlePolicy`: solo bloquea durante enfoque en curso.
- `DailyAggregator`: KPIs, ranking, distractores y cruce de medianoche.
- Persistencia SQLite: esquema, WAL, `user_version`, ida y vuelta de sesiones, intervalos, eventos, ajustes, reglas y consultas con offsets mixtos.
- Orquestación: flush incremental, recuperación de sesiones huérfanas, decisión de bloqueo, limitación de avisos, pausa por suspensión y bloqueo de sesión de Windows.

## 7. Límites de la verificación automatizada

Los siguientes casos dependen de interacción humana o del entorno y quedan registrados como **no ejecutados en este entorno**, aunque están cubiertos por código y pruebas unitarias:

- Overlay y sonido al interceptar una aplicación real.
- Suspensión/reanudación del equipo y cambio de sesión de Windows.
- Cruce de medianoche/DST con datos reales (sí cubierto con tests sintéticos).
- Guardado del CSV en una ruta elegida interactivamente (sí verificado con el nombre propuesto por el diálogo).

## 8. Resultado global

**MVP revisado, corregido y verificado.** La revisión de estándares y especificación se completó; sus hallazgos quedaron resueltos y registrados en `docs/adr/`, `tasks.md` y este documento. El cambio de OpenSpec se archiva a continuación.

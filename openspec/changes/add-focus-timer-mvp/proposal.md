# Proposal

## Why

Necesito una aplicación de escritorio en Windows que me ayude a concentrarme y a entender en qué gasto el tiempo: hoy no existe ninguna herramienta en este repositorio y no tengo visibilidad de mis bloques de trabajo ni de las distracciones que me interrumpen.

## What Changes

- Crear una aplicación WPF de Windows ("Focus Timer") con un temporizador simple de enfoque/descanso, pausa manual y pausa automática por inactividad.
- Registrar automáticamente la aplicación activa (proceso y título de ventana) **solo durante las sesiones**, con detección de inactividad y sin capturas, teclado ni envío de datos fuera del equipo.
- Bloquear distracciones definidas por reglas (proceso y patrón opcional en el título): minimizar la ventana por defecto, o cerrarla de forma amable si la regla lo indica, con overlay y aviso sonoro.
- Mostrar un panel diario con tiempo monitoreado, reparto enfoque/descanso, top de aplicaciones, tiempo en distractores, intercepciones, tendencia de 7 días y exportación CSV.
- Integrarse con el escritorio: icono en bandeja, instancia única, atajo global, autostart opcional, estado de sesión persistente y recuperación segura ante cierres inesperados.
- Diseñar una interfaz propia con dial de cronógrafo y "cinta del día" como elementos distintivos.

Todo el comportamiento es nuevo; no hay cambios que rompan compatibilidad.

## Capabilities

### New Capabilities

- `focus-sessions`: ciclo de vida de los bloques de enfoque y descanso, estados, pausas, inactividad, finalización y recuperación.
- `activity-tracking`: muestreo de la ventana activa, detección de inactividad y registro de intervalos de uso dentro de las sesiones.
- `distraction-blocking`: reglas de aplicaciones, coincidencia, acciones de bloqueo, overlay y avisos.
- `daily-metrics`: agregación diaria, tendencia semanal, panel visual y exportación CSV.
- `desktop-integration`: bandeja, instancia única, atajo global, arranque automático, ajustes y persistencia local.

### Modified Capabilities

Ninguna; el repositorio no contiene specs previas.

## Impact

- Proyecto nuevo desde cero: solución .NET 8 con proyectos Core (dominio + puertos), Infrastructure (Win32 + SQLite), App (WPF/MVVM) y Tests (xUnit).
- Dependencias: `Microsoft.Data.Sqlite`, `CommunityToolkit.Mvvm`, `Microsoft.Extensions.DependencyInjection`, `xUnit` + SDK de tests. Interop con WinForms para el icono de bandeja.
- Datos locales en `%LOCALAPPDATA%\FocusTimer\focus.db`; sin servicios remotos ni telemetría.
- Publicación autocontenida `win-x64` en carpeta; sin instalador en el MVP.
- Limitaciones conocidas: el bloqueo no puede actuar sobre procesos elevados ni garantizar ventanas de juegos a pantalla completa sin ejecutar la app como administrador.

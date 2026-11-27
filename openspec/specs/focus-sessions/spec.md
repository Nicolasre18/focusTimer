# focus-sessions Specification


## Purpose

Define el ciclo de vida de los bloques de enfoque y descanso para que la persona pueda trabajar por intervalos, pausarlos y recuperar su estado sin perder el historial de sesiones.
## Requirements


### Requirement: Duraciones configurables
El sistema SHALL permitir configurar la duración del bloque de enfoque y del descanso en minutos, con valores enteros positivos, y conservar esos valores entre ejecuciones.

#### Scenario: Cambiar la duración
- **WHEN** la persona define 40 minutos de enfoque y 10 de descanso en Ajustes
- **THEN** las siguientes sesiones usan 40 y 10 minutos respectivamente

#### Scenario: Valor inválido
- **WHEN** la persona introduce 0 o un valor no numérico
- **THEN** el sistema rechaza el cambio y mantiene la configuración anterior

### Requirement: Inicio, pausa y reanudación manual
El sistema SHALL permitir iniciar un bloque, pausarlo y reanudarlo manualmente, y SHALL mantener el tiempo restante sin avanzar mientras está pausado.

#### Scenario: Pausar un enfoque
- **WHEN** la persona pulsa "Pausar" después de 5 minutos de un bloque de 25
- **THEN** el temporizador muestra 20 minutos restantes y deja de avanzar hasta "Reanudar"

#### Scenario: Reanudar un descanso
- **WHEN** la persona reanuda un descanso pausado
- **THEN** el temporizador continúa desde el tiempo restante anterior

### Requirement: Una sola sesión activa
El sistema SHALL permitir como máximo una sesión activa a la vez y SHALL impedir iniciar un bloque nuevo sin cerrar o detener el anterior.

#### Scenario: Iniciar enfoque durante un descanso
- **WHEN** hay un descanso en curso y la persona intenta iniciar un enfoque
- **THEN** el sistema ignora la acción y mantiene el descanso activo

### Requirement: Pausa automática por inactividad
El sistema SHALL pausar automáticamente una sesión en curso cuando no se detecte actividad de teclado o ratón durante el umbral configurado, y SHALL requerir reanudación manual.

#### Scenario: Inactividad prolongada
- **WHEN** no hay entrada del usuario durante 5 minutos durante un enfoque
- **THEN** la sesión pasa a pausada automáticamente, el tiempo restante se congela y se registra el tramo inactivo

#### Scenario: Regreso del usuario
- **WHEN** el usuario mueve el ratón después de la pausa automática
- **THEN** la sesión permanece pausada hasta que el usuario pulse "Reanudar"

### Requirement: Finalización del bloque
El sistema SHALL finalizar la sesión cuando el tiempo restante llegue a cero, marcarla como completada, emitir un aviso y volver al estado inactivo.

#### Scenario: Terminar un enfoque
- **WHEN** el temporizador de un enfoque llega a cero
- **THEN** la sesión se marca completada, se muestra una notificación y no queda ninguna sesión activa

#### Scenario: Descanso no automático
- **WHEN** termina un enfoque y la opción de inicio automático está desactivada
- **THEN** la persona debe iniciar el descanso manualmente

### Requirement: Persistencia y recuperación
El sistema SHALL persistir el estado de la sesión activa y, al arrancar, SHALL marcar como interrumpidas las sesiones que no se cerraron correctamente, sin reanudarlas automáticamente.

#### Scenario: Cierre inesperado
- **WHEN** la app se cierra con un enfoque en curso y se abre de nuevo
- **THEN** la sesión anterior aparece como interrumpida en el historial y no hay sesión activa

#### Scenario: Reinicio normal
- **WHEN** la app se abre tras finalizar todas las sesiones
- **THEN** no se muestra ninguna sesión activa y el historial conserva las sesiones completadas

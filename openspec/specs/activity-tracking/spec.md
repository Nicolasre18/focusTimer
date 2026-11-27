# activity-tracking Specification


## Purpose

Registrar en el equipo qué aplicación tiene el foco durante las sesiones para convertir ese tiempo en métricas útiles sin recoger información privada ni afectar al rendimiento del sistema.
## Requirements


### Requirement: Muestreo de la ventana activa
El sistema SHALL observar periódicamente la ventana en primer plano y SHALL registrar el nombre del proceso y el título de esa ventana mientras una sesión esté en curso.

#### Scenario: Cambio de aplicación
- **WHEN** durante un enfoque la ventana activa pasa de `code.exe` a `chrome.exe`
- **THEN** se cierra el intervalo anterior y se abre uno nuevo para `chrome.exe` con su título

#### Scenario: Sin sesión activa
- **WHEN** la persona usa aplicaciones con la app abierta pero sin enfoque ni descanso en curso
- **THEN** no se registra ningún intervalo de uso

### Requirement: Acumulación por intervalos
El sistema SHALL acumular el tiempo de cada tramo continuo en el que el mismo proceso y título permanecen en primer plano, y SHALL atribuirlo a la sesión activa y a su fase.

#### Scenario: Uso continuo
- **WHEN** `code.exe` permanece en primer plano durante 8 minutos
- **THEN** se guarda un intervalo de 8 minutos atribuido a la fase de enfoque

#### Scenario: Cambio de título en el mismo proceso
- **WHEN** el mismo `chrome.exe` cambia de título
- **THEN** se separa el intervalo para conservar el detalle por título

### Requirement: Exclusión de inactividad y de la propia app
El sistema SHALL excluir del registro los tramos de inactividad y las ventanas pertenecientes a la propia aplicación, y SHALL registrar la inactividad como un periodo separado.

#### Scenario: Pausa por inactividad
- **WHEN** se detecta inactividad y la sesión se pausa automáticamente
- **THEN** se guarda un periodo inactivo y no se cuenta como tiempo de uso de ninguna aplicación

#### Scenario: Ventana de la propia app
- **WHEN** la persona interactúa con la ventana de Focus Timer
- **THEN** esa ventana no se registra como aplicación usada

### Requirement: Privacidad de los datos
El sistema SHALL almacenar los datos exclusivamente en el equipo de la persona, sin capturas de pantalla, registro de pulsaciones, acceso a la red ni envío a servicios externos.

#### Scenario: Sin salida de datos
- **WHEN** la app registra actividad durante toda una jornada
- **THEN** toda la información permanece en el fichero local de la app y no se realiza ninguna conexión de red

### Requirement: Persistencia tolerante a fallos
El sistema SHALL guardar los intervalos de forma incremental para que un cierre inesperado no pierda el tiempo ya registrado.

#### Scenario: Cierre durante una sesión
- **WHEN** la app se cierra de forma inesperada después de 12 minutos de registro
- **THEN** los intervalos acumulados hasta ese momento siguen disponibles en el panel de métricas

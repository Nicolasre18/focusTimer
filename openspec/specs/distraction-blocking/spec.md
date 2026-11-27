# distraction-blocking Specification


## Purpose

Evitar que las aplicaciones que la persona marca como distractoras interrumpan un bloque de enfoque, con acciones visibles y reversibles que no destruyan trabajo sin guardar.
## Requirements


### Requirement: Definición de reglas
El sistema SHALL permitir crear, editar y desactivar reglas compuestas por un proceso y, opcionalmente, un texto que debe aparecer en el título de la ventana, con una acción por regla.

#### Scenario: Regla por proceso
- **WHEN** la persona crea una regla para `discord.exe` con acción minimizar
- **THEN** esa regla queda activa y se aplica a cualquier ventana de ese proceso

#### Scenario: Regla por título
- **WHEN** la persona crea una regla para `chrome.exe` con el texto `YouTube`
- **THEN** la regla solo coincide con ventanas de Chrome cuyo título contenga `YouTube`

### Requirement: Coincidencia de reglas
El sistema SHALL comparar procesos sin distinguir mayúsculas y minúsculas y SHALL aplicar la regla más específica que coincida con la ventana activa.

#### Scenario: Varias reglas aplicables
- **WHEN** coexisten una regla para `chrome.exe` y otra para `chrome.exe` + `YouTube`, y el título contiene `YouTube`
- **THEN** se aplica la regla con patrón de título

#### Scenario: Sin coincidencia
- **WHEN** la ventana activa no coincide con ninguna regla activa
- **THEN** no se realiza ninguna acción de bloqueo

### Requirement: Bloqueo durante el enfoque
El sistema SHALL aplicar la acción de la regla solo mientras una sesión de enfoque esté en curso, y SHALL NOT bloquear aplicaciones durante descansos, pausas o fuera de sesión.

#### Scenario: Distracción en enfoque
- **WHEN** `discord.exe` pasa a primer plano durante un enfoque en curso
- **THEN** el sistema aplica la acción configurada a esa ventana

#### Scenario: Distracción en descanso
- **WHEN** `discord.exe` pasa a primer plano durante un descanso
- **THEN** el sistema no interviene

### Requirement: Acciones de bloqueo
El sistema SHALL minimizar la ventana distractora por defecto y SHALL ofrecer como acción alternativa un cierre amable que permita guardar el trabajo.

#### Scenario: Acción por defecto
- **WHEN** se intercepta una aplicación con regla de minimizar
- **THEN** su ventana deja de estar en primer plano y el foco vuelve a la aplicación anterior

#### Scenario: Cierre amable
- **WHEN** se intercepta una aplicación con regla de cerrar
- **THEN** el sistema solicita el cierre de la ventana sin terminar el proceso de forma forzada

### Requirement: Overlay y aviso
El sistema SHALL mostrar un aviso visual y sonoro al interceptar una distracción, identificando la aplicación, y SHALL limitar los avisos repetidos para la misma aplicación.

#### Scenario: Primera intercepción
- **WHEN** se intercepta `discord.exe`
- **THEN** aparece un overlay con "Vuelve al enfoque", suena un aviso y se registra el evento

#### Scenario: Intentos repetidos
- **WHEN** la misma aplicación se abre de nuevo a los 2 segundos
- **THEN** se vuelve a minimizar pero no se muestra un segundo overlay ni otro sonido

### Requirement: Registro de intercepciones
El sistema SHALL registrar cada intercepción con sesión, aplicación, título y momento, para mostrarla en el panel diario.

#### Scenario: Contar intercepciones
- **WHEN** se interceptan tres aplicaciones distintas durante un enfoque
- **THEN** el panel muestra tres intercepciones en el día

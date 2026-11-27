# desktop-integration Specification


## Purpose

Integrar la app en el escritorio de Windows para que esté disponible durante toda la jornada sin ocupar la pantalla, y conservar la configuración y los datos en una ubicación local conocida.
## Requirements


### Requirement: Icono en la bandeja
El sistema SHALL mantener un icono en la bandeja del sistema con un menú para iniciar o pausar el enfoque, iniciar un descanso, abrir el panel y salir, y SHALL mostrar el tiempo restante en la información del icono.

#### Scenario: Abrir el panel desde la bandeja
- **WHEN** la persona selecciona "Abrir panel" en el menú de la bandeja
- **THEN** la ventana principal se muestra y recupera el foco

#### Scenario: Cerrar la ventana
- **WHEN** la persona cierra la ventana principal
- **THEN** la app sigue ejecutándose en la bandeja y la sesión en curso continúa

### Requirement: Instancia única
El sistema SHALL permitir una sola instancia en ejecución y SHALL mostrar la ventana de la instancia existente cuando se intente abrir de nuevo.

#### Scenario: Segundo inicio
- **WHEN** se ejecuta la app mientras ya hay una instancia activa
- **THEN** no se crea una segunda instancia y se muestra la ventana existente

### Requirement: Atajo global
El sistema SHALL ofrecer un atajo global configurable para iniciar o pausar el enfoque, activo aunque la app esté en segundo plano.

#### Scenario: Atajo con la app minimizada
- **WHEN** la persona pulsa el atajo configurado mientras la app está en la bandeja
- **THEN** se inicia un enfoque o se pausa el existente

### Requirement: Arranque automático opcional
El sistema SHALL permitir activar o desactivar el inicio automático al iniciar sesión de Windows, sin iniciarlo por defecto.

#### Scenario: Activar arranque automático
- **WHEN** la persona activa la opción en Ajustes
- **THEN** la app se registra para iniciarse con la sesión de Windows

#### Scenario: Desactivar arranque automático
- **WHEN** la persona desactiva la opción
- **THEN** el registro de inicio se elimina

### Requirement: Persistencia de ajustes
El sistema SHALL conservar entre ejecuciones las duraciones, el umbral de inactividad, las reglas, el sonido, el atajo y el estado del arranque automático.

#### Scenario: Reiniciar la app
- **WHEN** la persona cambia los ajustes y reinicia la app
- **THEN** todos los valores siguen aplicados

### Requirement: Ubicación local de datos
El sistema SHALL guardar la base de datos en `%LOCALAPPDATA%\FocusTimer\` y SHALL ofrecer la ruta en Ajustes; la app SHALL NOT requerir permisos de administrador para su uso normal.

#### Scenario: Localizar los datos
- **WHEN** la persona abre Ajustes
- **THEN** ve la ruta de la base de datos local

### Requirement: Avisos de fase
El sistema SHALL notificar visualmente el final de un enfoque y de un descanso, con sonido configurable.

#### Scenario: Fin de enfoque con sonido activado
- **WHEN** termina un enfoque y el sonido está activado
- **THEN** aparece una notificación y se reproduce el aviso de fin de enfoque

#### Scenario: Sonido desactivado
- **WHEN** termina un descanso con el sonido desactivado
- **THEN** aparece la notificación sin sonido

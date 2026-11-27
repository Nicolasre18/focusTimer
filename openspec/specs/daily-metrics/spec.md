# daily-metrics Specification


## Purpose

Convertir las sesiones y el uso registrado en una vista diaria clara que permita evaluar cuánto tiempo se trabajó, en qué aplicaciones y cuántas distracciones se intercepcionaron.
## Requirements


### Requirement: Métricas del día
El sistema SHALL mostrar, para un día local seleccionado, tiempo monitoreado, desglose enfoque/descanso, tiempo en aplicaciones marcadas como distractoras, intercepciones y sesiones de enfoque completadas.

#### Scenario: Día con actividad
- **WHEN** la persona abre el panel de un día con dos enfoques completados y 20 minutos en apps distractoras
- **THEN** el panel muestra esos valores con el tiempo monitoreado total y el número de intercepciones

#### Scenario: Día sin actividad
- **WHEN** la persona consulta un día sin sesiones registradas
- **THEN** el panel muestra los valores en cero e invita a iniciar un enfoque

### Requirement: Aplicaciones principales
El sistema SHALL listar las aplicaciones del día ordenadas por tiempo de uso descendente, con su tiempo y su porcentaje respecto al total monitoreado.

#### Scenario: Ranking de apps
- **WHEN** se registraron 60 minutos en `chrome.exe`, 30 en `code.exe` y 10 en `discord.exe`
- **THEN** el panel muestra Chrome primero con el 60 % del tiempo

### Requirement: Límite del día local
El sistema SHALL atribuir cada intervalo a la fecha local en la que ocurrió y SHALL repartir los intervalos que cruzan la medianoche entre ambos días.

#### Scenario: Sesión que cruza medianoche
- **WHEN** una sesión va de las 23:40 a las 00:10
- **THEN** 20 minutos se contabilizan en el primer día y 10 en el siguiente

### Requirement: Tendencia de siete días
El sistema SHALL mostrar una comparación de los últimos siete días con tiempo de enfoque y tiempo en distractores.

#### Scenario: Ver la semana
- **WHEN** la persona abre el panel
- **THEN** ve una gráfica de los siete días anteriores incluido el actual

### Requirement: Exportación CSV
El sistema SHALL exportar a CSV los intervalos del día seleccionado con fecha, fase, proceso, título, duración y si la aplicación era distractora.

#### Scenario: Exportar un día
- **WHEN** la persona pulsa "Exportar CSV"
- **THEN** se crea un fichero con los intervalos del día seleccionado y las columnas indicadas

#### Scenario: Exportar sin datos
- **WHEN** no hay intervalos en el día seleccionado
- **THEN** el sistema indica que no hay datos que exportar y no crea un fichero vacío

### Requirement: Distinción semántica del tiempo
El sistema SHALL etiquetar el total mostrado como "tiempo monitoreado" y SHALL NOT presentarlo como tiempo total de pantalla del equipo.

#### Scenario: Etiqueta del panel
- **WHEN** se muestran las métricas de un día
- **THEN** el total aparece como "Tiempo monitoreado" con una nota de que solo cubre las sesiones

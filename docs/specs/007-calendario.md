# Spec 007 — Calendario con recordatorios por correo

## 1. Contexto y objetivo

La app sigue hábitos e ideas, pero no tiene dónde anotar cosas con fecha: pagar una cuenta, una cita, una entrega. El dueño quiere un calendario mensual en cuadrícula (como el de Microsoft Teams), donde pueda poner recordatorios y recibir un correo cuando toque.

**Objetivo:** una pestaña "Calendario" con la cuadrícula del mes, donde el dueño crea, edita y borra recordatorios. Cada recordatorio tiene fecha, hora, repetición (una vez, cada día, cada semana o cada mes) y aviso anticipado (a la hora, 1 hora antes, 1 día antes o 1 semana antes). "Hoy" muestra el mes en pequeño y los próximos recordatorios.

**Qué no es:** no sincroniza con Google Calendar ni con el iPhone, no tiene invitados ni eventos de varios días, y no manda notificaciones push: solo correo.

## 2. Usuarios

- **Dueño (único usuario):** la persona con la cuenta de la spec 002.

## 3. Dependencias

- **Spec 002:** los endpoints del calendario exigen sesión.
- **Spec 005:** el envío reutiliza Resend (`IEmailSender`), el secreto `X-Reminder-Secret` y el flujo programado que corre cada hora.
- **Spec 006:** "Hoy" y la barra lateral ganan el calendario.

## 4. Definiciones

- **Hora del dueño:** fecha y hora en `OWNER_TIME_ZONE`. Todas las fechas y horas del calendario están en esa zona.
- **Ocurrencia:** cada día en que el recordatorio toca. Uno que no se repite tiene una sola; uno mensual el día 31 cae el último día de los meses más cortos.
- **Momento del aviso:** fecha y hora de la ocurrencia menos el aviso anticipado.
- **Precisión:** el flujo programado corre una vez por hora (minuto 17), así que el correo puede llegar hasta una hora después del momento del aviso.

## 5. Historias de usuario

- **HU-1:** Como dueño, quiero ver el mes en una cuadrícula con mis recordatorios en cada día, para saber qué tengo por delante.
- **HU-2:** Como dueño, quiero crear un recordatorio tocando un día, para no tener que escribir la fecha.
- **HU-3:** Como dueño, quiero elegir si se repite y con cuánta anticipación me avisa, para adaptarlo a cada caso.
- **HU-4:** Como dueño, quiero recibir un correo cuando llegue el momento del aviso, para no depender de abrir la app.
- **HU-5:** Como dueño, quiero ver en "Hoy" el mes y lo que viene esta semana.

## 6. Requisitos funcionales

### RF-1 — Pestaña y cuadrícula (HU-1)

- **CA-1.1:** La barra lateral deberá tener el destino "Calendario", entre "Ideas" y "Métricas", con el número de recordatorios de hoy.
- **CA-1.2:** La cuadrícula deberá mostrar el mes completo en semanas de lunes a domingo, con los días de los meses vecinos atenuados.
- **CA-1.3:** Cada día deberá mostrar hasta tres recordatorios (hora y título) y "+N más" si hay más.
- **CA-1.4:** Hoy deberá estar resaltado. Los botones "‹", "›" y "Hoy" deberán cambiar de mes.
- **CA-1.5:** En pantallas angostas, los días deberán mostrar un punto por día con recordatorios en lugar de los títulos.

### RF-2 — Crear, editar y borrar (HU-2, HU-3)

- **CA-2.1:** Al tocar un día, el sistema deberá mostrar sus recordatorios y un formulario para crear uno en esa fecha.
- **CA-2.2:** El formulario deberá pedir título (obligatorio, hasta 120 caracteres), fecha, hora, notas (opcional, hasta 1.000 caracteres), repetición y aviso.
- **CA-2.3:** Repetición: "No se repite", "Cada día", "Cada semana", "Cada mes". Aviso: "A la hora", "1 hora antes", "1 día antes", "1 semana antes".
- **CA-2.4:** Al tocar un recordatorio, el formulario deberá cargarlo para editarlo o eliminarlo. Eliminar pide confirmación.
- **CA-2.5:** Si el servidor rechaza el formulario, el sistema deberá mostrar su mensaje y conservar lo escrito.

### RF-3 — Aviso por correo (HU-4)

- **CA-3.1:** `POST /api/reminders/calendar`, con el mismo secreto que el resumen diario, deberá enviar un correo por cada ocurrencia cuyo momento del aviso esté entre las últimas 24 horas y ahora, y que no se haya enviado antes.
- **CA-3.2:** No deberá avisar de ocurrencias cuyo momento del aviso sea anterior a la creación del recordatorio.
- **CA-3.3:** Cada ocurrencia se avisa una sola vez: la base guarda `(recordatorio, fecha de la ocurrencia)` como único. Si el envío falla, no se guarda y la ejecución siguiente lo reintenta.
- **CA-3.4:** El correo deberá decir el título, la fecha y la hora de la ocurrencia, cuánto falta y las notas.
- **CA-3.5:** La respuesta deberá ser `{ result: "sent" | "skipped" | "failed", items }`, sin títulos ni notas; 502 si algún envío falló.
- **CA-3.6:** El flujo programado deberá llamar a este endpoint cada hora, aunque el resumen diario falle.

### RF-4 — En "Hoy" (HU-5)

- **CA-4.1:** "Hoy" deberá mostrar el mes actual en pequeño, con un punto en los días con recordatorios y el día de hoy resaltado.
- **CA-4.2:** Debajo, los recordatorios de los próximos 7 días (incluido hoy), con día y hora; muestra hasta 6 y "y N más en el calendario". Si no hay, "Nada en los próximos 7 días".
- **CA-4.3:** Tocar un día del mes pequeño deberá abrir "Calendario" en ese día.

## 7. Alcance técnico

- Backend: modelos `CalendarReminder` y `CalendarAlertLog`, migración `AddCalendar`, `CalendarRules` (validación y ocurrencias, puras), `CalendarService`, `CalendarAlertService`, `CalendarController` (`/api/calendar/reminders`: GET, POST, PUT `{id}`, DELETE `{id}`) y la acción `Calendar` en `RemindersController`.
- Frontend: `src/logic/calendar.js` (cuadrícula, ocurrencias, próximos, etiquetas; puras), `src/api/calendarApi.js`, `src/hooks/useCalendar.js`, `src/pages/CalendarPage.jsx` y el bloque del mes en "Hoy".
- Workflow `daily-reminder.yml`: un segundo paso que llama a `/api/reminders/calendar`.

## 8. Fuera de alcance

- Sincronizar con otros calendarios o con Recordatorios del iPhone.
- Eventos de varios días, invitados o zonas horarias por recordatorio.
- Repeticiones personalizadas ("cada 2 semanas", "el primer lunes").

## 9. Decisiones

- **Un correo por ocurrencia**, no uno agrupado: cada aviso llega cuando toca y su clave de idempotencia es `calendar-{id}-{fecha}`.
- **Ventana de 24 horas:** si el flujo no corre durante unas horas, los avisos atrasados se envían en la siguiente ejecución; pasado un día se descartan.
- **Editar un recordatorio no reenvía** las ocurrencias ya avisadas.

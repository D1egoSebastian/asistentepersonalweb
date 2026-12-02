import ErrorBanner from "../components/ErrorBanner.jsx";
import ReminderForm from "../components/ReminderForm.jsx";
import { useCalendarView } from "../hooks/useCalendarView.js";
import {
  WEEKDAY_HEADERS,
  longDate,
  monthGrid,
  monthTitle,
  noticeLabel,
  remindersOn,
  repeatLabel,
} from "../logic/calendar.js";

const VISIBLE_PER_DAY = 3;

// The month grid and the selected day (spec 007, RF-1 and RF-2). Data comes from useReminders,
// the view state from useCalendarView (constitution, principle 3).
export default function CalendarPage({ today, calendar, initialDate }) {
  const view = useCalendarView(today, initialDate);
  const { year, month } = view.month;
  const dayItems = remindersOn(calendar.reminders, view.selected);
  const editingReminder = calendar.reminders.find((reminder) => reminder.id === view.editing);

  async function handleSave(values) {
    if (await calendar.save(values, editingReminder?.id)) {
      view.closeForm();
    }
  }

  async function handleDelete() {
    if (await calendar.remove(editingReminder.id)) {
      view.closeForm();
    }
  }

  return (
    <div className="calendar">
      <section className="calendar-month" aria-labelledby="calendar-title">
        <header className="calendar-month__header">
          <h1 id="calendar-title">{monthTitle(year, month)}</h1>
          <div className="calendar-month__nav">
            <button type="button" onClick={view.previous} aria-label="Mes anterior">
              ‹
            </button>
            <button type="button" onClick={view.goToday}>
              Hoy
            </button>
            <button type="button" onClick={view.next} aria-label="Mes siguiente">
              ›
            </button>
          </div>
        </header>

        <div className="calendar-grid">
          {WEEKDAY_HEADERS.map((name) => (
            <span key={name} className="calendar-grid__weekday" aria-hidden="true">
              {name}
            </span>
          ))}
          {monthGrid(year, month)
            .flat()
            .map((cell) => {
              const items = remindersOn(calendar.reminders, cell.date);
              return (
                <button
                  key={cell.date}
                  type="button"
                  className="calendar-day"
                  data-out={!cell.inMonth || undefined}
                  data-today={cell.date === today || undefined}
                  aria-pressed={cell.date === view.selected}
                  aria-label={`${longDate(cell.date)}, ${items.length} recordatorios`}
                  onClick={() => view.selectDate(cell.date)}
                >
                  <span className="calendar-day__number">{cell.day}</span>
                  {items.slice(0, VISIBLE_PER_DAY).map((item) => (
                    <span key={item.id} className="calendar-day__chip">
                      <b>{item.time}</b> {item.title}
                    </span>
                  ))}
                  {items.length > VISIBLE_PER_DAY && (
                    <span className="calendar-day__more">+{items.length - VISIBLE_PER_DAY} más</span>
                  )}
                  {items.length > 0 && <i className="calendar-day__dot" aria-hidden="true" />}
                </button>
              );
            })}
        </div>
      </section>

      <aside className="calendar-panel" aria-label="Día seleccionado">
        <h2>{longDate(view.selected)}</h2>
        <ErrorBanner message={calendar.error} />

        {dayItems.length === 0 ? (
          <p className="calendar-panel__empty">Sin recordatorios este día.</p>
        ) : (
          <ul className="calendar-panel__list">
            {dayItems.map((item) => (
              <li key={item.id}>
                <button type="button" onClick={() => view.startEdit(item.id)}>
                  <b>{item.time}</b>
                  <span>{item.title}</span>
                  <small>
                    {repeatLabel(item.repeat)} · {noticeLabel(item.noticeMinutes)}
                  </small>
                </button>
              </li>
            ))}
          </ul>
        )}

        {view.editing === null ? (
          <button type="button" className="calendar-panel__new" onClick={view.startNew}>
            Nuevo recordatorio
          </button>
        ) : (
          <ReminderForm
            key={`${view.editing}-${view.selected}`}
            reminder={editingReminder}
            date={view.selected}
            onSave={handleSave}
            onDelete={handleDelete}
            onCancel={view.closeForm}
          />
        )}
      </aside>
    </div>
  );
}

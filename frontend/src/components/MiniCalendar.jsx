import { WEEKDAY_HEADERS, monthGrid, monthTitle, occursOn } from "../logic/calendar.js";

// The month in small, for "Hoy" (spec 007, CA-4.1): a dot on days with reminders; a day opens the calendar.
export default function MiniCalendar({ today, reminders, onOpenDay }) {
  const [year, month] = today.split("-").map(Number);

  return (
    <div className="mini-calendar">
      <p className="mini-calendar__title">{monthTitle(year, month)}</p>
      <div className="mini-calendar__grid" role="grid" aria-label={monthTitle(year, month)}>
        {WEEKDAY_HEADERS.map((name) => (
          <span key={name} className="mini-calendar__weekday" aria-hidden="true">
            {name}
          </span>
        ))}
        {monthGrid(year, month)
          .flat()
          .map((cell) => {
            const busy = reminders.some((reminder) => occursOn(reminder, cell.date));
            return (
              <button
                key={cell.date}
                type="button"
                className="mini-calendar__day"
                data-out={!cell.inMonth || undefined}
                data-today={cell.date === today || undefined}
                aria-label={`${cell.day}${busy ? ", con recordatorios" : ""}`}
                onClick={() => onOpenDay(cell.date)}
              >
                {cell.day}
                {busy && <i aria-hidden="true" />}
              </button>
            );
          })}
      </div>
    </div>
  );
}

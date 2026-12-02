import { useState } from "react";
import { useHoy } from "../hooks/useHoy.js";
import { useReminders } from "../hooks/useReminders.js";
import { remindersOn } from "../logic/calendar.js";
import CalendarPage from "../pages/CalendarPage.jsx";
import HabitsPage from "../pages/HabitsPage.jsx";
import HoyPage from "../pages/HoyPage.jsx";
import IdeasPage from "../pages/IdeasPage.jsx";
import MetricsPage from "../pages/MetricsPage.jsx";

const DESTINATIONS = [
  { id: "hoy", label: "Hoy" },
  { id: "habits", label: "Hábitos" },
  { id: "ideas", label: "Ideas" },
  { id: "calendar", label: "Calendario" },
  { id: "metrics", label: "Métricas" },
];

// The signed-in shell: the side rail (a bottom bar on narrow screens) and the open screen (spec 006, RF-1; spec 007).
// It loads data only after sign-in, so the sign-in screens never call the API.
export default function AppShell({ onLogout }) {
  const [tab, setTab] = useState("hoy");
  const [calendarDate, setCalendarDate] = useState(null);
  const hoy = useHoy();
  const calendar = useReminders();

  // Opening "Hoy" reloads its data, because the other screens may have changed habits or ideas.
  function openTab(id) {
    setTab(id);
    setCalendarDate(null);
    if (id === "hoy") {
      hoy.reload();
    }
  }

  // A day of the small calendar in "Hoy" opens the calendar on that day (spec 007, CA-4.3).
  function openCalendarOn(date) {
    setCalendarDate(date);
    setTab("calendar");
  }

  // Counts shown next to each destination. "Métricas" shows none in this version (spec 006, section 9).
  const counts = {
    hoy: hoy.ready ? `${hoy.progress.done}/${hoy.progress.total}` : "",
    habits: hoy.ready ? String(hoy.items.length) : "",
    ideas: hoy.ready ? String(hoy.ideaCount) : "",
    calendar: hoy.ready ? String(remindersOn(calendar.reminders, hoy.today).length) : "",
    metrics: "",
  };

  return (
    <div className="shell">
      <aside className="rail">
        <p className="rail-brand">Asistente</p>
        <nav className="rail-nav" aria-label="Secciones">
          {DESTINATIONS.map((destination) => (
            <button
              key={destination.id}
              type="button"
              className="rail-link"
              aria-current={tab === destination.id ? "page" : undefined}
              onClick={() => openTab(destination.id)}
            >
              <span>{destination.label}</span>
              {counts[destination.id] !== "" && <span className="rail-count">{counts[destination.id]}</span>}
            </button>
          ))}
        </nav>
        <button type="button" className="rail-logout" onClick={onLogout}>
          Salir
        </button>
        <p className="rail-footnote">Resumen por correo: 08:00</p>
      </aside>

      <div className="shell-content">
        {tab === "hoy" && <HoyPage hoy={hoy} reminders={calendar.reminders} onOpenCalendar={openCalendarOn} />}
        {tab === "habits" && <HabitsPage />}
        {tab === "ideas" && <IdeasPage />}
        {tab === "calendar" &&
          (hoy.ready ? (
            <CalendarPage key={calendarDate} today={hoy.today} calendar={calendar} initialDate={calendarDate} />
          ) : (
            <p className="hoy-loading">Cargando…</p>
          ))}
        {tab === "metrics" && <MetricsPage />}
      </div>
    </div>
  );
}

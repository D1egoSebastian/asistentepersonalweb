import { addDays, daysBetween } from "./dates.js";

// Pure rules of the calendar screen (spec 007). Dates are "YYYY-MM-DD" in the owner's zone; times are "HH:mm".

const MONTHS = [
  "enero", "febrero", "marzo", "abril", "mayo", "junio",
  "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre",
];
const SHORT_WEEKDAYS = ["dom", "lun", "mar", "mié", "jue", "vie", "sáb"];
const UPCOMING_DAYS = 7;

export const WEEKDAY_HEADERS = ["L", "M", "X", "J", "V", "S", "D"];

export const REPEAT_OPTIONS = [
  { value: "None", label: "No se repite" },
  { value: "Daily", label: "Cada día" },
  { value: "Weekly", label: "Cada semana" },
  { value: "Monthly", label: "Cada mes" },
];

export const NOTICE_OPTIONS = [
  { value: 0, label: "A la hora" },
  { value: 60, label: "1 hora antes" },
  { value: 1440, label: "1 día antes" },
  { value: 10080, label: "1 semana antes" },
];

const pad = (number) => String(number).padStart(2, "0");
const parts = (date) => date.split("-").map(Number);
const weekday = (date) => {
  const [year, month, day] = parts(date);
  return new Date(Date.UTC(year, month - 1, day)).getUTCDay(); // 0 = Sunday
};
const daysInMonth = (year, month) => new Date(Date.UTC(year, month, 0)).getUTCDate();

export const toDate = (year, month, day) => `${year}-${pad(month)}-${pad(day)}`;

// The weeks of a month, Monday to Sunday, with the days of the neighbouring months to fill them.
export function monthGrid(year, month) {
  const first = toDate(year, month, 1);
  let cursor = addDays(first, -((weekday(first) + 6) % 7));
  const last = toDate(year, month, daysInMonth(year, month));
  const weeks = [];
  while (cursor <= last) {
    const week = [];
    for (let i = 0; i < 7; i += 1) {
      const [cursorYear, cursorMonth, day] = parts(cursor);
      week.push({ date: cursor, day, inMonth: cursorYear === year && cursorMonth === month });
      cursor = addDays(cursor, 1);
    }
    weeks.push(week);
  }
  return weeks;
}

// Same rule as the backend (CalendarRules.OccursOn).
export function occursOn(reminder, date) {
  if (date < reminder.date) {
    return false;
  }
  const [year, month, day] = parts(date);
  switch (reminder.repeat) {
    case "Daily":
      return true;
    case "Weekly":
      return daysBetween(reminder.date, date) % 7 === 0;
    case "Monthly":
      return day === Math.min(parts(reminder.date)[2], daysInMonth(year, month));
    default:
      return date === reminder.date;
  }
}

const byTime = (a, b) => a.time.localeCompare(b.time) || a.id - b.id;

export function remindersOn(reminders, date) {
  return reminders.filter((reminder) => occursOn(reminder, date)).sort(byTime);
}

// The occurrences of the next 7 days, today included, by date and time.
export function upcoming(reminders, today) {
  const items = [];
  for (let offset = 0; offset < UPCOMING_DAYS; offset += 1) {
    const date = addDays(today, offset);
    remindersOn(reminders, date).forEach((reminder) => items.push({ date, reminder }));
  }
  return items;
}

export const monthTitle = (year, month) => `${MONTHS[month - 1]} ${year}`;

export function dayLabel(date, today) {
  const offset = daysBetween(today, date);
  if (offset === 0) return "Hoy";
  if (offset === 1) return "Mañana";
  return `${SHORT_WEEKDAYS[weekday(date)]} ${parts(date)[2]}`;
}

// The long date of the side panel: "miércoles 2 de diciembre".
export function longDate(date) {
  const [, month, day] = parts(date);
  const names = ["domingo", "lunes", "martes", "miércoles", "jueves", "viernes", "sábado"];
  return `${names[weekday(date)]} ${day} de ${MONTHS[month - 1]}`;
}

export const repeatLabel = (value) => REPEAT_OPTIONS.find((option) => option.value === value)?.label ?? "";

export const noticeLabel = (value) => NOTICE_OPTIONS.find((option) => option.value === value)?.label ?? "";

export function shiftMonth({ year, month }, delta) {
  const index = year * 12 + (month - 1) + delta;
  return { year: Math.floor(index / 12), month: (index % 12) + 1 };
}

export function monthOf(date) {
  const [year, month] = parts(date);
  return { year, month };
}

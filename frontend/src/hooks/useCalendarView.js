import { useState } from "react";
import { monthOf, shiftMonth } from "../logic/calendar.js";

// What the calendar screen shows: the month, the selected day and the reminder being edited.
// "new" means the form creates a reminder on the selected day; null hides the form.
export function useCalendarView(today, initialDate) {
  const start = initialDate ?? today;
  const [month, setMonth] = useState(monthOf(start));
  const [selected, setSelected] = useState(start);
  const [editing, setEditing] = useState(null);

  function selectDate(date) {
    setSelected(date);
    setMonth(monthOf(date));
    setEditing(null);
  }

  return {
    month,
    selected,
    editing,
    selectDate,
    previous: () => setMonth((current) => shiftMonth(current, -1)),
    next: () => setMonth((current) => shiftMonth(current, 1)),
    goToday: () => selectDate(today),
    startNew: () => setEditing("new"),
    startEdit: (id) => setEditing(id),
    closeForm: () => setEditing(null),
  };
}

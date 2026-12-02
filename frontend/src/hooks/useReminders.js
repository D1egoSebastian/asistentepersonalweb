import { useCallback, useEffect, useState } from "react";
import { createReminder, deleteReminder, listReminders, updateReminder } from "../api/calendarApi.js";

const DELETE_CONFIRMATION = "Se borrará el recordatorio y no volverá a avisarte. ¿Eliminar?";

// The owner's calendar reminders. The shell runs it, so "Hoy", the calendar and the side rail share one list.
export function useReminders() {
  const [reminders, setReminders] = useState([]);
  const [error, setError] = useState(null);

  const reload = useCallback(async () => {
    try {
      setReminders(await listReminders());
      setError(null);
    } catch (failure) {
      setError(failure.message);
    }
  }, []);

  useEffect(() => {
    reload();
  }, [reload]);

  // Creates or edits. Returns true when the server accepted it, so the form can close.
  async function save(values, id) {
    try {
      await (id ? updateReminder(id, values) : createReminder(values));
    } catch (failure) {
      setError(failure.message);
      return false;
    }
    await reload();
    return true;
  }

  async function remove(id) {
    if (!window.confirm(DELETE_CONFIRMATION)) {
      return false;
    }
    try {
      await deleteReminder(id);
    } catch (failure) {
      setError(failure.message);
    }
    await reload();
    return true;
  }

  return { reminders, error, reload, save, remove, clearError: () => setError(null) };
}

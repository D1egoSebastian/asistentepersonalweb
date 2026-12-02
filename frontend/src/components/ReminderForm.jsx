import { useState } from "react";
import { NOTICE_OPTIONS, REPEAT_OPTIONS } from "../logic/calendar.js";

const EMPTY = { title: "", notes: "", time: "09:00", repeat: "None", noticeMinutes: 0 };

// Creates or edits one reminder (spec 007, RF-2). The parent decides what happens on save and delete.
export default function ReminderForm({ reminder, date, onSave, onDelete, onCancel }) {
  const [values, setValues] = useState(
    reminder ? { ...reminder, notes: reminder.notes ?? "" } : { ...EMPTY, date },
  );
  const set = (field) => (event) => setValues((current) => ({ ...current, [field]: event.target.value }));

  async function handleSubmit(event) {
    event.preventDefault();
    await onSave({
      title: values.title,
      notes: values.notes.trim() === "" ? null : values.notes,
      date: values.date,
      time: values.time,
      repeat: values.repeat,
      noticeMinutes: Number(values.noticeMinutes),
    });
  }

  return (
    <form className="reminder-form" onSubmit={handleSubmit}>
      <h3>{reminder ? "Editar recordatorio" : "Nuevo recordatorio"}</h3>
      <label>
        Título
        <input value={values.title} onChange={set("title")} maxLength={120} required autoFocus />
      </label>
      <div className="reminder-form__row">
        <label>
          Fecha
          <input type="date" value={values.date} onChange={set("date")} required />
        </label>
        <label>
          Hora
          <input type="time" value={values.time} onChange={set("time")} required />
        </label>
      </div>
      <div className="reminder-form__row">
        <label>
          Repetir
          <select value={values.repeat} onChange={set("repeat")}>
            {REPEAT_OPTIONS.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </label>
        <label>
          Avisarme
          <select value={values.noticeMinutes} onChange={set("noticeMinutes")}>
            {NOTICE_OPTIONS.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>
        </label>
      </div>
      <label>
        Notas
        <textarea value={values.notes} onChange={set("notes")} maxLength={1000} placeholder="Opcional" />
      </label>
      <div className="reminder-form__actions">
        <button type="submit" className="reminder-form__save">
          {reminder ? "Guardar cambios" : "Crear recordatorio"}
        </button>
        <button type="button" onClick={onCancel}>
          Cancelar
        </button>
        {reminder && (
          <button type="button" className="reminder-form__delete" onClick={onDelete}>
            Eliminar
          </button>
        )}
      </div>
    </form>
  );
}

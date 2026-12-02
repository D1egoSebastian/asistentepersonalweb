import { request } from "./http.js";

// Calls to the calendar API (spec 007). Paths are relative: in development, Vite forwards /api to the ASP.NET Core server.
const BASE_PATH = "/api/calendar/reminders";

export const listReminders = () => request("GET", BASE_PATH);

export const createReminder = (data) => request("POST", BASE_PATH, data);

export const updateReminder = (id, data) => request("PUT", `${BASE_PATH}/${id}`, data);

export const deleteReminder = (id) => request("DELETE", `${BASE_PATH}/${id}`);

import { describe, it } from "node:test";
import assert from "node:assert/strict";
import {
  dayLabel,
  monthGrid,
  monthTitle,
  noticeLabel,
  occursOn,
  remindersOn,
  repeatLabel,
  shiftMonth,
  upcoming,
} from "./calendar.js";

// 2026-12-02 is a Wednesday.
const TODAY = "2026-12-02";

const reminder = (id, date, time = "09:00", repeat = "None", noticeMinutes = 0) => ({
  id,
  title: `Recordatorio ${id}`,
  notes: null,
  date,
  time,
  repeat,
  noticeMinutes,
});

describe("monthGrid", () => {
  it("starts on Monday and fills the weeks with the neighbouring months", () => {
    const weeks = monthGrid(2026, 12);

    assert.equal(weeks.length, 5);
    assert.deepEqual(weeks[0][0], { date: "2026-11-30", day: 30, inMonth: false });
    assert.deepEqual(weeks[0][1], { date: "2026-12-01", day: 1, inMonth: true });
    assert.deepEqual(weeks[4][6], { date: "2027-01-03", day: 3, inMonth: false });
    assert.ok(weeks.every((week) => week.length === 7));
  });

  it("uses six weeks when the month needs them", () => {
    // August 2026 starts on a Saturday and has 31 days.
    assert.equal(monthGrid(2026, 8).length, 6);
  });
});

describe("occursOn", () => {
  it("follows the repeat rule", () => {
    assert.equal(occursOn(reminder(1, TODAY), TODAY), true);
    assert.equal(occursOn(reminder(1, TODAY), "2026-12-03"), false);
    assert.equal(occursOn(reminder(1, TODAY, "09:00", "Daily"), "2026-11-30"), false);
    assert.equal(occursOn(reminder(1, TODAY, "09:00", "Daily"), "2027-01-15"), true);
    assert.equal(occursOn(reminder(1, TODAY, "09:00", "Weekly"), "2026-12-16"), true);
    assert.equal(occursOn(reminder(1, TODAY, "09:00", "Weekly"), "2026-12-15"), false);
  });

  it("puts a monthly reminder on the 31st on the last day of shorter months", () => {
    const monthly = reminder(1, "2026-12-31", "09:00", "Monthly");

    assert.equal(occursOn(monthly, "2027-02-28"), true);
    assert.equal(occursOn(monthly, "2027-03-31"), true);
    assert.equal(occursOn(monthly, "2027-03-30"), false);
  });
});

describe("remindersOn", () => {
  it("returns the reminders of a day sorted by time", () => {
    const list = [reminder(1, TODAY, "18:00"), reminder(2, "2026-12-01", "07:00", "Daily"), reminder(3, "2026-12-05")];

    assert.deepEqual(remindersOn(list, TODAY).map((item) => item.id), [2, 1]);
  });
});

describe("upcoming", () => {
  it("lists the occurrences of the next 7 days, today included, in order", () => {
    const list = [reminder(1, "2026-12-08", "08:00"), reminder(2, TODAY, "20:00", "Weekly"), reminder(3, "2026-12-09")];

    assert.deepEqual(
      upcoming(list, TODAY).map(({ date, reminder: item }) => [date, item.id]),
      [
        [TODAY, 2],
        ["2026-12-08", 1],
      ],
    );
  });
});

describe("labels", () => {
  it("names the month, the days and the options in Spanish", () => {
    assert.equal(monthTitle(2026, 12), "diciembre 2026");
    assert.equal(dayLabel(TODAY, TODAY), "Hoy");
    assert.equal(dayLabel("2026-12-03", TODAY), "Mañana");
    assert.equal(dayLabel("2026-12-07", TODAY), "lun 7");
    assert.equal(repeatLabel("Weekly"), "Cada semana");
    assert.equal(noticeLabel(1440), "1 día antes");
  });
});

describe("shiftMonth", () => {
  it("moves across years", () => {
    assert.deepEqual(shiftMonth({ year: 2026, month: 12 }, 1), { year: 2027, month: 1 });
    assert.deepEqual(shiftMonth({ year: 2026, month: 1 }, -1), { year: 2025, month: 12 });
  });
});

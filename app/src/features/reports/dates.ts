/** ISO yyyy-mm-dd for a local date (avoids UTC off-by-one from toISOString). */
export function toDateInput(value: Date): string {
  const year = value.getFullYear();
  const month = `${value.getMonth() + 1}`.padStart(2, '0');
  const day = `${value.getDate()}`.padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function todayInput(): string {
  return toDateInput(new Date());
}

export function startOfYearInput(): string {
  return `${new Date().getFullYear()}-01-01`;
}

export function daysAgoInput(days: number): string {
  const value = new Date();
  value.setDate(value.getDate() - days);
  return toDateInput(value);
}

export function startOfMonthInput(): string {
  const value = new Date();
  value.setDate(1);
  return toDateInput(value);
}

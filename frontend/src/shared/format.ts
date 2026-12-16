import type {
  DeliveryRouteStatus,
  OrderStatus,
  UserRole,
} from "../api/contracts";
export const labels: Record<
  OrderStatus | DeliveryRouteStatus | UserRole | string,
  string
> = {
  Pending: "Ожидает",
  Assigned: "Распределён",
  InDelivery: "На доставке",
  Delivered: "Доставлен",
  Cancelled: "Отменён",
  Planned: "Запланирован",
  InProgress: "В пути",
  Completed: "Завершён",
  Administrator: "Администратор",
  Logistician: "Логист",
  Driver: "Водитель",
  Active: "Активен",
  Inactive: "Отключён",
  Available: "Свободен",
  Busy: "На маршруте",
};
export const person = (p: { firstName: string; lastName: string }) =>
  p.firstName + " " + p.lastName;
const num = new Intl.NumberFormat("ru-RU", { maximumFractionDigits: 3 });
export const kg = (v: number) => num.format(v) + " кг";
export const km = (meters: number) =>
  num.format(Math.round(meters / 10) / 100) + " км";
export const dt = (v: string | null) =>
  v
    ? new Date(v).toLocaleString("ru-RU", {
        day: "2-digit",
        month: "short",
        year: "numeric",
        hour: "2-digit",
        minute: "2-digit",
      })
    : "—";
export const duration = (seconds: number) => {
  const m = Math.round(seconds / 60);
  return (m >= 60 ? Math.floor(m / 60) + " ч " : "") + (m % 60) + " мин";
};
export function localInput(value: string | Date) {
  const date = new Date(value);
  return new Date(date.getTime() - date.getTimezoneOffset() * 60000)
    .toISOString()
    .slice(0, 16);
}
export const activeRoute = (r: { status: DeliveryRouteStatus }) =>
  r.status === "Planned" || r.status === "InProgress";
export const refId = (n: number) => String(n).padStart(4, "0");

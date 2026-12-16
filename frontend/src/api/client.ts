import type * as C from "./contracts";
import { QueryClient, useQuery } from "@tanstack/react-query";
export const cache = new QueryClient({
  defaultOptions: {
    queries: { retry: false, staleTime: 30000 },
    mutations: { retry: false },
  },
});
const key = "routeflow.session";
export function session(): C.AccessTokenDto | null {
  try {
    const s = JSON.parse(sessionStorage.getItem(key) || "null");
    return s &&
      typeof s.accessToken === "string" &&
      Date.parse(s.expiresAt) > Date.now()
      ? s
      : null;
  } catch {
    return null;
  }
}
export function setSession(s: C.AccessTokenDto | null) {
  if (s) sessionStorage.setItem(key, JSON.stringify(s));
  else sessionStorage.removeItem(key);
  cache.clear();
  window.dispatchEvent(new Event("sessionchange"));
}
const messages: Record<number, string> = {
  400: "Проверьте значения полей.",
  401: "Требуется повторный вход.",
  403: "Недостаточно прав для этого действия.",
  404: "Запись не найдена.",
  409: "Данные изменились. Обновите страницу и повторите действие.",
  502: "Сервис маршрутизации или геокодирования вернул ошибку.",
  503: "Сервис временно недоступен.",
  504: "Сервис не ответил вовремя.",
};
const reasons: Record<string, string> = {
  "Geocoding is disabled. Supply manual coordinates.":
    "Геокодирование отключено. Укажите координаты вручную или выберите точку на карте.",
  "Address was not found. Supply manual coordinates.":
    "Адрес не найден. Укажите координаты.",
  "Address is ambiguous. Supply manual coordinates.":
    "Найдено несколько адресов. Укажите точку на карте.",
  "Request a new preview before approval.":
    "План изменился. Выполните расчёт ещё раз.",
  "The license plate is already in use.":
    "Автомобиль с таким госномером уже существует.",
  "A user with this email already exists.":
    "Этот адрес электронной почты уже используется.",
  "The account already exists or was concurrently changed.":
    "Учётная запись уже существует или была изменена.",
  "No waypoint snapshot exists for this historical route.":
    "Координаты этого архивного маршрута не сохранены.",
  "At least one active administrator is required.":
    "Должен остаться хотя бы один активный администратор.",
  "A selected vehicle or driver has an active route.":
    "Автомобиль или водитель уже назначен на рейс.",
  "Selected orders, vehicles or drivers are no longer available.":
    "Выбранные заказы или ресурсы больше недоступны.",
  "Warehouse coordinates cannot change while routes are active.":
    "Перенос склада доступен после завершения активных рейсов.",
  "OSRM returned an invalid or unreachable road segment.":
    "Сервис маршрутизации не смог проложить дорогу между точками.",
};
export class ApiError extends Error {
  constructor(
    public status: number,
    message: string,
    public fields: Record<string, string[]> = {},
  ) {
    super(message);
  }
}
const base = (import.meta.env.VITE_API_BASE_URL || "/api").replace(/\/$/, "");
async function request<T>(
  path: string,
  method = "GET",
  body?: unknown,
): Promise<T> {
  const token = session()?.accessToken;
  let response: Response;
  try {
    response = await fetch(base + "/" + path, {
      method,
      signal: AbortSignal.timeout(90000),
      headers: {
        ...(body === undefined ? {} : { "Content-Type": "application/json" }),
        ...(token ? { Authorization: "Bearer " + token } : {}),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch (e) {
    throw new ApiError(
      0,
      e instanceof DOMException && e.name === "TimeoutError"
        ? "Время ожидания истекло. Проверьте состояние операции."
        : "Не удалось связаться с сервером. Проверьте подключение.",
    );
  }
  if (!response.ok) {
    const p = await response.json().catch(() => ({}));
    if (
      response.status === 401 &&
      path !== "auth/login" &&
      session()?.accessToken === token
    )
      setSession(null);
    throw new ApiError(
      response.status,
      path === "auth/login" && response.status === 401
        ? "Неверная почта или пароль."
        : reasons[p.title] ||
            messages[response.status] ||
            "Внутренняя ошибка сервера.",
      p.errors,
    );
  }
  if (response.status === 204) return undefined as T;
  return response.json();
}
function resource<T, D, U = D>(name: string) {
  return {
    list: () => request<T[]>(name),
    get: (id: string | number) => request<T>(name + "/" + id),
    create: (body: D) => request<T>(name, "POST", body),
    update: (id: string | number, body: U) =>
      request<void>(name + "/" + id, "PUT", body),
  };
}
function active(name: string, id: string | number, value: boolean) {
  return request<void>(
    name + "/" + id + "/" + (value ? "activate" : "deactivate"),
    "POST",
  );
}
const routeAction = (id: number, action: string) =>
  request<void>("delivery-routes/" + id + "/" + action, "POST");
export const api = {
  login: (body: C.LoginRequest) =>
    request<C.AccessTokenDto>("auth/login", "POST", body),
  me: () => request<C.UserDto>("auth/me"),
  users: {
    ...resource<C.UserDto, C.CreateUserRequest, C.UpdateUserRequest>("users"),
    active: (id: string, value: boolean) => active("users", id, value),
  },
  drivers: () => request<C.DriverDto[]>("users/active-drivers"),
  orders: {
    ...resource<C.OrderDto, C.CreateOrderCommand>("orders"),
    cancel: (id: number) => request<void>("orders/" + id + "/cancel", "POST"),
  },
  vehicles: {
    ...resource<C.VehicleDto, C.CreateVehicleCommand>("vehicles"),
    active: (id: number, value: boolean) => active("vehicles", id, value),
  },
  warehouse: {
    get: async () => {
      try {
        return await request<C.WarehouseDto>("warehouses");
      } catch (e) {
        if (e instanceof ApiError && e.status === 404) return null;
        throw e;
      }
    },
    create: (body: C.CreateWarehouseCommand) =>
      request<C.WarehouseDto>("warehouses", "POST", body),
    update: (body: C.UpdateWarehouseCommand) =>
      request<void>("warehouses", "PUT", body),
  },
  preview: (body: C.OptimizeCommand) =>
    request<C.PreviewResponse>("optimization/preview", "POST", body),
  geometry: (body: C.Coordinate[]) =>
    request<C.RouteGeometry>("optimization/geometry", "POST", body),
  approve: (body: C.ApproveRequest) =>
    request<number[]>("optimization/approve", "POST", body),
  routes: {
    list: () => request<C.DeliveryRouteDto[]>("delivery-routes"),
    mine: () => request<C.DeliveryRouteDto[]>("delivery-routes/mine"),
    get: (id: number) => request<C.DeliveryRouteDto>("delivery-routes/" + id),
    geometry: (id: number) =>
      request<C.RouteGeometry>("delivery-routes/" + id + "/geometry"),
    start: (id: number) => routeAction(id, "start"),
    complete: (id: number) => routeAction(id, "complete"),
    stop: (id: number, stop: number) =>
      routeAction(id, "stops/" + stop + "/complete"),
    cancel: (id: number) => routeAction(id, "cancel"),
  },
};
export function useData<T>(
  key: readonly unknown[],
  load: () => Promise<T>,
  enabled = true,
) {
  return useQuery({ queryKey: key, queryFn: load, enabled });
}

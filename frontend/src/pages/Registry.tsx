import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { Plus, Pencil, ArrowLeft } from "lucide-react";
import { api, useData } from "../api/client";
import type { UserDto } from "../api/contracts";
import {
  Badge,
  Confirm,
  Empty,
  Facts,
  Gate,
  Grid,
  PageTitle,
} from "../shared/ui";
import { activeRoute, dt, kg, labels, person, refId } from "../shared/format";
import {
  OrderEditor,
  UserEditor,
  VehicleEditor,
  WarehouseEditor,
} from "../features/Editors";
import { RouteMap } from "../shared/Map";
const add = (label: string, open: () => void) => (
  <button className="primary" onClick={open}>
    <Plus size={16} />
    {label}
  </button>
);
const edit = (open: () => void) => (
  <button onClick={open}>
    <Pencil size={15} />
    Редактировать
  </button>
);
export function Orders() {
  const q = useData(["orders"], api.orders.list),
    [form, set] = useState(false);
  return (
    <>
      <PageTitle
        title="Заказы"
        sub="Заявки на доставку и сроки выполнения"
        action={add("Новый заказ", () => set(true))}
      />
      <Gate queries={[q]}>
        <Grid
          rows={[...(q.data ?? [])].sort((a, b) => b.id - a.id)}
          placeholder="Номер, адрес или получатель"
          searchText={(r) =>
            [r.id, r.recipientName, r.address, r.recipientPhone].join(" ")
          }
          status={(r) => r.status}
          columns={[
            {
              title: "Заказ",
              value: (r) => r.id,
              cell: (r) => <Link to={"/orders/" + r.id}>№ {refId(r.id)}</Link>,
            },
            {
              title: "Получатель",
              value: (r) => r.recipientName,
              cell: (r) => (
                <>
                  <b>{r.recipientName}</b>
                  <small>{r.recipientPhone}</small>
                </>
              ),
            },
            {
              title: "Адрес доставки",
              value: (r) => r.address,
              cell: (r) => r.address,
            },
            { title: "Вес", value: (r) => r.weight, cell: (r) => kg(r.weight) },
            {
              title: "Доставить до",
              value: (r) => r.deadlineTime,
              cell: (r) => dt(r.deadlineTime),
            },
            { title: "Статус", cell: (r) => <Badge value={r.status} /> },
          ]}
        />
      </Gate>
      {form && <OrderEditor close={() => set(false)} />}
    </>
  );
}
export function OrderDetail() {
  const id = Number(useParams().id),
    q = useData(["order", id], () => api.orders.get(id)),
    r = q.data,
    [mode, set] = useState("");
  return (
    <>
      <Back to="/orders" label="Заказы" />
      <Gate queries={[q]}>
        {r && (
          <>
            <PageTitle
              title={"Заказ № " + refId(id)}
              sub={r.address}
              action={r.status === "Pending" && edit(() => set("edit"))}
            />
            <div className="detail-grid">
              <section className="panel pad">
                <h2>Параметры доставки</h2>
                <Facts
                  items={[
                    ["Статус", <Badge value={r.status} />],
                    ["Получатель", r.recipientName],
                    ["Телефон", r.recipientPhone],
                    ["Вес", kg(r.weight)],
                    ["Доставить до", dt(r.deadlineTime)],
                    ["Комментарий", r.comment],
                    ["Создан", dt(r.createdAt)],
                    ["Обновлён", dt(r.updatedAt)],
                  ]}
                />
                {r.status === "Pending" && (
                  <button className="danger" onClick={() => set("cancel")}>
                    Отменить заказ
                  </button>
                )}
              </section>
              <section className="panel">
                <div className="panel-head">
                  <h2>Точка доставки</h2>
                </div>
                <RouteMap
                  lines={[
                    {
                      key: "order",
                      title: "Заказ № " + refId(id),
                      stops: [{ ...r, key: "order", label: r.address }],
                    },
                  ]}
                />
              </section>
            </div>
            {mode === "edit" && <OrderEditor item={r} close={() => set("")} />}
            {mode === "cancel" && (
              <Confirm
                title="Отменить заказ?"
                description="Заказ больше не будет доступен для планирования."
                action="Отменить заказ"
                execute={() => api.orders.cancel(id)}
                close={() => set("")}
              />
            )}
          </>
        )}
      </Gate>
    </>
  );
}
export function Back({ to, label }: { to: string; label: string }) {
  return (
    <Link className="back" to={to}>
      <ArrowLeft size={15} />
      {label}
    </Link>
  );
}
export function Vehicles() {
  const q = useData(["vehicles"], api.vehicles.list),
    routes = useData(["routes"], api.routes.list),
    [form, set] = useState(false);
  const busy = (id: number) =>
    routes.data?.some((r) => r.vehicleId === id && activeRoute(r));
  return (
    <>
      <PageTitle
        title="Автомобили"
        sub="Грузоподъёмность и доступность автопарка"
        action={add("Новый автомобиль", () => set(true))}
      />
      <Gate queries={[q, routes]}>
        <Grid
          rows={q.data ?? []}
          placeholder="Название или госномер"
          searchText={(r) => r.name + " " + r.licensePlate}
          status={(r) =>
            !r.isActive ? "Inactive" : busy(r.id) ? "Busy" : "Available"
          }
          columns={[
            {
              title: "Автомобиль",
              value: (r) => r.name,
              cell: (r) => <Link to={"/vehicles/" + r.id}>{r.name}</Link>,
            },
            {
              title: "Госномер",
              value: (r) => r.licensePlate,
              cell: (r) => <span className="plate">{r.licensePlate}</span>,
            },
            {
              title: "Грузоподъёмность",
              value: (r) => r.maxWeight,
              cell: (r) => kg(r.maxWeight),
            },
            {
              title: "Доступность",
              cell: (r) => (
                <Badge
                  value={
                    !r.isActive ? "Inactive" : busy(r.id) ? "Busy" : "Available"
                  }
                />
              ),
            },
          ]}
        />
      </Gate>
      {form && <VehicleEditor close={() => set(false)} />}
    </>
  );
}
export function VehicleDetail() {
  const id = Number(useParams().id),
    q = useData(["vehicle", id], () => api.vehicles.get(id)),
    routes = useData(["routes"], api.routes.list),
    r = q.data,
    busy = routes.data?.find((v) => v.vehicleId === id && activeRoute(v)),
    [mode, set] = useState("");
  return (
    <>
      <Back to="/vehicles" label="Автомобили" />
      <Gate queries={[q, routes]}>
        {r && (
          <>
            <PageTitle
              title={r.name}
              sub={r.licensePlate}
              action={edit(() => set("edit"))}
            />
            <section className="panel pad narrow">
              <h2>Карточка автомобиля</h2>
              <Facts
                items={[
                  ["Госномер", r.licensePlate],
                  ["Грузоподъёмность", kg(r.maxWeight)],
                  [
                    "Доступность",
                    <Badge
                      value={
                        !r.isActive ? "Inactive" : busy ? "Busy" : "Available"
                      }
                    />,
                  ],
                  [
                    "Текущий рейс",
                    busy ? (
                      <Link to={"/routes/" + busy.id}>Маршрут № {busy.id}</Link>
                    ) : (
                      "—"
                    ),
                  ],
                  ["Обновлён", dt(r.updatedAt)],
                ]}
              />
              <button disabled={!!busy} onClick={() => set("active")}>
                {r.isActive ? "Деактивировать" : "Активировать"}
              </button>
            </section>
            {mode === "edit" && (
              <VehicleEditor
                item={r}
                minimum={busy?.totalWeight}
                close={() => set("")}
              />
            )}
            {mode === "active" && (
              <Confirm
                title="Изменить доступность?"
                description={r.name + " · " + r.licensePlate}
                action={r.isActive ? "Деактивировать" : "Активировать"}
                close={() => set("")}
                execute={() => api.vehicles.active(id, !r.isActive)}
              />
            )}
          </>
        )}
      </Gate>
    </>
  );
}
export function Users() {
  const q = useData(["users"], api.users.list),
    [form, set] = useState(false);
  return (
    <>
      <PageTitle
        title="Пользователи"
        sub="Учётные записи и права доступа"
        action={add("Новый пользователь", () => set(true))}
      />
      <Gate queries={[q]}>
        <Grid
          rows={q.data ?? []}
          placeholder="Имя, почта или роль"
          searchText={(r) => person(r) + " " + r.email + " " + labels[r.role]}
          status={(r) => (r.isActive ? "Active" : "Inactive")}
          columns={[
            {
              title: "Пользователь",
              value: person,
              cell: (r) => <Link to={"/users/" + r.id}>{person(r)}</Link>,
            },
            {
              title: "Электронная почта",
              value: (r) => r.email ?? "",
              cell: (r) => r.email,
            },
            {
              title: "Роль",
              value: (r) => labels[r.role],
              cell: (r) => labels[r.role],
            },
            {
              title: "Статус",
              cell: (r) => <Badge value={r.isActive ? "Active" : "Inactive"} />,
            },
          ]}
        />
      </Gate>
      {form && <UserEditor close={() => set(false)} />}
    </>
  );
}
export function UserDetail({ me }: { me: UserDto }) {
  const id = useParams().id!,
    q = useData(["user", id], () => api.users.get(id)),
    users = useData(["users"], api.users.list),
    routes = useData(["routes"], api.routes.list),
    r = q.data,
    [mode, set] = useState("");
  const busy = routes.data?.some((v) => v.driverId === id && activeRoute(v)),
    last =
      r?.role === "Administrator" &&
      r.isActive &&
      !users.data?.some(
        (u) => u.isActive && u.role === "Administrator" && u.id !== id,
      );
  return (
    <>
      <Back to="/users" label="Пользователи" />
      <Gate queries={[q, users, routes]}>
        {r && (
          <>
            <PageTitle
              title={person(r)}
              sub={labels[r.role]}
              action={edit(() => set("edit"))}
            />
            <section className="panel pad narrow">
              <h2>Учётная запись</h2>
              <Facts
                items={[
                  ["Почта", r.email],
                  ["Роль", labels[r.role]],
                  [
                    "Доступ",
                    <Badge value={r.isActive ? "Active" : "Inactive"} />,
                  ],
                  ["Создана", dt(r.createdAt)],
                  ["Обновлена", dt(r.updatedAt)],
                ]}
              />
              <button
                disabled={r.isActive && (!!busy || last || me.id === id)}
                onClick={() => set("active")}
              >
                {r.isActive ? "Деактивировать" : "Активировать"}
              </button>
            </section>
            {mode === "edit" && (
              <UserEditor
                item={r}
                lockRole={!!busy || last}
                close={() => set("")}
              />
            )}
            {mode === "active" && (
              <Confirm
                title="Изменить доступ?"
                description={person(r)}
                action={r.isActive ? "Деактивировать" : "Активировать"}
                close={() => set("")}
                execute={() => api.users.active(id, !r.isActive)}
              />
            )}
          </>
        )}
      </Gate>
    </>
  );
}
export function Drivers() {
  const q = useData(["drivers"], api.drivers),
    routes = useData(["routes"], api.routes.list);
  const assignment = (id: string) =>
    routes.data?.find((r) => r.driverId === id && activeRoute(r));
  return (
    <>
      <PageTitle title="Водители" sub="Активные водители и назначенные рейсы" />
      <Gate queries={[q, routes]}>
        <Grid
          rows={q.data ?? []}
          searchText={person}
          status={(r) => (assignment(r.id) ? "Busy" : "Available")}
          placeholder="Имя или фамилия"
          columns={[
            { title: "Водитель", value: person, cell: person },
            {
              title: "Доступность",
              cell: (r) => (
                <Badge value={assignment(r.id) ? "Busy" : "Available"} />
              ),
            },
            {
              title: "Назначение",
              cell: (r) => {
                const a = assignment(r.id);
                return a ? (
                  <Link to={"/routes/" + a.id}>Маршрут № {refId(a.id)}</Link>
                ) : (
                  "—"
                );
              },
            },
          ]}
        />
      </Gate>
    </>
  );
}
export function WarehousePage({ admin }: { admin: boolean }) {
  const q = useData(["warehouse"], api.warehouse.get),
    routes = useData(["routes"], api.routes.list),
    r = q.data,
    [form, set] = useState(false);
  return (
    <>
      <PageTitle
        title="Склад"
        sub="Отправление и возвращение автомобилей"
        action={
          admin &&
          q.isSuccess &&
          (r ? edit(() => set(true)) : add("Добавить склад", () => set(true)))
        }
      />
      <Gate queries={[q, routes]}>
        {r ? (
          <div className="detail-grid">
            <section className="panel pad">
              <h2>{r.name}</h2>
              <Facts
                items={[
                  ["Адрес", r.address],
                  ["Широта", r.latitude],
                  ["Долгота", r.longitude],
                  ["Обновлён", dt(r.updatedAt)],
                ]}
              />
            </section>
            <section className="panel">
              <div className="panel-head">
                <h2>Расположение склада</h2>
              </div>
              <RouteMap depot={r} />
            </section>
          </div>
        ) : (
          <section className="panel">
            <Empty>
              {admin
                ? "Добавьте склад, чтобы начать планирование."
                : "Попросите администратора добавить склад."}
            </Empty>
          </section>
        )}
      </Gate>
      {form && (
        <WarehouseEditor
          item={r ?? undefined}
          locked={!!routes.data?.some(activeRoute)}
          close={() => set(false)}
        />
      )}
    </>
  );
}

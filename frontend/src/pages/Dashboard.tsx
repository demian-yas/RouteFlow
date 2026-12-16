import { useState } from "react";
import { Link } from "react-router-dom";
import {
  ArrowRight,
  Boxes,
  CheckCheck,
  Clock3,
  MapPin,
  Route as RouteIcon,
  Truck,
} from "lucide-react";
import { api, useData } from "../api/client";
import { activeRoute, dt, kg, km, refId } from "../shared/format";
import { Badge, Empty, Gate, PageTitle } from "../shared/ui";
import { RouteMap } from "../shared/Map";
import { savedLine } from "./Routes";
export function Dashboard() {
  const orders = useData(["orders"], api.orders.list),
    routes = useData(["routes"], api.routes.list),
    cars = useData(["vehicles"], api.vehicles.list),
    wh = useData(["warehouse"], api.warehouse.get),
    [selected, set] = useState("");
  const all = orders.data ?? [],
    active = (routes.data ?? []).filter(activeRoute),
    pending = all.filter((o) => o.status === "Pending"),
    available =
      cars.data?.filter(
        (v) => v.isActive && !active.some((r) => r.vehicleId === v.id),
      ).length ?? 0;
  const stats = [
    { label: "Всего заказов", n: all.length, icon: Boxes },
    { label: "К распределению", n: pending.length, icon: Clock3 },
    { label: "Активные маршруты", n: active.length, icon: RouteIcon },
    {
      label: "Доставлено",
      n: all.filter((o) => o.status === "Delivered").length,
      icon: CheckCheck,
    },
  ];
  return (
    <>
      <PageTitle
        title="Обзор доставки"
        sub="Заказы, маршруты и загрузка автопарка"
        action={
          <Link className="button primary" to="/planning">
            <RouteIcon size={16} />
            Запланировать доставку
          </Link>
        }
      />
      <Gate queries={[orders, routes, cars, wh]}>
        <section className="stats panel">
          {stats.map(({ label, n, icon: Icon }) => (
            <div key={label}>
              <span>
                <Icon size={16} />
                {label}
              </span>
              <strong>{n}</strong>
            </div>
          ))}
        </section>
        <div className="dashboard-map panel">
          <section>
            <div className="panel-head">
              <h2>
                <MapPin size={17} />
                Карта доставки
              </h2>
            </div>
            <RouteMap
              depot={wh.data}
              lines={
                active.length
                  ? active.map(savedLine)
                  : pending.length
                    ? [
                        {
                          key: "pending",
                          title: "К распределению",
                          stops: pending.map((o) => ({
                            ...o,
                            key: String(o.id),
                            label: o.address,
                          })),
                        },
                      ]
                    : []
              }
              selected={selected}
              onSelect={set}
            />
          </section>
          <aside>
            <div className="panel-head">
              <h2>Активные маршруты</h2>
              <em>{active.length}</em>
            </div>
            {active.length ? (
              <div className="route-feed">
                {active.map((r) => (
                  <Link key={r.id} to={"/routes/" + r.id}>
                    <div>
                      <b>Рейс № {refId(r.id)}</b>
                      <Badge value={r.status} />
                    </div>
                    <small>
                      {cars.data?.find((v) => v.id === r.vehicleId)?.name} ·{" "}
                      {km(r.totalDistance)}
                    </small>
                    <small>Остановок: {r.stops.length}</small>
                  </Link>
                ))}
              </div>
            ) : (
              <Empty>Активных рейсов пока нет.</Empty>
            )}
            <div className="fleet-note">
              <Truck size={18} />
              <span>Свободные автомобили</span>
              <b>{available}</b>
            </div>
          </aside>
        </div>
        <section className="panel">
          <div className="panel-head">
            <h2>Последние заказы</h2>
            <Link to="/orders">
              Все заказы <ArrowRight size={14} />
            </Link>
          </div>
          {all.length ? (
            <div className="table-scroll">
              <table>
                <thead>
                  <tr>
                    {[
                      "Заказ",
                      "Получатель и адрес",
                      "Вес",
                      "Доставить до",
                      "Статус",
                    ].map((k) => (
                      <th key={k}>{k}</th>
                    ))}
                  </tr>
                </thead>
                <tbody>
                  {[...all]
                    .sort((a, b) => b.createdAt.localeCompare(a.createdAt))
                    .slice(0, 6)
                    .map((o) => (
                      <tr key={o.id}>
                        <td>
                          <Link to={"/orders/" + o.id}>№ {refId(o.id)}</Link>
                        </td>
                        <td>
                          <b>{o.recipientName}</b>
                          <small>{o.address}</small>
                        </td>
                        <td>{kg(o.weight)}</td>
                        <td>{dt(o.deadlineTime)}</td>
                        <td>
                          <Badge value={o.status} />
                        </td>
                      </tr>
                    ))}
                </tbody>
              </table>
            </div>
          ) : (
            <Empty>Добавьте первый заказ в разделе «Заказы».</Empty>
          )}
        </section>
      </Gate>
    </>
  );
}

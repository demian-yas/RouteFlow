import { useState } from "react";
import { Link } from "react-router-dom";
import {
  Check,
  CheckCheck,
  Clock3,
  ListChecks,
  MapPin,
  Route as RouteIcon,
  Truck,
} from "lucide-react";
import { api, ApiError, cache, useData } from "../api/client";
import type { OptimizeCommand, PreviewResponse } from "../api/contracts";
import {
  activeRoute,
  dt,
  duration,
  kg,
  km,
  localInput,
  person,
  refId,
} from "../shared/format";
import { Empty, ErrorBox, Gate, PageTitle, useAction } from "../shared/ui";
import { RouteMap, type Line } from "../shared/Map";
export function Planning() {
  const orders = useData(["orders"], api.orders.list),
    vehicles = useData(["vehicles"], api.vehicles.list),
    drivers = useData(["drivers"], api.drivers),
    routes = useData(["routes"], api.routes.list),
    wh = useData(["warehouse"], api.warehouse.get);
  const [ids, setIds] = useState<number[]>([]),
    [assign, setAssign] = useState<Record<number, string>>({}),
    [departure, setDeparture] = useState(() => localInput(new Date())),
    [minutes, setMinutes] = useState("480");
  const [snapshot, setSnapshot] = useState<{
      request: OptimizeCommand;
      preview: PreviewResponse;
    } | null>(null),
    [selection, setSelection] = useState(""),
    [focus, setFocus] = useState(""),
    [saved, setSaved] = useState<number[]>([]);
  const task = useAction(),
    busy = task.busy;
  const active = routes.data?.filter(activeRoute) ?? [],
    pool = orders.data?.filter((o) => o.status === "Pending") ?? [],
    fleet =
      vehicles.data?.filter(
        (v) => v.isActive && !active.some((r) => r.vehicleId === v.id),
      ) ?? [],
    crew =
      drivers.data?.filter((d) => !active.some((r) => r.driverId === d.id)) ??
      [];
  const selectedOrders = pool.filter((o) => ids.includes(o.id));
  const assignments = fleet
    .filter((v) => assign[v.id] && crew.some((d) => d.id === assign[v.id]))
    .map((v) => ({ vehicleId: v.id, driverId: assign[v.id] }));
  const weight = selectedOrders.reduce((s, o) => s + o.weight, 0),
    capacity = fleet.reduce(
      (s, v) =>
        s + (assignments.some((a) => a.vehicleId === v.id) ? v.maxWeight : 0),
      0,
    );
  const cmd: OptimizeCommand = {
    orderIds: selectedOrders.map((o) => o.id),
    vehicleAssignments: assignments,
    departureTime: departure ? new Date(departure).toISOString() : "",
    maxRouteDurationSeconds: Number(minutes) * 60,
  };
  const current =
    snapshot && JSON.stringify(snapshot.request) === JSON.stringify(cmd)
      ? snapshot
      : null;
  const plan = current?.preview.plan,
    warehouse = plan?.warehouse ?? wh.data;
  function changed() {
    setSnapshot(null);
    setSelection("");
    setFocus("");
    setSaved([]);
    task.reset();
  }
  const lines: Line[] = plan
    ? plan.routes.map((r) => {
        const depot = {
          latitude: plan.warehouse.latitude,
          longitude: plan.warehouse.longitude,
        };
        return {
          key: String(r.vehicle.id),
          title: r.vehicle.name,
          points: [depot, ...r.stops.map((s) => s.order.coordinate), depot],
          stops: r.stops.map((s) => ({
            ...s.order.coordinate,
            key: String(s.order.id),
            label: s.order.address,
            number: s.sequenceNumber,
          })),
        };
      })
    : [
        {
          key: "orders",
          title: "Выбранные заказы",
          stops: selectedOrders.map((o) => ({
            ...o,
            key: String(o.id),
            label: o.address,
          })),
        },
      ];
  async function approve() {
    if (!current) return;
    await task.run(
      async () => {
        try {
          return await api.approve({
            request: current.request,
            planHash: current.preview.planHash,
          });
        } catch (e) {
          if (e instanceof ApiError && [404, 409].includes(e.status)) {
            setSnapshot(null);
            await cache.invalidateQueries();
          }
          throw e;
        }
      },
      (created) => {
        setSaved(created);
        setIds([]);
        setAssign({});
        setSnapshot(null);
      },
    );
  }
  return (
    <>
      <PageTitle
        title="Оптимизация"
        sub="Планирование рейсов со склада до получателей"
      />
      <Gate queries={[orders, vehicles, drivers, routes, wh]}>
        {saved.length > 0 && (
          <div className="success" role="status">
            <CheckCheck size={18} />
            Сохранены маршруты{" "}
            {saved.map((id) => (
              <Link key={id} to={"/routes/" + id}>
                № {refId(id)}
              </Link>
            ))}
          </div>
        )}
        <div className="plan-layout">
          <section className="panel plan-controls">
            <div className="panel-head">
              <h2>Параметры расчёта</h2>
            </div>
            <form
              onSubmit={(e) => {
                e.preventDefault();
                changed();
                void task.run(
                  () => api.preview(cmd),
                  (preview) => setSnapshot({ request: cmd, preview }),
                  false,
                );
              }}
            >
              <fieldset disabled={busy}>
                <section>
                  <h3>
                    <ListChecks />
                    Заказы <em>{selectedOrders.length}</em>
                  </h3>
                  {pool.length ? (
                    <div className="choices">
                      {pool.map((o) => (
                        <label key={o.id} className="choice">
                          <input
                            type="checkbox"
                            checked={ids.includes(o.id)}
                            onChange={(e) => {
                              changed();
                              setIds(
                                e.target.checked
                                  ? [...ids, o.id]
                                  : ids.filter((id) => id !== o.id),
                              );
                            }}
                          />
                          <span>
                            <b>
                              № {refId(o.id)} <small>{kg(o.weight)}</small>
                            </b>
                            <small>{o.address}</small>
                          </span>
                        </label>
                      ))}
                    </div>
                  ) : (
                    <p>
                      Нет заказов, ожидающих распределения.{" "}
                      <Link to="/orders">Открыть заказы</Link>
                    </p>
                  )}
                </section>
                <section>
                  <h3>
                    <Truck />
                    Транспорт и водители
                  </h3>
                  {fleet.length ? (
                    fleet.map((v) => (
                      <label className="field vehicle-choice" key={v.id}>
                        <span>
                          {v.name}{" "}
                          <small>
                            {v.licensePlate} · {kg(v.maxWeight)}
                          </small>
                        </span>
                        <select
                          aria-label={"Водитель для " + v.name}
                          value={
                            assignments.find((a) => a.vehicleId === v.id)
                              ?.driverId ?? ""
                          }
                          onChange={(e) => {
                            changed();
                            setAssign({ ...assign, [v.id]: e.target.value });
                          }}
                        >
                          <option value="">Не участвует</option>
                          {crew.map((d) => (
                            <option
                              key={d.id}
                              value={d.id}
                              disabled={assignments.some(
                                (a) =>
                                  a.vehicleId !== v.id && a.driverId === d.id,
                              )}
                            >
                              {person(d)}
                            </option>
                          ))}
                        </select>
                      </label>
                    ))
                  ) : (
                    <p>Свободных автомобилей нет.</p>
                  )}
                  {!crew.length && <p>Нет свободных водителей.</p>}
                </section>
                <section>
                  <h3>
                    <Clock3 />
                    График рейса
                  </h3>
                  <label className="field">
                    Время выезда
                    <input
                      type="datetime-local"
                      value={departure}
                      required
                      onChange={(e) => {
                        changed();
                        setDeparture(e.target.value);
                      }}
                    />
                  </label>
                  <label className="field">
                    Максимальная длительность, мин
                    <input
                      type="number"
                      min={1}
                      max={35791394}
                      required
                      value={minutes}
                      onChange={(e) => {
                        changed();
                        setMinutes(e.target.value);
                      }}
                    />
                  </label>
                </section>
                <div className="plan-submit">
                  <div>
                    <small>Вес заказов</small>
                    <b>{kg(weight)}</b>
                  </div>
                  <div>
                    <small>Вместимость</small>
                    <b>{kg(capacity)}</b>
                  </div>
                  {!wh.data && (
                    <p>
                      Для расчёта нужен <Link to="/warehouse">склад</Link>.
                    </p>
                  )}
                  <button
                    className="primary"
                    disabled={
                      !selectedOrders.length ||
                      !assignments.length ||
                      !wh.data ||
                      busy
                    }
                  >
                    <RouteIcon size={16} />
                    {busy
                      ? "Обработка…"
                      : current
                        ? "Пересчитать"
                        : "Рассчитать маршруты"}
                  </button>
                </div>
              </fieldset>
            </form>
          </section>
          <div className="plan-result">
            <ErrorBox error={task.error} />
            <section className="panel">
              <div className="panel-head">
                <h2>
                  <MapPin size={17} />
                  Карта планирования
                </h2>
                {!!selection && (
                  <button
                    onClick={() => {
                      setSelection("");
                      setFocus("");
                    }}
                  >
                    Все маршруты
                  </button>
                )}
              </div>
              <RouteMap
                depot={warehouse}
                lines={lines}
                selected={selection}
                onSelect={setSelection}
                focus={focus}
                onFocus={setFocus}
              />
            </section>
            {plan ? (
              <section className="panel">
                <div className="panel-head">
                  <h2>Предварительный план</h2>
                  <button
                    className="primary"
                    disabled={busy || !plan.routes.length}
                    onClick={approve}
                  >
                    <Check size={16} />
                    Подтвердить маршруты
                  </button>
                </div>
                <div className="mini-stats">
                  {[
                    ["Распределено", plan.assignedOrdersCount],
                    ["Без маршрута", plan.unassignedOrdersCount],
                    ["Пробег", km(plan.totalDistance)],
                    ["Автомобилей", plan.usedVehiclesCount],
                  ].map(([k, v]) => (
                    <div key={k}>
                      <small>{k}</small>
                      <b>{v}</b>
                    </div>
                  ))}
                </div>
                {plan.routes
                  .filter(
                    (r) => !selection || String(r.vehicle.id) === selection,
                  )
                  .map((r) => (
                    <article className="plan-route" key={r.vehicle.id}>
                      <h3>
                        {r.vehicle.name}{" "}
                        <span className="plate">{r.vehicle.licensePlate}</span>
                      </h3>
                      <p>
                        {person(r.driver)} · {kg(r.totalWeight)} из{" "}
                        {kg(r.vehicle.maxWeight)} · {km(r.distanceMeters)} ·{" "}
                        {duration(r.durationSeconds)}
                      </p>
                      <p>
                        Выезд {dt(r.departureTime)} · Возвращение{" "}
                        {dt(r.returnTime)}
                      </p>
                      <ol className="timeline">
                        {r.stops.map((s) => (
                          <li key={s.order.id}>
                            <button
                              className={
                                focus === String(s.order.id) ? "picked" : ""
                              }
                              onClick={() => {
                                setSelection(String(r.vehicle.id));
                                setFocus(String(s.order.id));
                              }}
                            >
                              <i>{s.sequenceNumber}</i>
                              <span>
                                <b>{s.order.address}</b>
                                <small>
                                  Заказ № {refId(s.order.id)} ·{" "}
                                  {kg(s.order.weight)}
                                </small>
                                <small>
                                  Прибытие {dt(s.arrivalTime)} · Обслужен к{" "}
                                  {dt(s.completionTime)}
                                </small>
                              </span>
                            </button>
                          </li>
                        ))}
                      </ol>
                    </article>
                  ))}
                {plan.unassignedOrders.length > 0 && (
                  <div className="pad">
                    <h3>Нераспределённые заказы</h3>
                    {plan.unassignedOrders.map((o) => (
                      <p key={o.id}>
                        <Link to={"/orders/" + o.id}>№ {refId(o.id)}</Link> ·{" "}
                        {o.address} · {kg(o.weight)}
                      </p>
                    ))}
                  </div>
                )}
              </section>
            ) : (
              <section className="panel">
                <div className="panel-head">
                  <h2>Предварительный план</h2>
                </div>
                <Empty>
                  Выберите заказы и назначьте водителей для расчёта маршрутов.
                </Empty>
              </section>
            )}
          </div>
        </div>
      </Gate>
    </>
  );
}

import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { Check, ChevronRight, MapPin, Phone, Play, Truck } from "lucide-react";
import { api, useData } from "../api/client";
import type { DeliveryRouteDto, UserDto } from "../api/contracts";
import { RouteMap, type Line } from "../shared/Map";
import {
  Badge,
  Confirm,
  Empty,
  ErrorBox,
  Facts,
  Gate,
  Grid,
  PageTitle,
  useAction,
} from "../shared/ui";
import { dt, duration, kg, km, person, refId } from "../shared/format";
import { Back } from "./Registry";
export function savedLine(r: DeliveryRouteDto): Line {
  return {
    key: String(r.id),
    title: "Рейс № " + refId(r.id),
    routeId: r.id,
    stops: r.stops.map((s) => ({
      ...s.order,
      key: String(s.id),
      label: s.order.address,
      number: s.sequenceNumber,
    })),
  };
}
export function RoutesPage({ driver }: { driver: boolean }) {
  const q = useData(
      [driver ? "mine" : "routes"],
      driver ? api.routes.mine : api.routes.list,
    ),
    cars = useData(["vehicles"], api.vehicles.list, !driver),
    drivers = useData(["drivers"], api.drivers, !driver),
    [filter, setFilter] = useState("");
  const rows = [...(q.data ?? [])].sort((a, b) => b.id - a.id),
    car = (r: DeliveryRouteDto) =>
      cars.data?.find((v) => v.id === r.vehicleId)?.name ??
      "Автомобиль № " + r.vehicleId,
    driverName = (r: DeliveryRouteDto) => {
      const d = drivers.data?.find((v) => v.id === r.driverId);
      return d ? person(d) : r.driverId;
    };
  return (
    <>
      <PageTitle
        title={driver ? "Мои маршруты" : "Маршруты"}
        sub={
          driver
            ? "Назначенные рейсы и история доставок"
            : "Планы доставки, исполнение и история рейсов"
        }
      />
      <Gate queries={driver ? [q] : [q, cars, drivers]}>
        {driver ? (
          <>
            <label className="field driver-filter">
              Статус рейса
              <select
                value={filter}
                onChange={(e) => setFilter(e.target.value)}
              >
                <option value="">Все маршруты</option>
                <option value="Planned">Запланирован</option>
                <option value="InProgress">В пути</option>
                <option value="Completed">Завершён</option>
                <option value="Cancelled">Отменён</option>
              </select>
            </label>
            <div className="driver-cards">
              {rows
                .filter((r) => !filter || r.status === filter)
                .map((r) => (
                  <Link
                    className="panel driver-card"
                    key={r.id}
                    to={"/routes/" + r.id}
                  >
                    <div>
                      <Truck size={20} />
                      <Badge value={r.status} />
                    </div>
                    <h2>Маршрут № {refId(r.id)}</h2>
                    <p>{dt(r.departureTime)}</p>
                    <footer>
                      {r.stops.filter((s) => s.isCompleted).length} из{" "}
                      {r.stops.length} остановок · {km(r.totalDistance)}{" "}
                      <ChevronRight size={17} />
                    </footer>
                  </Link>
                ))}
            </div>
            {!rows.some((r) => !filter || r.status === filter) && (
              <Empty>Назначенных маршрутов с этим статусом нет.</Empty>
            )}
          </>
        ) : (
          <Grid
            rows={rows}
            status={(r) => r.status}
            searchText={(r) => [r.id, car(r), driverName(r)].join(" ")}
            placeholder="Номер, автомобиль или водитель"
            columns={[
              {
                title: "Маршрут",
                value: (r) => r.id,
                cell: (r) => (
                  <Link to={"/routes/" + r.id}>№ {refId(r.id)}</Link>
                ),
              },
              { title: "Автомобиль", value: car, cell: car },
              { title: "Водитель", value: driverName, cell: driverName },
              {
                title: "Выезд",
                value: (r) => r.departureTime,
                cell: (r) => dt(r.departureTime),
              },
              {
                title: "Пробег",
                value: (r) => r.totalDistance,
                cell: (r) => km(r.totalDistance),
              },
              { title: "Статус", cell: (r) => <Badge value={r.status} /> },
            ]}
          />
        )}
      </Gate>
    </>
  );
}
export function RouteDetail({ me }: { me: UserDto }) {
  const driver = me.role === "Driver",
    id = Number(useParams().id),
    q = useData(["route", id], () => api.routes.get(id)),
    cars = useData(["vehicles"], api.vehicles.list, !driver),
    drivers = useData(["drivers"], api.drivers, !driver),
    [focus, setFocus] = useState(""),
    [cancel, setCancel] = useState(false),
    task = useAction();
  const r = q.data;
  if (!r) return <Gate queries={[q]}>{null}</Gate>;
  const completed = r.stops.filter((s) => s.isCompleted).length,
    car = cars.data?.find((v) => v.id === r.vehicleId),
    assigned = driver ? me : drivers.data?.find((d) => d.id === r.driverId);
  return (
    <>
      <Back to="/routes" label={driver ? "Мои маршруты" : "Маршруты"} />
      <PageTitle
        title={"Маршрут № " + refId(id)}
        sub={dt(r.departureTime)}
        action={<Badge value={r.status} />}
      />
      <ErrorBox error={task.error} />
      <div className="route-overview panel">
        <div>
          <Truck />
          <span>
            <small>Автомобиль</small>
            <b>
              {car
                ? car.name + " · " + car.licensePlate
                : "Автомобиль № " + r.vehicleId}
            </b>
          </span>
        </div>
        <div>
          <span>
            <small>Водитель</small>
            <b>{assigned ? person(assigned) : r.driverId}</b>
          </span>
        </div>
        <div>
          <span>
            <small>Доставлено</small>
            <b>
              {completed} из {r.stops.length}
            </b>
          </span>
        </div>
        <div>
          <span>
            <small>Пробег</small>
            <b>{km(r.totalDistance)}</b>
          </span>
        </div>
      </div>
      <ErrorBox
        error={cars.error || drivers.error}
        retry={() => {
          void cars.refetch();
          void drivers.refetch();
        }}
      />
      <div className="route-grid">
        <section className="panel">
          <div className="panel-head">
            <h2>Остановки</h2>
            <em>{r.stops.length}</em>
          </div>
          <ol className="timeline">
            {[...r.stops]
              .sort((a, b) => a.sequenceNumber - b.sequenceNumber)
              .map((s) => (
                <li id={"stop-" + s.id} key={s.id}>
                  <button
                    className={focus === String(s.id) ? "picked" : ""}
                    onClick={() => setFocus(String(s.id))}
                  >
                    <i>
                      {s.isCompleted ? <Check size={14} /> : s.sequenceNumber}
                    </i>
                    <span>
                      <b>{s.order.address}</b>
                      <small>
                        Заказ № {refId(s.orderId)} · {kg(s.order.weight)}
                      </small>
                    </span>
                  </button>
                  <div className="stop-detail">
                    <b>{s.order.recipientName}</b>
                    <a href={"tel:" + s.order.recipientPhone}>
                      <Phone size={13} />
                      {s.order.recipientPhone}
                    </a>
                    {s.order.comment && <p>{s.order.comment}</p>}
                    <small>Доставить до {dt(s.order.deadlineTime)}</small>
                    <small>Прибытие {dt(s.arrivalTime)}</small>
                    <small>Окончание обслуживания {dt(s.completionTime)}</small>
                    {s.isCompleted && (
                      <small>Доставлен {dt(s.actualCompletionTime)}</small>
                    )}
                    {driver && r.status === "InProgress" && !s.isCompleted && (
                      <button
                        disabled={task.busy}
                        onClick={() =>
                          task.run(() => api.routes.stop(id, s.id))
                        }
                      >
                        <Check size={16} />
                        Отметить доставку
                      </button>
                    )}
                  </div>
                </li>
              ))}
          </ol>
        </section>
        <div>
          <section className="panel">
            <div className="panel-head">
              <h2>
                <MapPin size={16} />
                Карта рейса
              </h2>
            </div>
            <RouteMap
              lines={[savedLine(r)]}
              focus={focus}
              onFocus={(key) => {
                setFocus(key);
                document
                  .getElementById("stop-" + key)
                  ?.scrollIntoView({ block: "nearest" });
              }}
            />
          </section>
          <section className="panel pad schedule">
            <h2>График маршрута</h2>
            <Facts
              items={[
                ["Плановый выезд", dt(r.departureTime)],
                ["Плановое возвращение", dt(r.returnTime)],
                ["Фактический выезд", dt(r.actualDepartureTime)],
                ["Фактическое возвращение", dt(r.actualReturnTime)],
                ["Длительность", duration(r.totalTime)],
                ["Вес заказов", kg(r.totalWeight)],
              ]}
            />
          </section>
        </div>
      </div>
      {driver && r.status === "Planned" && (
        <div className="driver-action">
          <button
            className="primary"
            disabled={task.busy}
            onClick={() =>
              task.run(
                () => api.routes.start(id),
                () => {
                  const next = r.stops.find((s) => !s.isCompleted);
                  if (next) {
                    setFocus(String(next.id));
                    document
                      .getElementById("stop-" + next.id)
                      ?.scrollIntoView({ block: "center" });
                  }
                },
              )
            }
          >
            <Play size={16} />
            Начать маршрут
          </button>
        </div>
      )}
      {driver && r.status === "InProgress" && (
        <div className="driver-action">
          <button
            className="primary"
            disabled={task.busy || completed !== r.stops.length}
            onClick={() => task.run(() => api.routes.complete(id))}
          >
            <Check />
            Завершить маршрут
          </button>
        </div>
      )}
      {!driver && r.status === "Planned" && (
        <button className="danger" onClick={() => setCancel(true)}>
          Отменить маршрут
        </button>
      )}
      {cancel && (
        <Confirm
          title="Отменить маршрут?"
          description="Заказы вернутся в очередь распределения. Автомобиль и водитель освободятся."
          action="Отменить маршрут"
          execute={() => api.routes.cancel(id)}
          close={() => setCancel(false)}
        />
      )}
    </>
  );
}

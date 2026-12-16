import { useState, type FormEvent, type ReactNode } from "react";
import { api, ApiError } from "../api/client";
import type {
  OrderDto,
  UserDto,
  VehicleDto,
  WarehouseDto,
  Coordinate,
  UserRole,
} from "../api/contracts";
import { RouteMap } from "../shared/Map";
import { Dialog, ErrorBox, Field, FormProblems, useAction } from "../shared/ui";
import { labels, localInput } from "../shared/format";
const str = (data: FormData, key: string) => String(data.get(key) ?? "").trim();
function Form({
  title,
  close,
  save,
  children,
}: {
  title: string;
  close: () => void;
  save: (d: FormData) => Promise<unknown>;
  children: ReactNode;
}) {
  const task = useAction();
  function submit(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const data = new FormData(e.currentTarget);
    void task.run(() => save(data), close);
  }
  return (
    <Dialog
      title={title}
      close={() => {
        if (!task.busy) close();
      }}
    >
      <form onSubmit={submit}>
        <FormProblems.Provider
          value={task.error instanceof ApiError ? task.error.fields : {}}
        >
          <fieldset disabled={task.busy} className="fields">
            {children}
          </fieldset>
        </FormProblems.Provider>
        <ErrorBox error={task.error} />
        <div className="actions">
          <button type="button" disabled={task.busy} onClick={close}>
            Отмена
          </button>
          <button className="primary" disabled={task.busy}>
            {task.busy ? "Сохранение…" : "Сохранить"}
          </button>
        </div>
      </form>
    </Dialog>
  );
}
function Address({
  item,
  locked = false,
}: {
  item?: { address: string } & Coordinate;
  locked?: boolean;
}) {
  const [manual, setManual] = useState(true),
    [lat, setLat] = useState(item?.latitude.toString() ?? ""),
    [lon, setLon] = useState(item?.longitude.toString() ?? "");
  const point =
    lat && lon && Math.abs(Number(lat)) <= 90 && Math.abs(Number(lon)) <= 180
      ? { latitude: Number(lat), longitude: Number(lon) }
      : null;
  return (
    <>
      <Field
        label="Адрес"
        name="address"
        maxLength={500}
        defaultValue={item?.address}
      />
      <label className="field">
        Способ указания координат
        <select
          aria-label="Способ указания координат"
          disabled={locked}
          value={manual ? "manual" : "auto"}
          onChange={(e) => setManual(e.target.value === "manual")}
        >
          <option value="manual">Координаты или точка на карте</option>
          <option value="auto">Найти по адресу при сохранении</option>
        </select>
      </label>
      {manual ? (
        <>
          <div className="field-pair">
            <Field
              label="Широта"
              name="latitude"
              type="number"
              step="any"
              min="-90"
              max="90"
              readOnly={locked}
              value={lat}
              onChange={(e) => setLat(e.target.value)}
            />
            <Field
              label="Долгота"
              name="longitude"
              type="number"
              step="any"
              min="-180"
              max="180"
              readOnly={locked}
              value={lon}
              onChange={(e) => setLon(e.target.value)}
            />
          </div>
          {locked ? (
            <small>Координаты закреплены до завершения активных рейсов.</small>
          ) : (
            <div className="picker">
              <RouteMap
                lines={
                  point
                    ? [
                        {
                          key: "point",
                          title: "Выбранная точка",
                          stops: [
                            {
                              ...point,
                              key: "point",
                              label: "Выбранная точка",
                            },
                          ],
                        },
                      ]
                    : []
                }
                pick={(p) => {
                  setLat(p.latitude.toFixed(6));
                  setLon(p.longitude.toFixed(6));
                }}
              />
            </div>
          )}
        </>
      ) : (
        <small>Адрес обработает настроенный на сервере геокодер.</small>
      )}
    </>
  );
}
const coordinates = (d: FormData) => ({
  latitude: d.has("latitude") ? Number(d.get("latitude")) : null,
  longitude: d.has("longitude") ? Number(d.get("longitude")) : null,
});
export function OrderEditor({
  item,
  close,
}: {
  item?: OrderDto;
  close: () => void;
}) {
  return (
    <Form
      title={item ? "Редактировать заказ" : "Новый заказ"}
      close={close}
      save={(d) => {
        const data = {
          ...coordinates(d),
          recipientName: str(d, "recipientName"),
          recipientPhone: str(d, "recipientPhone"),
          address: str(d, "address"),
          weight: Number(d.get("weight")),
          deadlineTime: new Date(str(d, "deadlineTime")).toISOString(),
          comment: str(d, "comment") || null,
        };
        return item
          ? api.orders.update(item.id, data)
          : api.orders.create(data);
      }}
    >
      <div className="field-pair">
        <Field
          label="Получатель"
          name="recipientName"
          maxLength={200}
          defaultValue={item?.recipientName}
        />
        <Field
          label="Телефон"
          name="recipientPhone"
          type="tel"
          maxLength={30}
          defaultValue={item?.recipientPhone}
        />
      </div>
      <div className="field-pair">
        <Field
          label="Вес, кг"
          name="weight"
          type="number"
          step=".001"
          min=".001"
          max="999999999999999.999"
          defaultValue={item?.weight}
        />
        <Field
          label="Доставить до"
          name="deadlineTime"
          type="datetime-local"
          min={localInput(new Date(Date.now() + 60000))}
          defaultValue={item ? localInput(item.deadlineTime) : undefined}
        />
      </div>
      <Address item={item} />
      <label className="field">
        Комментарий
        <textarea
          name="comment"
          maxLength={1000}
          defaultValue={item?.comment ?? ""}
        />
      </label>
    </Form>
  );
}
export function WarehouseEditor({
  item,
  locked,
  close,
}: {
  item?: WarehouseDto;
  locked: boolean;
  close: () => void;
}) {
  return (
    <Form
      title={item ? "Редактировать склад" : "Добавить склад"}
      close={close}
      save={(d) => {
        const body = {
          name: str(d, "name"),
          address: str(d, "address"),
          ...coordinates(d),
        };
        return item ? api.warehouse.update(body) : api.warehouse.create(body);
      }}
    >
      <Field
        label="Название склада"
        name="name"
        maxLength={200}
        defaultValue={item?.name}
      />
      <Address item={item} locked={locked} />
    </Form>
  );
}
export function VehicleEditor({
  item,
  minimum = 0,
  close,
}: {
  item?: VehicleDto;
  minimum?: number;
  close: () => void;
}) {
  return (
    <Form
      title={item ? "Редактировать автомобиль" : "Новый автомобиль"}
      close={close}
      save={(d) => {
        const body = {
          name: str(d, "name"),
          licensePlate: str(d, "licensePlate"),
          maxWeight: Number(d.get("maxWeight")),
        };
        return item
          ? api.vehicles.update(item.id, body)
          : api.vehicles.create(body);
      }}
    >
      <Field
        label="Название автомобиля"
        name="name"
        maxLength={200}
        defaultValue={item?.name}
      />
      <Field
        label="Госномер"
        name="licensePlate"
        maxLength={20}
        defaultValue={item?.licensePlate}
      />
      <Field
        label="Грузоподъёмность, кг"
        name="maxWeight"
        type="number"
        min={Math.max(minimum, 0.001)}
        step=".001"
        max="999999999999999.999"
        defaultValue={item?.maxWeight}
      />
    </Form>
  );
}
export function UserEditor({
  item,
  lockRole = false,
  close,
}: {
  item?: UserDto;
  lockRole?: boolean;
  close: () => void;
}) {
  return (
    <Form
      title={item ? "Редактировать пользователя" : "Новый пользователь"}
      close={close}
      save={(d) => {
        const body = {
          firstName: str(d, "firstName"),
          lastName: str(d, "lastName"),
          email: str(d, "email"),
          role: (lockRole ? item!.role : str(d, "role")) as UserRole,
        };
        return item
          ? api.users.update(item.id, body)
          : api.users.create({ ...body, password: String(d.get("password")) });
      }}
    >
      <div className="field-pair">
        <Field
          label="Имя"
          name="firstName"
          maxLength={100}
          defaultValue={item?.firstName}
        />
        <Field
          label="Фамилия"
          name="lastName"
          maxLength={100}
          defaultValue={item?.lastName}
        />
      </div>
      <Field
        label="Электронная почта"
        type="email"
        name="email"
        maxLength={256}
        defaultValue={item?.email ?? ""}
      />
      <label className="field">
        Роль
        <select
          aria-label="Роль"
          disabled={lockRole}
          name="role"
          defaultValue={item?.role || "Driver"}
        >
          {["Driver", "Logistician", "Administrator"].map((r) => (
            <option key={r} value={r}>
              {labels[r]}
            </option>
          ))}
        </select>
      </label>
      {!item && (
        <>
          <Field
            label="Пароль"
            type="password"
            autoComplete="new-password"
            name="password"
            minLength={12}
            pattern="(?=.*[a-z])(?=.*[A-Z])(?=.*[0-9])(?=.*[^a-zA-Z0-9]).{12,}"
          />
          <small>
            От 12 символов, включая строчную и прописную латинские буквы, цифру
            и специальный символ.
          </small>
        </>
      )}
    </Form>
  );
}

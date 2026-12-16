import {
  createContext,
  useContext,
  useEffect,
  useId,
  useRef,
  useState,
  type ReactNode,
  type InputHTMLAttributes,
} from "react";
import {
  ArrowDownUp,
  ChevronLeft,
  ChevronRight,
  Layers,
  RefreshCw,
  Search,
  X,
} from "lucide-react";
import { labels } from "./format";
import { cache } from "../api/client";
export function Badge({ value }: { value: string }) {
  return (
    <span className={"badge " + value}>
      <i />
      {labels[value] || value}
    </span>
  );
}
export function PageTitle({
  title,
  sub,
  action,
}: {
  title: string;
  sub?: string;
  action?: ReactNode;
}) {
  return (
    <div className="page-title">
      <div>
        <h1>{title}</h1>
        {sub && <p>{sub}</p>}
      </div>
      {action}
    </div>
  );
}
export function Empty({ children }: { children: ReactNode }) {
  return (
    <div className="empty">
      <Layers size={24} />
      <div>{children}</div>
    </div>
  );
}
export function ErrorBox({
  error,
  retry,
}: {
  error: unknown;
  retry?: () => void;
}) {
  if (!error) return null;
  return (
    <div role="alert" className="error">
      {error instanceof Error ? error.message : String(error)}{" "}
      {retry && (
        <button type="button" onClick={retry}>
          <RefreshCw size={14} />
          Повторить
        </button>
      )}
    </div>
  );
}
type QueryState = {
  isPending: boolean;
  error: unknown;
  refetch: () => unknown;
};
export function Gate({
  queries,
  children,
}: {
  queries: QueryState[];
  children: ReactNode;
}) {
  const failed = queries.find((q) => q.error);
  if (failed)
    return <ErrorBox error={failed.error} retry={() => failed.refetch()} />;
  if (queries.some((q) => q.isPending))
    return (
      <div role="status" className="loading">
        Загрузка данных…
      </div>
    );
  return <>{children}</>;
}
export const FormProblems = createContext<Record<string, string[]>>({});
export function Field({
  label,
  ...props
}: InputHTMLAttributes<HTMLInputElement> & { label: string }) {
  const id = useId(),
    problems = useContext(FormProblems),
    [local, setLocal] = useState("");
  const server = Object.keys(problems).some(
    (key) => key.toLowerCase().split(".").pop() === props.name?.toLowerCase(),
  );
  const message =
    local || (server ? "Сервер отклонил значение. Проверьте поле." : "");
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      <input
        required
        {...props}
        id={id}
        aria-invalid={!!message}
        aria-describedby={message ? id + "-error" : undefined}
        onInvalid={(event) => {
          const v = event.currentTarget.validity;
          setLocal(
            v.valueMissing
              ? "Заполните поле."
              : v.rangeUnderflow || v.rangeOverflow
                ? "Значение вне допустимого диапазона."
                : v.stepMismatch
                  ? "Проверьте точность числа."
                  : v.typeMismatch
                    ? "Проверьте формат значения."
                    : "Проверьте значение поля.",
          );
        }}
        onInput={() => setLocal("")}
      />
      {message && (
        <small className="field-error" id={id + "-error"}>
          {message}
        </small>
      )}
    </div>
  );
}
export function Dialog({
  title,
  close,
  children,
}: {
  title: string;
  close: () => void;
  children: ReactNode;
}) {
  const ref = useRef<HTMLDialogElement>(null);
  useEffect(() => {
    const d = ref.current!;
    d.showModal();
    return () => d.close();
  }, []);
  return (
    <dialog
      ref={ref}
      aria-label={title}
      onCancel={(e) => {
        e.preventDefault();
        close();
      }}
    >
      <div className="dialog-head">
        <h2>{title}</h2>
        <button className="icon" aria-label="Закрыть" onClick={close}>
          <X size={18} />
        </button>
      </div>
      {children}
    </dialog>
  );
}
export function useAction() {
  const [busy, setBusy] = useState(false),
    [error, setError] = useState<unknown>(null);
  const lock = useRef(false);
  async function run<T>(
    fn: () => Promise<T>,
    done?: (v: T) => void,
    refresh = true,
  ) {
    if (lock.current) return;
    lock.current = true;
    setBusy(true);
    setError(null);
    try {
      const result = await fn();
      if (refresh)
        await cache.invalidateQueries({
          predicate: (q) =>
            !["geometry", "previewGeometry"].includes(String(q.queryKey[0])),
        });
      done?.(result);
    } catch (e) {
      setError(e);
    } finally {
      lock.current = false;
      setBusy(false);
    }
  }
  return { busy, error, run, reset: () => setError(null) };
}
export function Confirm({
  title,
  description,
  action,
  close,
  execute,
}: {
  title: string;
  description: string;
  action: string;
  close: () => void;
  execute: () => Promise<unknown>;
}) {
  const task = useAction();
  return (
    <Dialog
      title={title}
      close={() => {
        if (!task.busy) close();
      }}
    >
      <p>{description}</p>
      <ErrorBox error={task.error} />
      <div className="actions">
        <button disabled={task.busy} onClick={close}>
          Назад
        </button>
        <button
          className="primary"
          disabled={task.busy}
          onClick={() => task.run(execute, close)}
        >
          {task.busy ? "Сохранение…" : action}
        </button>
      </div>
    </Dialog>
  );
}
export function Facts({ items }: { items: [string, ReactNode][] }) {
  return (
    <dl className="facts">
      {items.map(([name, value]) => (
        <div key={name}>
          <dt>{name}</dt>
          <dd>{value ?? "—"}</dd>
        </div>
      ))}
    </dl>
  );
}
export type Column<T> = {
  title: string;
  cell: (r: T) => ReactNode;
  value?: (r: T) => number | string;
};
export function Grid<T extends { id: string | number }>({
  rows,
  columns,
  searchText,
  status,
  placeholder = "Поиск",
  empty = "Записей пока нет.",
}: {
  rows: T[];
  columns: Column<T>[];
  searchText: (r: T) => string;
  status?: (r: T) => string;
  placeholder?: string;
  empty?: string;
}) {
  const [search, setSearch] = useState(""),
    [filter, setFilter] = useState(""),
    [sort, setSort] = useState({ index: -1, dir: 1 }),
    [page, setPage] = useState(0);
  const filtered = rows.filter(
    (r) =>
      searchText(r)
        .toLocaleLowerCase("ru")
        .includes(search.trim().toLocaleLowerCase("ru")) &&
      (!filter || status?.(r) === filter),
  );
  const get = columns[sort.index]?.value;
  if (get)
    filtered.sort((a, b) => {
      const x = get(a),
        y = get(b);
      return (
        sort.dir *
        (typeof x === "number" && typeof y === "number"
          ? x - y
          : String(x).localeCompare(String(y), "ru", { numeric: true }))
      );
    });
  const pages = Math.max(1, Math.ceil(filtered.length / 12)),
    current = Math.min(page, pages - 1);
  return (
    <section className="panel registry">
      <div className="toolbar">
        <label className="search">
          <Search size={16} />
          <input
            aria-label={placeholder}
            placeholder={placeholder}
            value={search}
            onChange={(e) => {
              setSearch(e.target.value);
              setPage(0);
            }}
          />
        </label>
        {status && (
          <select
            aria-label="Фильтр по статусу"
            value={filter}
            onChange={(e) => {
              setFilter(e.target.value);
              setPage(0);
            }}
          >
            <option value="">Все статусы</option>
            {[...new Set(rows.map(status))].map((s) => (
              <option key={s} value={s}>
                {labels[s] || s}
              </option>
            ))}
          </select>
        )}
      </div>
      <div className="table-scroll">
        <table>
          <thead>
            <tr>
              {columns.map((c, i) => (
                <th
                  key={c.title}
                  aria-sort={
                    sort.index === i
                      ? sort.dir === 1
                        ? "ascending"
                        : "descending"
                      : undefined
                  }
                >
                  {c.value ? (
                    <button
                      onClick={() =>
                        setSort({
                          index: i,
                          dir: sort.index === i ? -sort.dir : 1,
                        })
                      }
                    >
                      {c.title}
                      <ArrowDownUp size={12} />
                    </button>
                  ) : (
                    c.title
                  )}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {filtered.slice(current * 12, current * 12 + 12).map((r) => (
              <tr key={r.id}>
                {columns.map((c) => (
                  <td key={c.title}>{c.cell(r)}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {!filtered.length && (
        <Empty>
          {rows.length ? "По вашему запросу ничего не найдено." : empty}
        </Empty>
      )}
      <footer className="pager">
        <span>Записей: {filtered.length}</span>
        <div>
          <button
            aria-label="Предыдущая страница"
            disabled={!current}
            onClick={() => setPage(current - 1)}
          >
            <ChevronLeft size={16} />
          </button>
          {current + 1} / {pages}
          <button
            aria-label="Следующая страница"
            disabled={current >= pages - 1}
            onClick={() => setPage(current + 1)}
          >
            <ChevronRight size={16} />
          </button>
        </div>
      </footer>
    </section>
  );
}

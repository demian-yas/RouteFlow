import { useEffect, useRef, useState } from "react";
import {
  Link,
  NavLink,
  Navigate,
  Route,
  Routes,
  useLocation,
  useNavigate,
} from "react-router-dom";
import {
  ArrowRight,
  Boxes,
  CalendarDays,
  ChevronRight,
  Eye,
  EyeOff,
  LayoutDashboard,
  LogOut,
  Menu,
  PanelLeftClose,
  PanelLeftOpen,
  Route as RouteIcon,
  Truck,
  Users,
  UserRound,
  Warehouse,
  Waypoints,
  X,
} from "lucide-react";
import { api, session, setSession, useData } from "../api/client";
import type { UserDto } from "../api/contracts";
import { ErrorBox, Field, Gate, useAction } from "../shared/ui";
import { labels, person } from "../shared/format";
import { Dashboard } from "../pages/Dashboard";
import {
  Drivers,
  OrderDetail,
  Orders,
  UserDetail,
  Users as UsersPage,
  VehicleDetail,
  Vehicles,
  WarehousePage,
} from "../pages/Registry";
import { Planning } from "../pages/Planning";
import { RouteDetail, RoutesPage } from "../pages/Routes";
function Brand() {
  return (
    <span className="brand">
      <img src="/mark.svg" alt="" width="34" height="34" />
      <span>RouteFlow</span>
    </span>
  );
}
function Login({ expired }: { expired: boolean }) {
  const [visible, set] = useState(false),
    task = useAction();
  return (
    <main className="login">
      <header>
        <Brand />
      </header>
      <section className="login-panel">
        <div className="login-heading">
          <span className="login-icon">
            <Waypoints size={24} />
          </span>
          <h1>Вход в RouteFlow</h1>
          <p>Рабочее пространство службы доставки</p>
        </div>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            const d = new FormData(e.currentTarget);
            void task.run(
              () =>
                api.login({
                  email: String(d.get("email")).trim(),
                  password: String(d.get("password")),
                }),
              setSession,
              false,
            );
          }}
        >
          {expired && <p role="status">Сессия завершена. Войдите снова.</p>}
          <Field
            label="Электронная почта"
            type="email"
            name="email"
            autoComplete="username"
            placeholder="name@company.ru"
          />
          <div className="password">
            <Field
              label="Пароль"
              type={visible ? "text" : "password"}
              name="password"
              autoComplete="current-password"
            />
            <button
              type="button"
              className="icon"
              aria-label={visible ? "Скрыть пароль" : "Показать пароль"}
              onClick={() => set(!visible)}
            >
              {visible ? <EyeOff size={17} /> : <Eye size={17} />}
            </button>
          </div>
          <ErrorBox error={task.error} />
          <button className="primary" disabled={task.busy}>
            {task.busy ? "Выполняется вход…" : "Войти"}
            <ArrowRight size={16} />
          </button>
        </form>
      </section>
    </main>
  );
}
const nav = [
  { path: "/", label: "Обзор", icon: LayoutDashboard },
  { path: "/orders", label: "Заказы", icon: Boxes },
  { path: "/planning", label: "Оптимизация", icon: Waypoints },
  { path: "/routes", label: "Маршруты", icon: RouteIcon },
  { path: "/vehicles", label: "Автомобили", icon: Truck },
  { path: "/drivers", label: "Водители", icon: UserRound },
  { path: "/warehouse", label: "Склад", icon: Warehouse },
  { path: "/users", label: "Пользователи", icon: Users },
];
function Workspace({ me }: { me: UserDto }) {
  const driver = me.role === "Driver",
    admin = me.role === "Administrator",
    [collapsed, setCollapsed] = useState(false),
    [menu, setMenu] = useState(false),
    toggle = useRef<HTMLButtonElement>(null),
    dismiss = useRef<HTMLButtonElement>(null),
    location = useLocation(),
    navigate = useNavigate();
  const items = driver
      ? nav.filter((n) => n.path === "/routes")
      : nav.filter((n) => n.path !== "/users" || admin),
    section =
      items.find((n) => n.path === "/" + location.pathname.split("/")[1])
        ?.label ?? "Обзор";
  useEffect(() => {
    document.title = section + " · RouteFlow";
  }, [section]);
  useEffect(() => {
    if (!menu) return;
    dismiss.current?.focus();
    const opener = toggle.current;
    const breakpoint = window.matchMedia("(min-width: 901px)");
    function resize() { if (breakpoint.matches) setMenu(false); }
    function esc(e: KeyboardEvent) {
      if (e.key === "Escape") setMenu(false);
    }
    window.addEventListener("keydown", esc);
    breakpoint.addEventListener("change", resize);
    return () => {
      window.removeEventListener("keydown", esc);
      breakpoint.removeEventListener("change", resize);
      opener?.focus();
    };
  }, [menu]);
  const logout = () => {
    setSession(null);
    navigate("/", { replace: true });
  };
  return (
    <div
      className={
        "shell " +
        (collapsed ? "collapsed " : "") +
        (menu ? "menu-open " : "") +
        (driver ? "driver-shell" : "")
      }
    >
      <a className="skip" href="#content">
        К содержимому
      </a>
      {!driver && (
        <>
          <aside className="sidebar" id="workspace-navigation">
            <div className="brand-row">
              <Link
                aria-label="RouteFlow, обзор"
                to="/"
                onClick={() => setMenu(false)}
              >
                <Brand />
              </Link>
              <button
                className="mobile-only icon"
                aria-label="Закрыть меню"
                ref={dismiss}
                onClick={() => setMenu(false)}
              >
                <X />
              </button>
            </div>
            <nav aria-label="Основная навигация">
              {items.map(({ path, label, icon: Icon }, i) => (
                <NavLink
                  key={path}
                  to={path}
                  end={path === "/"}
                  title={label}
                  aria-label={label}
                  className={({ isActive }) =>
                    (isActive ? "active " : "") +
                    (i === 4 || i === 7 ? "group-start" : "")
                  }
                  onClick={() => setMenu(false)}
                >
                  <Icon size={18} />
                  <span>{label}</span>
                </NavLink>
              ))}
            </nav>
            <button
              className="collapse"
              aria-label={collapsed ? "Развернуть меню" : "Свернуть меню"}
              onClick={() => setCollapsed(!collapsed)}
            >
              {collapsed ? (
                <PanelLeftOpen size={18} />
              ) : (
                <PanelLeftClose size={18} />
              )}
              <span>Свернуть меню</span>
            </button>
          </aside>
          {menu && (
            <button
              className="scrim"
              aria-label="Закрыть навигацию"
              onClick={() => setMenu(false)}
            />
          )}
        </>
      )}
      <div className="work" inert={menu}>
        <header className="topbar">
          {driver ? (
            <Brand />
          ) : (
            <>
              <button
                className="mobile-only icon"
                aria-label="Открыть меню"
                ref={toggle}
                aria-controls="workspace-navigation"
                aria-expanded={menu}
                onClick={() => setMenu(true)}
              >
                <Menu size={20} />
              </button>
              <span className="crumb">
                Рабочее пространство <ChevronRight size={14} />
                <b>{section}</b>
              </span>
            </>
          )}
          <div className="account">
            <span className="avatar">
              {me.firstName[0]}
              {me.lastName[0]}
            </span>
            <div>
              <b>{person(me)}</b>
              <small>{labels[me.role]}</small>
            </div>
            <button
              className="icon"
              aria-label="Выйти из аккаунта"
              title="Выйти из аккаунта"
              onClick={logout}
            >
              <LogOut size={17} />
            </button>
          </div>
        </header>
        <main id="content" className="content">
          {location.pathname === "/" && (
            <div className="context-date">
              <CalendarDays size={14} />
              {new Date().toLocaleDateString("ru-RU", {
                weekday: "long",
                day: "numeric",
                month: "long",
              })}
            </div>
          )}
          <Routes>
            {!driver && (
              <>
                <Route path="/" element={<Dashboard />} />
                <Route path="/orders" element={<Orders />} />
                <Route path="/orders/:id" element={<OrderDetail />} />
                <Route path="/planning" element={<Planning />} />
                <Route path="/vehicles" element={<Vehicles />} />
                <Route path="/vehicles/:id" element={<VehicleDetail />} />
                <Route path="/drivers" element={<Drivers />} />
                <Route
                  path="/warehouse"
                  element={<WarehousePage admin={admin} />}
                />
              </>
            )}
            {admin && (
              <>
                <Route path="/users" element={<UsersPage />} />
                <Route path="/users/:id" element={<UserDetail me={me} />} />
              </>
            )}
            <Route path="/routes" element={<RoutesPage driver={driver} />} />
            <Route path="/routes/:id" element={<RouteDetail me={me} />} />
            <Route
              path="*"
              element={<Navigate to={driver ? "/routes" : "/"} replace />}
            />
          </Routes>
        </main>
      </div>
    </div>
  );
}
export function App() {
  const [auth, setAuth] = useState(session),
    [expired, setExpired] = useState(false);
  useEffect(() => {
    const update = () => {
      const next = session();
      setAuth(next);
      setExpired(!next && !!auth);
    };
    window.addEventListener("sessionchange", update);
    const timer = auth
      ? setTimeout(
          () => setSession(null),
          Math.max(0, Date.parse(auth.expiresAt) - Date.now()),
        )
      : undefined;
    return () => {
      window.removeEventListener("sessionchange", update);
      clearTimeout(timer);
    };
  }, [auth]);
  const me = useData(["me"], api.me, !!auth);
  if (!auth) return <Login expired={expired} />;
  return (
    <Gate queries={[me]}>
      {me.data && <Workspace key={me.data.id} me={me.data} />}
    </Gate>
  );
}

import { useEffect, useMemo, useState } from "react";
import {
  MapContainer,
  Marker,
  Polyline,
  TileLayer,
  Tooltip,
  useMap,
  useMapEvents,
  ZoomControl,
} from "react-leaflet";
import L from "leaflet";
import { useQueries } from "@tanstack/react-query";
import { LocateFixed, Warehouse } from "lucide-react";
import { api } from "../api/client";
import type { Coordinate } from "../api/contracts";
import { ErrorBox } from "./ui";
import "leaflet/dist/leaflet.css";
export interface MapStop extends Coordinate {
  key: string;
  label: string;
  number?: number;
}
export interface Line {
  key: string;
  title: string;
  stops: MapStop[];
  routeId?: number;
  points?: Coordinate[];
}
const colors = [
  "#525fdf",
  "#00796b",
  "#b85b19",
  "#9040ad",
  "#17719a",
  "#ad3c5a",
];
export const lineColor = (index: number) => colors[index % colors.length];
const pair = (c: Coordinate): L.LatLngTuple => [c.latitude, c.longitude];
export const fromGeo = (coords: number[][]): L.LatLngTuple[] =>
  coords.map(([lon, lat]) => [lat, lon]);
function Controls({
  bounds,
  focus,
  pick,
  refit,
}: {
  bounds: string;
  focus: string;
  pick?: (c: Coordinate) => void;
  refit: number;
}) {
  const map = useMapEvents({
    click: (e) => pick?.({ latitude: e.latlng.lat, longitude: e.latlng.lng }),
  });
  useEffect(() => {
    const points = JSON.parse(bounds) as L.LatLngTuple[];
    if (points.length)
      map.fitBounds(L.latLngBounds(points), {
        padding: [36, 36],
        maxZoom: 15,
        animate: false,
      });
  }, [bounds, map, refit]);
  useEffect(() => {
    if (focus) map.panTo(JSON.parse(focus), { animate: false });
  }, [focus, map]);
  useEffect(() => {
    const observer = new ResizeObserver(() => map.invalidateSize());
    observer.observe(map.getContainer());
    return () => observer.disconnect();
  }, [map]);
  return null;
}
function Tiles() {
  const [failed, setFailed] = useState(false),
    [retry, setRetry] = useState(0);
  const map = useMap();
  useEffect(() => {
    map.zoomControl?.remove();
  }, [map]);
  return (
    <>
      <TileLayer
        key={retry}
        url={
          import.meta.env.VITE_TILE_URL ||
          "https://tile.openstreetmap.org/{z}/{x}/{y}.png"
        }
        attribution={
          import.meta.env.VITE_TILE_ATTRIBUTION ||
          '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }
        eventHandlers={{ tileerror: () => setFailed(true) }}
      />
      {failed && (
        <div className="tile-warning">
          Подложка карты недоступна{" "}
          <button
            type="button"
            onClick={() => {
              setFailed(false);
              setRetry((v) => v + 1);
            }}
          >
            Повторить
          </button>
        </div>
      )}
    </>
  );
}
export function RouteMap({
  depot,
  lines = [],
  focus,
  onFocus,
  selected,
  onSelect,
  pick,
}: {
  depot?: Coordinate | null;
  lines?: Line[];
  focus?: string;
  onFocus?: (id: string) => void;
  selected?: string;
  onSelect?: (id: string) => void;
  pick?: (c: Coordinate) => void;
}) {
  const [refit, setRefit] = useState(0);
  const results = useQueries({
    queries: lines.map((line) => ({
      queryKey: line.routeId
        ? ["geometry", line.routeId]
        : ["previewGeometry", line.points ?? []],
      queryFn: () =>
        line.routeId
          ? api.routes.geometry(line.routeId)
          : api.geometry(line.points!),
      enabled: !!(line.routeId || line.points),
      staleTime: Infinity,
      retry: false,
    })),
  });
  const shapes = results.map((q) =>
    q.data ? fromGeo(q.data.coordinates) : [],
  );
  const first = shapes.find((s) => s.length)?.[0];
  const warehouse = depot ? pair(depot) : first;
  const visible = lines
    .map((l, i) => ({ l, i }))
    .filter(({ l }) => !selected || selected === l.key);
  const points = visible.flatMap(({ l, i }) => [
    ...l.stops.map(pair),
    ...shapes[i],
  ]);
  const focused = lines.flatMap((l) => l.stops).find((s) => s.key === focus);
  const depotIcon = useMemo(
    () =>
      L.divIcon({
        className: "depot-pin",
        html: "<span>С</span>",
        iconSize: [28, 28],
        iconAnchor: [14, 14],
      }),
    [],
  );
  return (
    <div className="map-block">
      <div className="map-stage">
        <MapContainer
          center={[55.75, 37.62]}
          zoom={10}
          fadeAnimation={false}
          zoomAnimation={false}
          zoomControl={false}
          scrollWheelZoom={false}
          attributionControl={true}
        >
          <Tiles />
          <ZoomControl
            position="bottomright"
            zoomInTitle="Приблизить"
            zoomOutTitle="Отдалить"
          />
          <Controls
            bounds={JSON.stringify(warehouse ? [warehouse, ...points] : points)}
            focus={focused ? JSON.stringify(pair(focused)) : ""}
            pick={pick}
            refit={refit}
          />
          {warehouse && (
            <Marker position={warehouse} icon={depotIcon} title="Склад">
              <Tooltip>Склад</Tooltip>
            </Marker>
          )}
          {lines.map((l, i) => (
            <Layer
              key={l.key}
              line={l}
              shape={shapes[i]}
              color={lineColor(i)}
              dim={!!selected && selected !== l.key}
              focus={focus}
              onFocus={onFocus}
              onSelect={onSelect}
            />
          ))}
        </MapContainer>
        <button
          type="button"
          className="map-fit icon"
          aria-label="Показать все точки"
          onClick={() => {
            onSelect?.("");
            setRefit((v) => v + 1);
          }}
        >
          <LocateFixed size={18} />
        </button>
      </div>
      {results.map((q, i) =>
        q.isError ? (
          <ErrorBox
            key={lines[i].key}
            error={q.error}
            retry={() => q.refetch()}
          />
        ) : null,
      )}
      {(warehouse || lines.length > 0) && (
        <div className="legend">
          {warehouse && (
            <span>
              <Warehouse size={14} />
              Склад
            </span>
          )}
          {lines.map((l, i) =>
            onSelect ? (
              <button
                type="button"
                key={l.key}
                aria-pressed={selected === l.key}
                onClick={() => onSelect(selected === l.key ? "" : l.key)}
              >
                <i style={{ background: lineColor(i) }} />
                {l.title}
              </button>
            ) : (
              <span key={l.key}>
                <i style={{ background: lineColor(i) }} />
                {l.title}
              </span>
            ),
          )}
        </div>
      )}
    </div>
  );
}
function Layer({
  line,
  shape,
  color,
  dim,
  focus,
  onFocus,
  onSelect,
}: {
  line: Line;
  shape: L.LatLngTuple[];
  color: string;
  dim: boolean;
  focus?: string;
  onFocus?: (s: string) => void;
  onSelect?: (s: string) => void;
}) {
  return (
    <>
      {shape.length > 0 && (
        <Polyline
          positions={shape}
          pathOptions={{
            color,
            opacity: dim ? 0.24 : 0.9,
            weight: dim ? 3 : 5,
          }}
          eventHandlers={{ click: () => onSelect?.(line.key) }}
        />
      )}
      {!dim &&
        line.stops.map((s) => (
          <Marker
            key={s.key}
            title={s.label}
            position={pair(s)}
            icon={L.divIcon({
              className: "stop-pin" + (s.key === focus ? " focused" : ""),
              html:
                '<span style="background:' +
                color +
                '">' +
                (s.number ?? "•") +
                "</span>",
              iconSize: [24, 24],
              iconAnchor: [12, 12],
            })}
            eventHandlers={{
              click: () => {
                onSelect?.(line.key);
                onFocus?.(s.key);
              },
            }}
          >
            <Tooltip permanent={s.key === focus} key={String(s.key === focus)}>
              {s.label}
            </Tooltip>
          </Marker>
        ))}
    </>
  );
}

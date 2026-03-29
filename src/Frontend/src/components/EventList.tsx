import clsx from "clsx";
import type { EventDto, EventSearchFilters } from "../types/events";

type EventListProps = {
  events: EventDto[];
  filters: EventSearchFilters;
  isLoading: boolean;
  error: string | null;
  onRefresh: () => void;
  onFiltersChange: (filters: EventSearchFilters) => void;
  onClearFilters: () => void;
};

export function EventList({
  events,
  filters,
  isLoading,
  error,
  onRefresh,
  onFiltersChange,
  onClearFilters
}: EventListProps) {
  const hasActiveFilters = Object.values(filters).some((value) => value && value.trim() !== "");

  return (
    <section className="panel p-6">
      <div className="mb-6 flex items-center justify-between gap-4">
        <div>
          <p className="font-display text-2xl font-semibold text-ink">Eventos publicados</p>
          <p className="text-sm text-slate-600">
            Busca por nombre, ubicacion, estado, rango de fechas o zona con respuesta rapida apoyada por cache.
          </p>
        </div>
        <button type="button" className="button-secondary" onClick={onRefresh}>
          Actualizar lista
        </button>
      </div>

      <div className="mb-6 rounded-[28px] border border-slate-200 bg-mist/60 p-4">
        <div className="mb-4 flex items-center justify-between gap-3">
          <div>
            <p className="font-display text-xl font-semibold text-ink">Busqueda avanzada</p>
            <p className="text-sm text-slate-600">
              Combina criterios para encontrar eventos publicados sin salir de la vista principal.
            </p>
          </div>
          <button type="button" className="button-secondary" onClick={onClearFilters}>
            Limpiar filtros
          </button>
        </div>

        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          <div>
            <label className="label" htmlFor="filter-name">
              Nombre
            </label>
            <input
              id="filter-name"
              className="field"
              value={filters.name ?? ""}
              onChange={(event) => onFiltersChange({ ...filters, name: event.target.value })}
              placeholder="Ultra, Festival, Conferencia..."
            />
          </div>

          <div>
            <label className="label" htmlFor="filter-location">
              Ubicacion
            </label>
            <input
              id="filter-location"
              className="field"
              value={filters.location ?? ""}
              onChange={(event) => onFiltersChange({ ...filters, location: event.target.value })}
              placeholder="Bogota, Medellin, Ciudad de Mexico..."
            />
          </div>

          <div>
            <label className="label" htmlFor="filter-status">
              Estado
            </label>
            <select
              id="filter-status"
              className="field"
              value={filters.status ?? ""}
              onChange={(event) => onFiltersChange({ ...filters, status: event.target.value })}
            >
              <option value="">Todos</option>
              <option value="Published">Publicado</option>
              <option value="Draft">Borrador</option>
              <option value="Cancelled">Cancelado</option>
            </select>
          </div>

          <div>
            <label className="label" htmlFor="filter-from-date">
              Fecha desde
            </label>
            <input
              id="filter-from-date"
              type="datetime-local"
              className="field"
              value={filters.fromDate ?? ""}
              onChange={(event) => onFiltersChange({ ...filters, fromDate: event.target.value })}
            />
          </div>

          <div>
            <label className="label" htmlFor="filter-to-date">
              Fecha hasta
            </label>
            <input
              id="filter-to-date"
              type="datetime-local"
              className="field"
              value={filters.toDate ?? ""}
              onChange={(event) => onFiltersChange({ ...filters, toDate: event.target.value })}
            />
          </div>

          <div>
            <label className="label" htmlFor="filter-zone-name">
              Zona
            </label>
            <input
              id="filter-zone-name"
              className="field"
              value={filters.zoneName ?? ""}
              onChange={(event) => onFiltersChange({ ...filters, zoneName: event.target.value })}
              placeholder="VIP, General, Platinum..."
            />
          </div>
        </div>

        <div className="mt-4 text-sm text-slate-600">
          {hasActiveFilters
            ? `Filtros activos. Resultados encontrados: ${events.length}.`
            : "Sin filtros activos. Mostrando el listado completo."}
        </div>
      </div>

      {isLoading ? (
        <div className="grid gap-3">
          {Array.from({ length: 3 }).map((_, index) => (
            <div
              key={index}
              className="h-28 animate-pulse rounded-3xl border border-slate-200/60 bg-slate-100/70"
            />
          ))}
        </div>
      ) : null}

      {!isLoading && error ? (
        <div className="rounded-3xl border border-ember/25 bg-ember/10 p-4 text-sm text-ember">
          {error}
        </div>
      ) : null}

      {!isLoading && !error && events.length === 0 ? (
        <div className="rounded-3xl border border-dashed border-slate-300 p-8 text-center text-sm text-slate-600">
          {hasActiveFilters
            ? "No hay eventos que coincidan con los criterios de busqueda."
            : "Todavia no hay eventos. Crea el primero desde el formulario."}
        </div>
      ) : null}

      {!isLoading && !error ? (
        <div className="grid gap-4">
          {events.map((event) => (
            <article
              key={event.id}
              className="rounded-[28px] border border-slate-200 bg-white p-5 transition hover:-translate-y-0.5 hover:border-ocean/40"
            >
              <div className="mb-4 flex flex-wrap items-start justify-between gap-3">
                <div>
                  <p className="font-display text-xl font-semibold text-ink">{event.name}</p>
                  <p className="mt-1 text-sm text-slate-600">
                    {new Date(event.date).toLocaleString()} - {event.location}
                  </p>
                </div>
                <span
                  className={clsx(
                    "rounded-full px-3 py-1 text-xs font-semibold uppercase tracking-[0.18em]",
                    event.status.toLowerCase() === "published"
                      ? "bg-ocean/10 text-ocean"
                      : "bg-canary/30 text-ink"
                  )}
                >
                  {event.status}
                </span>
              </div>

              <div className="grid gap-3 md:grid-cols-2">
                {event.zones.map((zone) => (
                  <div key={zone.id} className="rounded-2xl bg-mist p-4">
                    <p className="font-semibold text-ink">{zone.name}</p>
                    <p className="mt-1 text-sm text-slate-600">
                      Capacidad {zone.capacity} - ${zone.price.toFixed(2)}
                    </p>
                  </div>
                ))}
              </div>
            </article>
          ))}
        </div>
      ) : null}
    </section>
  );
}

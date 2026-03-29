import { zodResolver } from "@hookform/resolvers/zod";
import { useEffect, useMemo, useState } from "react";
import { useFieldArray, useForm } from "react-hook-form";
import { EventList } from "../components/EventList";
import { apiClient, setApiToken } from "../lib/apiClient";
import {
  createEventSchema,
  type CreateEventFormInput,
  type CreateEventFormValues
} from "../schemas/createEventSchema";
import type { EventDto, EventSearchFilters } from "../types/events";

const defaultValues: CreateEventFormInput = {
  name: "",
  date: "",
  location: "",
  zones: [
    { name: "VIP", price: 120, capacity: 50 },
    { name: "General", price: 45, capacity: 200 }
  ]
};

export function CreateEventPage() {
  const [events, setEvents] = useState<EventDto[]>([]);
  const [filters, setFilters] = useState<EventSearchFilters>({ status: "Published" });
  const [isLoadingEvents, setIsLoadingEvents] = useState(true);
  const [eventsError, setEventsError] = useState<string | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const {
    register,
    control,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting }
  } = useForm<CreateEventFormInput, unknown, CreateEventFormValues>({
    resolver: zodResolver(createEventSchema),
    defaultValues
  });

  const { fields, append, remove } = useFieldArray({
    control,
    name: "zones"
  });

  const stats = useMemo(
    () => [
      { label: "API", value: apiClient.baseURL },
      { label: "Eventos cargados", value: String(events.length) },
      { label: "Flujo", value: "Crear -> Publicar -> Notificar" }
    ],
    [events.length]
  );

  useEffect(() => {
    setApiToken(import.meta.env.VITE_DEMO_JWT ?? "");
  }, []);

  useEffect(() => {
    void loadEvents();
  }, [filters]);

  const loadEvents = async () => {
    setIsLoadingEvents(true);
    setEventsError(null);

    try {
      const result = await apiClient.getEvents(filters);
      setEvents(result);
    } catch (error) {
      setEventsError(extractError(error, "No se pudieron cargar los eventos."));
    } finally {
      setIsLoadingEvents(false);
    }
  };

  const onSubmit = handleSubmit(async (values) => {
    setSubmitError(null);
    setSuccessMessage(null);

    try {
      const created = await apiClient.createEvent(values);
      setSuccessMessage(`Evento \"${created.name}\" creado correctamente.`);
      reset(defaultValues);
      await loadEvents();
    } catch (error) {
      setSubmitError(extractError(error, "No se pudo crear el evento."));
    }
  });

  return (
    <main className="mx-auto min-h-screen max-w-[1440px] px-4 py-6 sm:px-6 lg:px-8">
      <section className="mb-6 overflow-hidden rounded-[36px] border border-white/70 bg-ink px-6 py-8 text-white shadow-halo sm:px-8">
        <div className="grid gap-8 lg:grid-cols-[1.3fr_0.8fr]">
          <div>
            <p className="mb-4 inline-flex rounded-full bg-white/10 px-4 py-1 text-xs font-semibold uppercase tracking-[0.22em] text-canary">
              Plataforma de eventos
            </p>
            <h1 className="font-display text-4xl font-semibold leading-tight sm:text-5xl">
              Registro de eventos con validacion, cache y notificaciones asincronas.
            </h1>
          </div>

          <div className="grid gap-3">
            {stats.map((stat) => (
              <div key={stat.label} className="rounded-[24px] border border-white/10 bg-white/5 p-4">
                <p className="text-xs uppercase tracking-[0.18em] text-white/60">{stat.label}</p>
                <p className="mt-2 font-display text-lg font-semibold text-white">{stat.value}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      <div className="grid gap-6 xl:grid-cols-[0.9fr_1.1fr]">
        <div className="grid gap-6">
          <section className="panel p-6">
            <div className="mb-6">
              <p className="font-display text-2xl font-semibold text-ink">Registrar evento</p>
              <p className="mt-2 text-sm text-slate-600">
                Completa la informacion principal y agrega zonas con precio y capacidad.
              </p>
            </div>

            <form className="grid gap-5" onSubmit={onSubmit}>
              <div>
                <label className="label" htmlFor="name">
                  Nombre del evento
                </label>
                <input id="name" className="field" placeholder="Lanzamiento de verano" {...register("name")} />
                <FieldError message={errors.name?.message} />
              </div>

              <div className="grid gap-5 md:grid-cols-2">
                <div>
                  <label className="label" htmlFor="date">
                    Fecha
                  </label>
                  <input id="date" type="datetime-local" className="field" {...register("date")} />
                  <FieldError message={errors.date?.message} />
                </div>

                <div>
                  <label className="label" htmlFor="location">
                    Ubicacion
                  </label>
                  <input id="location" className="field" placeholder="Bogota" {...register("location")} />
                  <FieldError message={errors.location?.message} />
                </div>
              </div>

              <div className="rounded-[28px] border border-slate-200 bg-mist/70 p-4 sm:p-5">
                <div className="mb-4 flex items-center justify-between gap-3">
                  <div>
                    <p className="font-display text-xl font-semibold text-ink">Zonas</p>
                    <p className="text-sm text-slate-600">
                      Cada zona debe tener nombre, precio mayor o igual a cero y capacidad mayor que cero.
                    </p>
                  </div>
                  <button
                    type="button"
                    className="button-secondary"
                    onClick={() => append({ name: "", price: 0, capacity: 1 })}
                  >
                    Agregar zona
                  </button>
                </div>

                <div className="grid gap-4">
                  {fields.map((field, index) => (
                    <div key={field.id} className="rounded-[24px] border border-white/70 bg-white p-4">
                      <div className="mb-4 flex items-center justify-between gap-3">
                        <p className="font-semibold text-ink">Zona {index + 1}</p>
                        {fields.length > 1 ? (
                          <button type="button" className="button-secondary" onClick={() => remove(index)}>
                            Quitar
                          </button>
                        ) : null}
                      </div>

                      <div className="grid gap-4 md:grid-cols-[1.3fr_0.7fr_0.7fr]">
                        <div>
                          <label className="label" htmlFor={`zone-name-${index}`}>
                            Nombre
                          </label>
                          <input
                            id={`zone-name-${index}`}
                            className="field"
                            placeholder="VIP"
                            {...register(`zones.${index}.name`)}
                          />
                          <FieldError message={errors.zones?.[index]?.name?.message} />
                        </div>

                        <div>
                          <label className="label" htmlFor={`zone-price-${index}`}>
                            Precio
                          </label>
                          <input
                            id={`zone-price-${index}`}
                            type="number"
                            step="0.01"
                            min="0"
                            className="field"
                            {...register(`zones.${index}.price`)}
                          />
                          <FieldError message={errors.zones?.[index]?.price?.message} />
                        </div>

                        <div>
                          <label className="label" htmlFor={`zone-capacity-${index}`}>
                            Capacidad
                          </label>
                          <input
                            id={`zone-capacity-${index}`}
                            type="number"
                            min="1"
                            className="field"
                            {...register(`zones.${index}.capacity`)}
                          />
                          <FieldError message={errors.zones?.[index]?.capacity?.message} />
                        </div>
                      </div>
                    </div>
                  ))}
                </div>

                <FieldError message={errors.zones?.message} />
              </div>

              {submitError ? (
                <div className="rounded-3xl border border-ember/25 bg-ember/10 p-4 text-sm text-ember">
                  {submitError}
                </div>
              ) : null}

              {successMessage ? (
                <div className="rounded-3xl border border-ocean/25 bg-ocean/10 p-4 text-sm text-ocean">
                  {successMessage}
                </div>
              ) : null}

              <div className="flex flex-wrap items-center gap-3">
                <button type="submit" className="button-primary" disabled={isSubmitting}>
                  {isSubmitting ? "Guardando evento..." : "Guardar evento"}
                </button>
                <button type="button" className="button-secondary" onClick={() => reset(defaultValues)}>
                  Limpiar formulario
                </button>
              </div>
            </form>
          </section>
        </div>

        <EventList
          events={events}
          filters={filters}
          isLoading={isLoadingEvents}
          error={eventsError}
          onClearFilters={() => {
            setFilters({ status: "Published" });
          }}
          onFiltersChange={(nextFilters) => {
            setFilters(nextFilters);
          }}
          onRefresh={() => {
            void loadEvents();
          }}
        />
      </div>
    </main>
  );
}

function FieldError({ message }: { message?: string }) {
  if (!message) {
    return null;
  }

  return <p className="mt-2 text-sm text-ember">{message}</p>;
}

function extractError(error: unknown, fallback: string) {
  if (typeof error === "object" && error && "response" in error) {
    const response = (error as { response?: { data?: unknown; status?: number } }).response;
    const payload = response?.data;

    if (typeof payload === "string") {
      return payload;
    }

    if (payload && typeof payload === "object") {
      const problem = payload as {
        title?: string;
        detail?: string;
        errors?: Record<string, string[]>;
      };

      const validationMessage = problem.errors
        ? Object.values(problem.errors).flat().join(" ")
        : "";

      return validationMessage || problem.detail || problem.title || fallback;
    }
  }

  if (error instanceof Error) {
    return error.message;
  }

  return fallback;
}

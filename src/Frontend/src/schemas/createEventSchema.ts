import { z } from "zod";

export const createZoneSchema = z.object({
  name: z.string().trim().min(1, "El nombre de la zona es obligatorio"),
  price: z.coerce.number().min(0, "El precio debe ser mayor o igual a 0"),
  capacity: z.coerce
    .number()
    .int("La capacidad debe ser un numero entero")
    .positive("La capacidad debe ser mayor que 0")
});

export const createEventSchema = z.object({
  name: z.string().trim().min(1, "El nombre del evento es obligatorio"),
  date: z
    .string()
    .trim()
    .min(1, "La fecha del evento es obligatoria")
    .refine((value) => !Number.isNaN(Date.parse(value)), "La fecha debe ser valida")
    .refine((value) => new Date(value).getTime() > Date.now(), "La fecha del evento debe ser futura"),
  location: z.string().trim().min(1, "La ubicacion es obligatoria"),
  zones: z.array(createZoneSchema).min(1, "Agrega al menos una zona")
});

export type CreateEventFormInput = z.input<typeof createEventSchema>;
export type CreateEventFormValues = z.output<typeof createEventSchema>;

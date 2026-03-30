import { describe, expect, it } from "vitest";
import { createEventSchema } from "../createEventSchema";

describe("createEventSchema", () => {
  it("valida un formulario correcto", () => {
    const result = createEventSchema.safeParse({
      name: "Festival de primavera",
      date: new Date(Date.now() + 86_400_000).toISOString(),
      location: "Bogota",
      zones: [{ name: "VIP", price: 120, capacity: 50 }]
    });

    expect(result.success).toBe(true);
  });

  it("rechaza fecha pasada y lista vacia de zonas", () => {
    const result = createEventSchema.safeParse({
      name: "Evento vencido",
      date: new Date(Date.now() - 86_400_000).toISOString(),
      location: "Bogota",
      zones: []
    });

    expect(result.success).toBe(false);

    if (!result.success) {
      const messages = result.error.issues.map((issue) => issue.message);
      expect(messages).toContain("La fecha del evento debe ser futura");
      expect(messages).toContain("Agrega al menos una zona");
    }
  });
});

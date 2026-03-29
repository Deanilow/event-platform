import axios from "axios";
import type { CreateEventInput, EventDto, EventSearchFilters } from "../types/events";

const baseURL = import.meta.env.VITE_API_URL ?? "http://localhost:8080";

const api = axios.create({
  baseURL,
  headers: {
    "Content-Type": "application/json"
  }
});

let authToken = import.meta.env.VITE_DEMO_JWT ?? "";

export const setApiToken = (token: string) => {
  authToken = token;
};

api.interceptors.request.use((config) => {
  if (authToken) {
    config.headers.Authorization = `Bearer ${authToken}`;
  }

  return config;
});

export const apiClient = {
  baseURL,
  async getEvents(filters: EventSearchFilters = {}) {
    const response = await api.get<EventDto[]>("/events", {
      params: {
        name: filters.name || undefined,
        location: filters.location || undefined,
        status: filters.status || undefined,
        fromDate: filters.fromDate || undefined,
        toDate: filters.toDate || undefined,
        zoneName: filters.zoneName || undefined
      }
    });
    return response.data;
  },
  async createEvent(payload: CreateEventInput) {
    const response = await api.post<EventDto>("/events", payload);
    return response.data;
  }
};

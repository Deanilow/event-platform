const STORAGE_KEY = "event-platform-demo-jwt";

export const getInitialToken = () =>
  localStorage.getItem(STORAGE_KEY) ?? import.meta.env.VITE_DEMO_JWT ?? "";

export const saveToken = (token: string) => {
  localStorage.setItem(STORAGE_KEY, token);
};

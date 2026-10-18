import axios, { AxiosError } from "axios";

export class ApiError extends Error {
  status?: number;
  constructor(message: string, status?: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
  }
}

const api = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || "",
  timeout: 20000,
});

api.interceptors.response.use(
  (res) => {
    const body = res.data;
    if (body && typeof body === "object" && "success" in body && body.success === false) {
      throw new ApiError(body.message || "数据加载失败", res.status);
    }
    return res;
  },
  (err: AxiosError<{ success?: boolean; message?: string }>) => {
    const message = err.response?.data?.message;
    if (import.meta.env.DEV) {
      console.error(err);
    }
    throw new ApiError(message || "数据加载失败", err.response?.status);
  }
);

export type QueryParams = Record<string, string | number | null | undefined>;

function cleanParams(params?: QueryParams) {
  if (!params) return undefined;
  const out: Record<string, string | number> = {};
  for (const [key, value] of Object.entries(params)) {
    if (value === null || value === undefined || value === "") continue;
    out[key] = value;
  }
  return out;
}

export async function getData<T>(path: string, params?: QueryParams): Promise<T> {
  const res = await api.get(path, { params: cleanParams(params) });
  return res.data.data as T;
}

export async function postData<T>(path: string, body?: unknown): Promise<T> {
  const res = await api.post(path, body);
  return res.data.data as T;
}

export default api;

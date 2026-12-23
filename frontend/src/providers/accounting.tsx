"use client";
import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import {
  QueryClient,
  QueryClientProvider,
  useQuery,
  useMutation,
  useQueryClient,
} from "@tanstack/react-query";
import { Toaster, toast } from "sonner";
import { create } from "zustand";
import { persist } from "zustand/middleware";
import type { Operation, Operations } from "@/lib/soap/generated/contracts";
import { ApiError, type ErrorData } from "@/lib/soap/errors";
import type { Principal } from "@/lib/auth/permissions";
import type { Accent } from "@/lib/theme";
export type BrowserSession = { user: Principal; csrf: string };
const Session = createContext<BrowserSession | null>(null);
export const ui = create<{
  collapsed: boolean;
  dark: boolean;
  accent: Accent;
  setAccent: (accent: Accent) => void;
  toggleSidebar: () => void;
  toggleTheme: () => void;
}>()(
  persist(
    (set) => ({
      collapsed: false,
      dark: false,
      accent: "green",
      setAccent: (accent) => set({ accent }),
      toggleSidebar: () => set((s) => ({ collapsed: !s.collapsed })),
      toggleTheme: () => set((s) => ({ dark: !s.dark })),
    }),
    {
      name: "accounting-ui",
      version: 1,
      skipHydration: true,
      migrate: (stored, version) => {
        const preferences = stored as Partial<{ collapsed: boolean; dark: boolean; accent: Accent }>;
        if (version === 0 && preferences?.accent === "blue") {
          return { ...preferences, accent: "green" as const };
        }
        return preferences;
      },
      partialize: (state) => ({ collapsed: state.collapsed, dark: state.dark, accent: state.accent }),
    },
  ),
);
export async function request<T>(url: string, data: unknown, csrf?: string): Promise<T> {
  const response = await fetch(url, {
    method: "POST",
    cache: "no-store",
    headers: {
      "Content-Type": "application/json",
      "x-accounting-request": "1",
      ...(csrf ? { "x-csrf-token": csrf } : {}),
    },
    body: JSON.stringify(data),
  });
  if (!response.ok) {
    const details = (await response.json().catch(() => ({
      code: "REQUEST_FAILED",
      message: "The request could not be completed.",
    }))) as ErrorData;
    if (response.status === 401 && url !== "/api/auth/login") location.replace("/login");
    throw new ApiError(response.status, details);
  }
  return response.json() as Promise<T>;
}
export function Providers({
  children,
  session = null,
}: {
  children: ReactNode;
  session?: BrowserSession | null;
}) {
  const [client] = useState(
    () =>
      new QueryClient({
        defaultOptions: {
          queries: { retry: false, staleTime: 15000, refetchOnWindowFocus: false },
          mutations: { retry: false },
        },
      }),
  );
  const dark = ui((s) => s.dark);
  const accent = ui((s) => s.accent);
  useEffect(() => {
    void ui.persist.rehydrate();
  }, []);
  useEffect(() => {
    document.documentElement.dataset.theme = dark ? "dark" : "light";
    document.documentElement.dataset.accent = accent;
  }, [dark, accent]);
  return (
    <Session.Provider value={session}>
      <QueryClientProvider client={client}>
        {children}
        <Toaster richColors position="top-right" />
      </QueryClientProvider>
    </Session.Provider>
  );
}
export function useSession() {
  const session = useContext(Session);
  if (!session) throw Error("Session provider is required");
  return session;
}
export const queryKey = (session: BrowserSession, operation: Operation, data: unknown) =>
  ["accounting", session.user.OrganizationId, session.user.UserId, operation, data] as const;
export function useAccounting<O extends Operation>(operation: O, data: unknown, enabled = true) {
  const session = useSession();
  return useQuery({
    queryKey: queryKey(session, operation, data),
    enabled,
    queryFn: () => request<Operations[O]["output"]>("/api/accounting/" + operation, data, session.csrf),
  });
}
export function useCommand() {
  const session = useSession(),
    client = useQueryClient();
  return useMutation({
    mutationFn: ({ op, data }: { op: Operation; data: unknown }) =>
      request<unknown>("/api/accounting/" + op, data, session.csrf),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: ["accounting", session.user.OrganizationId] });
      toast.success("Changes saved");
    },
  });
}

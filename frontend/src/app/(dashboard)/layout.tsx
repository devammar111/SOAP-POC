import { redirect } from "next/navigation";
import { requireSession, publicSession } from "@/lib/session/store";
import { ApiError } from "@/lib/soap/errors";
import { Providers } from "@/providers/accounting";
import { Shell } from "@/components/layout/shell";

export default async function Layout({ children }: { children: React.ReactNode }) {
  let session;
  try {
    session = publicSession(await requireSession());
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) redirect("/login");
    throw error;
  }
  return (
    <Providers session={session}>
      <Shell>{children}</Shell>
    </Providers>
  );
}

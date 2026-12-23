import { notFound } from "next/navigation";
import { modules, reports } from "@/features/records/catalog";
import { Records } from "@/features/records/workspace";
import { Reports } from "@/features/reports/reports";
import { Dashboard } from "@/features/dashboard/dashboard";
import { Profile } from "@/features/auth/profile";

export default async function Page({
  params,
}: {
  params: Promise<{ section: string; slug?: string[] }>;
}) {
  const { section, slug = [] } = await params;
  if (section === "dashboard" && !slug.length) return <Dashboard />;
  if (section === "settings" && !slug.length) return <Profile />;
  if (section === "ledger" && slug.length <= 1)
    return (
      <Reports
        title="General ledger"
        operation="GetGeneralLedgerReport"
        slug="general-ledger"
        accountId={slug[0]}
      />
    );
  if (section === "reports" && slug.length === 1 && Object.hasOwn(reports, slug[0])) {
    const report = reports[slug[0] as keyof typeof reports];
    return <Reports {...report} slug={slug[0]} />;
  }
  if (section === "payments" && slug[0] === "by-invoice" && slug.length === 2)
    return <Records module={modules.payments} invoiceId={slug[1]} />;
  const variant =
    slug[0] && Object.hasOwn(modules, section + "/" + slug[0]) ? section + "/" + slug[0] : section;
  if (Object.hasOwn(modules, variant)) {
    const config = modules[variant],
      remaining = variant === section ? slug : slug.slice(1);
    if (!remaining.length || (remaining.length === 1 && config.detail))
      return <Records key={variant + "/" + remaining.join("/")} module={config} id={remaining[0]} />;
  }
  notFound();
}

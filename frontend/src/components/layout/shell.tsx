"use client";
import Link from "next/link";
import { usePathname } from "next/navigation";
import {
  BookOpen,
  LayoutDashboard,
  BookOpenCheck,
  ReceiptText,
  ChartNoAxesCombined,
  Settings,
  Users,
  Menu,
  PanelLeftClose,
  Sun,
  Moon,
  ChevronDown,
  ChevronRight,
  LogOut,
  Building2,
  CalendarDays,
  CreditCard,
  FileText,
} from "lucide-react";
import { useState, type ReactNode } from "react";
import { request, ui, useSession } from "@/providers/accounting";
import { hasPermission } from "@/lib/auth/permissions";
import { operations } from "@/lib/soap/registry";
import { modules, reports } from "@/features/records/catalog";
import { toast } from "sonner";
import styles from "./shell.module.css";
const groups = [
  {
    id: "overview",
    title: "Overview",
    items: [["Dashboard", "/dashboard", "Authenticated", LayoutDashboard]],
  },
  {
    id: "accounting",
    title: "Accounting",
    items: [
      ["Chart of accounts", "/accounts", "Accounts.Read", BookOpenCheck],
      ["All vouchers", "/vouchers", "Vouchers.Read", ReceiptText],
      ["Approval queue", "/vouchers/approvals", "Vouchers.Approve", ReceiptText],
      ["General ledger", "/ledger", "Ledger.Read", BookOpen],
    ],
  },
  {
    id: "sales-purchases",
    title: "Sales & purchases",
    items: [
      ["Sales invoices", "/invoices/sales", "Invoices.Read", FileText],
      ["Purchase invoices", "/invoices/purchases", "Invoices.Read", FileText],
      ["Payments", "/payments", "Payments.Read", CreditCard],
      ["Customers", "/customers", "Customers.Read", Users],
      ["Suppliers", "/suppliers", "Suppliers.Read", Building2],
    ],
  },
  {
    id: "reports",
    title: "Reports",
    items: Object.entries(reports).map(
      ([slug, report]) =>
        [report.title, "/reports/" + slug, "Reports.Read", ChartNoAxesCombined] as const,
    ),
  },
  {
    id: "administration",
    title: "Administration",
    items: [
      ["Organizations", "/organizations", "Organizations.Manage", Building2],
      ["Users", "/users", "Users.Read", Users],
      ["Periods", "/accounting-periods", "AccountingPeriods.Read", CalendarDays],
      ["Account mappings", "/settings/mappings", "Settings.Read", Settings],
      ["Accounting settings", "/settings/accounting", "Settings.Read", Settings],
    ],
  },
] as const;

export function Shell({ children }: { children: ReactNode }) {
  const { user, csrf } = useSession(),
    pathname = usePathname();
  const { collapsed, dark, toggleSidebar, toggleTheme } = ui();
  const [openGroups, setOpenGroups] = useState<ReadonlySet<string>>(() => new Set());
  const toggleGroup = (id: string) => {
    setOpenGroups((current) => {
      const next = new Set(current);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  };
  const active = groups
    .flatMap((group) => [...group.items])
    .filter(([, href]) => pathname === href || pathname.startsWith(href + "/"))
    .sort((a, b) => b[1].length - a[1].length)[0];
  const section = pathname.split("/")[1];
  const title =
    active?.[0] ?? modules[section]?.title ?? (section === "settings" ? "Profile" : "Workspace");
  return (
    <div className={collapsed ? "workspace collapsed" : "workspace"}>
      <aside className="sidebar" id="workspace-navigation">
        <Link href="/dashboard" className="brand">
          <span className="brand-mark">
            <BookOpen size={18} />
          </span>
          <span>
            Accounting<small>Workspace</small>
          </span>
        </Link>
        <nav aria-label="Workspace navigation">
          {groups.map((group) => {
            const items = group.items.filter(([, , p]) => hasPermission(user, p));
            const expanded = openGroups.has(group.id);
            const linksId = "navigation-" + group.id;
            const Chevron = expanded ? ChevronDown : ChevronRight;
            return (
              items.length > 0 && (
                <div className="nav-group" key={group.id}>
                  <p>
                    <button
                      type="button"
                      className={styles.groupToggle}
                      aria-expanded={expanded}
                      aria-controls={linksId}
                      onClick={() => toggleGroup(group.id)}
                    >
                      {group.title}
                      <Chevron size={14} aria-hidden="true" />
                    </button>
                  </p>
                  <div id={linksId} className={styles.groupLinks} data-closed={!expanded}>
                    {items.map(([name, href, , Icon]) => (
                      <Link
                        title={name}
                        key={href}
                        className={active?.[1] === href ? "nav-active" : ""}
                        aria-current={active?.[1] === href ? "page" : undefined}
                        href={href}
                      >
                        <Icon size={17} />
                        <span>{name}</span>
                      </Link>
                    ))}
                  </div>
                </div>
              )
            );
          })}
        </nav>
        <Link className="sidebar-settings" href="/settings">
          <Settings size={17} />
          <span>My profile</span>
        </Link>
      </aside>
      <div className="work-area">
        <header className="topbar">
          <button
            className="icon-button"
            onClick={toggleSidebar}
            aria-expanded={!collapsed}
            aria-controls="workspace-navigation"
            aria-label="Toggle navigation"
          >
            {collapsed ? <Menu size={20} /> : <PanelLeftClose size={20} />}
          </button>
          <div className="breadcrumb">
            <span>Workspace</span>
            <span aria-hidden="true">/</span>
            <strong>{title}</strong>
          </div>
          <div className="topbar-right">
            <button
              className="icon-button"
              aria-label={dark ? "Use light theme" : "Use dark theme"}
              onClick={toggleTheme}
            >
              {dark ? <Sun size={19} /> : <Moon size={18} />}
            </button>
            <details className="user-menu">
              <summary aria-label="Account menu">
                <span className="avatar">{user.Username.slice(0, 2).toUpperCase()}</span>
                <span className="user-name">
                  {user.Username}
                  <small>{user.Roles.join(", ")}</small>
                </span>
                <ChevronDown size={16} />
              </summary>
              <div className="dropdown">
                <Link href="/settings">My profile</Link>
                <Link href="/login">Switch organization</Link>
                <button
                  onClick={async () => {
                    try {
                      await request("/api/auth/logout", {}, csrf);
                      location.replace("/login");
                    } catch {
                      toast.error("Unable to sign out. Try again.");
                    }
                  }}
                >
                  <LogOut size={16} /> Sign out
                </button>
              </div>
            </details>
          </div>
        </header>
        <main id="main-content">{children}</main>
      </div>
    </div>
  );
}
export const canOpen = (user: Parameters<typeof hasPermission>[0], operation: keyof typeof operations) =>
  hasPermission(user, operations[operation].permission);

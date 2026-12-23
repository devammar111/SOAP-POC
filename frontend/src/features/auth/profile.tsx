"use client";
import { useState, type CSSProperties } from "react";
import { useQuery } from "@tanstack/react-query";
import type { UserView } from "@/lib/soap/generated/contracts";
import { Button } from "@/components/ui/button";
import { ContractForm, initialize } from "@/components/forms/contract-form";
import { useSession, request, ui } from "@/providers/accounting";
import { PageTitle } from "@/features/records/workspace";
import { Dialog } from "@/components/ui/dialog";
import { accents } from "@/lib/theme";
export function Profile() {
  const { user, csrf } = useSession(),
    [open, setOpen] = useState(false),
    toggleTheme = ui((s) => s.toggleTheme);
  const accent = ui((s) => s.accent);
  const setAccent = ui((s) => s.setAccent);
  const profile = useQuery({
    queryKey: ["accounting", user.OrganizationId, user.UserId, "profile"],
    queryFn: async () => {
      const response = await fetch("/api/auth/profile", { cache: "no-store" });
      if (response.status === 401) location.replace("/login");
      if (!response.ok) throw Error("Profile unavailable");
      return response.json() as Promise<UserView>;
    },
  });
  return (
    <section className="page">
      <PageTitle
        title="My profile"
        actions={
          <Button variant="outline" onClick={toggleTheme}>
            Toggle theme
          </Button>
        }
      />
      <div className="panel">
        <dl className="detail-grid">
          <div>
            <dt>Username</dt>
            <dd>{user.Username}</dd>
          </div>
          <div>
            <dt>Email</dt>
            <dd>{profile.data?.Email ?? "—"}</dd>
          </div>
          <div>
            <dt>Organization ID</dt>
            <dd>{user.OrganizationId}</dd>
          </div>
          <div>
            <dt>Roles</dt>
            <dd>{user.Roles.join(", ")}</dd>
          </div>
        </dl>
        <fieldset className="accent-options">
          <legend>Accent color</legend>
          <div className="accent-choices">
            {accents.map(({ id, label, swatch }) => (
              <label className="accent-choice" key={id}>
                <input
                  type="radio"
                  name="accent-color"
                  value={id}
                  checked={accent === id}
                  onChange={() => setAccent(id)}
                />
                <span
                  className="accent-swatch"
                  style={{ "--swatch": swatch } as CSSProperties}
                  aria-hidden="true"
                />
                {label}
              </label>
            ))}
          </div>
        </fieldset>
        <div className="detail-block">
          <h2>Effective permissions</h2>
          <div className="role-grid">
            {user.Permissions.map((p) => (
              <span className="status draft" key={p}>
                {p}
              </span>
            ))}
          </div>
        </div>
        <Button variant="outline" onClick={() => setOpen(true)}>
          Change password
        </Button>
      </div>
      {open && (
        <Dialog title="Change password" open change={setOpen}>
          <ContractForm
            operation="ChangePassword"
            initial={initialize("ChangePasswordInput")}
            submit={async (data) => {
              await request("/api/auth/change-password", data, csrf);
              location.replace("/login");
            }}
            button="Change password"
          />
        </Dialog>
      )}
    </section>
  );
}

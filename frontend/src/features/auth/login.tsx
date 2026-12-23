"use client";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { z } from "zod";
import { BookOpen, ShieldCheck, Layers3 } from "lucide-react";
import { Button } from "@/components/ui/button";
import { ErrorState } from "@/components/shared/states";
import { request } from "@/providers/accounting";
const schema = z.object({
  UsernameOrEmail: z.string().trim().min(1, "Enter your username.").max(254),
  Password: z.string().min(1, "Enter a password.").max(512),
  OrganizationId: z.guid("Enter a valid organization ID."),
});
type LoginInput = z.infer<typeof schema>;
export function Login() {
  const [error, setError] = useState<unknown>();
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginInput>({ resolver: zodResolver(schema) });
  return (
    <main className="login-layout">
      <aside className="login-aside">
        <div className="brand">
          <span className="brand-mark">
            <BookOpen size={20} />
          </span>
          <span>Accounting</span>
        </div>
        <div className="login-message">
          <Layers3 size={34} />
          <h1>Accounting workspace</h1>
          <p>Manage accounts, record transactions, and view financial reports for your organization.</p>
        </div>
        <div className="login-secure">
          <ShieldCheck size={17} /> Organization-scoped access
        </div>
      </aside>
      <section className="login-pane">
        <div className="login-card">
          <h2>Sign in</h2>
          <p>Enter your account details and organization ID.</p>
          <form
            onSubmit={handleSubmit(async (data) => {
              setError(undefined);
              try {
                await request("/api/auth/login", data);
                location.replace("/dashboard");
              } catch (error) {
                setError(error);
              }
            })}
          >
            <label>
              Username or email
              <input autoComplete="username" {...register("UsernameOrEmail")} />
              {errors.UsernameOrEmail && <small role="alert">{errors.UsernameOrEmail.message}</small>}
            </label>
            <label>
              Password
              <input type="password" autoComplete="current-password" {...register("Password")} />
              {errors.Password && <small role="alert">{errors.Password.message}</small>}
            </label>
            <label>
              Organization ID
              <input autoComplete="off" spellCheck={false} {...register("OrganizationId")} />
              {errors.OrganizationId && <small role="alert">{errors.OrganizationId.message}</small>}
            </label>
            {Boolean(error) && <ErrorState error={error} />}
            <Button disabled={isSubmitting} type="submit">
              {isSubmitting ? "Signing in…" : "Sign in"}
            </Button>
          </form>
        </div>
      </section>
    </main>
  );
}

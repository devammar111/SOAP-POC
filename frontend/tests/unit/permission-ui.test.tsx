// @vitest-environment jsdom
import { describe, it, expect } from "vitest";
import { render, screen } from "@testing-library/react";
import { Providers, queryKey } from "@/providers/accounting";
import { AuthorizedButton } from "@/components/shared/permission";
const session = {
  user: {
    UserId: "u",
    OrganizationId: "o",
    Username: "viewer",
    Roles: ["Viewer"],
    Permissions: ["Accounts.Read"],
  },
  csrf: "test",
};
describe("permission-aware controls", () => {
  it("shows only the actions permitted by the active role", () => {
    render(
      <Providers session={session}>
        <AuthorizedButton permission="Accounts.Read">View accounts</AuthorizedButton>
        <AuthorizedButton permission="Accounts.Create">Create account</AuthorizedButton>
      </Providers>,
    );
    expect(screen.getByRole("button", { name: "View accounts" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Create account" })).toBeNull();
    expect(queryKey(session, "GetAccounts", {})).not.toEqual(
      queryKey({ ...session, user: { ...session.user, OrganizationId: "other" } }, "GetAccounts", {}),
    );
  });
});

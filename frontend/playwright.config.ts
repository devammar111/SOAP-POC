import { defineConfig } from "@playwright/test";
export default defineConfig({
 testDir:"tests/e2e",workers:1,retries:0,timeout:90000,
 use:{baseURL:process.env.E2E_BASE_URL??"http://localhost:3100",headless:true}
});

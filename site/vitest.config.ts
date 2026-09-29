import { defineConfig } from "vitest/config";

export default defineConfig({
  test: {
    // Unit tests only. Browser suites live in test/a11y/ as *.spec.ts and run
    // under Playwright (`npm run test:app`), never under Vitest.
    include: ["test/**/*.test.ts"],
  },
});

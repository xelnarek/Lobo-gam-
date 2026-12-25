import { bindings, defineConfig, defineWorker } from "cf/config";

export default defineConfig({
  worker: defineWorker({
    name: "lobo-preview",
    workersDev: true,
    entrypoint: "./cloudflare/worker.ts",
    compatibilityDate: "2026-12-24",
    // Cloudflare optimizes placement against D1 and external AI/auth backends.
    placement: { mode: "smart" },
    assets: {
      htmlHandling: "none",
      notFoundHandling: "none",
      runWorkerFirst: ["/*", "!/_next/static/*", "!/*/_next/static/*", "!/assets/*", "!/manifest.json", "!/sw.js"],
    },
    env: {
      ASSETS: bindings.assets(),
      DB: bindings.d1({
        id: "145f7aa4-e1b6-4b0d-b44d-6c41555db569",
        name: "lobo-preview-eu",
      }),
      APP_SECRET: bindings.secret(),
      // Unity archive cases use deterministic scoring and local captions;
      // no external model credentials are needed or deployed.
    },
    observability: {
      enabled: true,
      redactQueryString: true,
      headSamplingRate: 0.25,
      logs: { enabled: true, invocationLogs: true },
      traces: { enabled: true, headSamplingRate: 0.05 },
    },
  }),
});

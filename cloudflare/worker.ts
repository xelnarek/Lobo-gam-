import handler from "vinext/server/fetch-handler";
import firebaseConfig from "../firebase-applet-config.json" with { type: "json" };
import { handleArchiveRequest } from "./src/archive-handler";
import type { D1Database } from "./src/archive";

type HandlerEnv = Parameters<typeof handler.fetch>[1];
type HandlerContext = Parameters<typeof handler.fetch>[2];
type LoboWorkerEnv = HandlerEnv & { DB: D1Database };

export default {
  async fetch(request: Request, env: LoboWorkerEnv, ctx: HandlerContext): Promise<Response> {
    const url = new URL(request.url);
    if (url.pathname === "/api/archive") {
      return handleArchiveRequest(request, {
        db: env.DB,
        projectId: firebaseConfig.projectId,
      });
    }
    return handler.fetch(request, env, ctx);
  },
};

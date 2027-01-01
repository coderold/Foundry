import * as vscode from "vscode";
import * as crypto from "crypto";
import * as http from "http";
import { getAuthUrl } from "./api";

const USER_KEY = "foundry.user";

export interface AuthUser {
  userId: string;
  username: string;
  displayName: string;
  token: string;
}

export class AuthService {
  private inFlightSignIn: Promise<AuthUser> | undefined;

  constructor(private readonly secrets: vscode.SecretStorage) {}

  async getUser(): Promise<AuthUser | undefined> {
    const raw = await this.secrets.get(USER_KEY);
    if (!raw) return undefined;
    try {
      return JSON.parse(raw) as AuthUser;
    } catch {
      return undefined;
    }
  }

  async getToken(): Promise<string | undefined> {
    const user = await this.getUser();
    return user?.token;
  }

  async signIn(): Promise<AuthUser> {
    if (this.inFlightSignIn) return this.inFlightSignIn;

    this.inFlightSignIn = (async () => {
      const { token, userId, username, displayName } =
        await this.startLocalCallbackServer();

      const user: AuthUser = { userId, username, displayName, token };
      await this.secrets.store(USER_KEY, JSON.stringify(user));
      return user;
    })();

    try {
      return await this.inFlightSignIn;
    } finally {
      this.inFlightSignIn = undefined;
    }
  }

  async signOut(): Promise<void> {
    await this.secrets.delete(USER_KEY);
    await this.secrets.delete("foundry.jwt");
  }

  private startLocalCallbackServer(): Promise<{
    token: string;
    userId: string;
    username: string;
    displayName: string;
  }> {
    return new Promise((resolve, reject) => {
      const expectedState = crypto.randomBytes(32).toString("base64url");
      let settled = false;
      let timeoutHandle: NodeJS.Timeout | undefined;

      const finish = (fn: () => void) => {
        if (settled) return;
        settled = true;
        if (timeoutHandle) clearTimeout(timeoutHandle);
        fn();
        server.close();
        // Idle-only: closing all connections could truncate the success page
        // response that was just written.
        server.closeIdleConnections?.();
      };

      const server = http.createServer((req, res) => {
        const parsed = new URL(req.url ?? "", "http://127.0.0.1");

        // The API redirects to http://127.0.0.1:PORT/callback?state=...&token=...
        if (parsed.pathname !== "/callback") {
          res.writeHead(404);
          res.end();
          return;
        }

        const state = parsed.searchParams.get("state") ?? "";
        const stateBuf = Buffer.from(state, "utf8");
        const expectedBuf = Buffer.from(expectedState, "utf8");
        const stateMatches =
          stateBuf.length === expectedBuf.length &&
          crypto.timingSafeEqual(stateBuf, expectedBuf);

        if (!stateMatches) {
          res.writeHead(400, { "Content-Type": "text/plain", "Cache-Control": "no-store" });
          res.end("Invalid OAuth state.");
          finish(() => reject(new Error("Invalid OAuth state received from callback.")));
          return;
        }

        const token = parsed.searchParams.get("token");
        const userId = parsed.searchParams.get("userId");
        const username = parsed.searchParams.get("username");
        const displayName = parsed.searchParams.get("displayName");

        if (!token || !userId || !username || !displayName) {
          res.writeHead(400, { "Content-Type": "text/plain", "Cache-Control": "no-store" });
          res.end("Missing auth parameters.");
          finish(() => reject(new Error("Incomplete auth response received from callback.")));
          return;
        }

        res.writeHead(200, {
          "Content-Type": "text/html; charset=utf-8",
          "Cache-Control": "no-store",
          "Referrer-Policy": "no-referrer",
          "X-Content-Type-Options": "nosniff",
        });
        res.end(`
          <html><body style="font-family:sans-serif;padding:2rem;text-align:center">
            <h2>✅ Signed in to Foundry</h2>
            <p>You can close this tab and return to VS Code.</p>
          </body></html>
        `);

        finish(() => resolve({ token, userId, username, displayName }));
      });

      server.on("error", (err) => finish(() => reject(err)));

      server.listen(0, "127.0.0.1", () => {
        const addr = server.address();
        if (!addr || typeof addr === "string") {
          finish(() => reject(new Error("Failed to bind local auth callback server.")));
          return;
        }
        const callbackUrl = `http://127.0.0.1:${addr.port}/callback?state=${encodeURIComponent(expectedState)}`;
        const authUrl = `${getAuthUrl()}?redirect_uri=${encodeURIComponent(callbackUrl)}`;

        vscode.env.openExternal(vscode.Uri.parse(authUrl)).then((opened) => {
          if (!opened) {
            finish(() => reject(new Error("Could not open browser for GitHub sign-in.")));
          }
        });
      });

      // Timeout after 5 minutes.
      timeoutHandle = setTimeout(() => {
        finish(() => reject(new Error("Sign-in timed out. Please try again.")));
      }, 5 * 60 * 1000);
    });
  }
}

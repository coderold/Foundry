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
        res.end(`<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width,initial-scale=1" />
  <title>Signed in — .NET Foundry</title>
  <style>
    * { box-sizing: border-box; margin: 0; padding: 0; }
    body {
      min-height: 100vh;
      display: flex;
      align-items: center;
      justify-content: center;
      padding: 24px;
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Inter, Roboto, sans-serif;
      color: #eef2ff;
      background:
        radial-gradient(circle at 20% 15%, rgba(99, 102, 241, 0.22), transparent 42%),
        radial-gradient(circle at 82% 85%, rgba(245, 158, 11, 0.14), transparent 40%),
        #0b0e17;
    }
    .card {
      width: 100%;
      max-width: 420px;
      padding: 36px 32px;
      text-align: center;
      background: #121726;
      border: 1px solid #252d47;
      border-radius: 16px;
      box-shadow: 0 24px 60px rgba(0, 0, 0, 0.45);
    }
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      font-size: 12px;
      font-weight: 700;
      color: #fcd34d;
      background: rgba(245, 158, 11, 0.14);
      border: 1px solid rgba(245, 158, 11, 0.35);
      border-radius: 999px;
      padding: 4px 12px;
      margin-bottom: 20px;
    }
    .check-ring {
      width: 64px;
      height: 64px;
      margin: 0 auto 20px;
      border-radius: 50%;
      display: flex;
      align-items: center;
      justify-content: center;
      background: rgba(16, 185, 129, 0.16);
      border: 2px solid #10b981;
      box-shadow: 0 0 28px rgba(16, 185, 129, 0.28);
    }
    h1 {
      font-size: 22px;
      font-weight: 700;
      margin-bottom: 10px;
      letter-spacing: -0.01em;
    }
    .accent {
      background: linear-gradient(90deg, #818cf8, #f59e0b);
      -webkit-background-clip: text;
      background-clip: text;
      color: transparent;
    }
    p {
      color: #94a3b8;
      font-size: 14px;
      line-height: 1.6;
      margin-bottom: 22px;
    }
    .hint {
      display: inline-block;
      font-size: 12px;
      color: #a5b4fc;
      background: rgba(99, 102, 241, 0.14);
      border: 1px solid rgba(99, 102, 241, 0.32);
      border-radius: 8px;
      padding: 8px 14px;
    }
  </style>
</head>
<body>
  <div class="card">
    <div class="badge">.NET Foundry</div>
    <div class="check-ring" aria-hidden="true">
      <svg width="30" height="30" viewBox="0 0 24 24" fill="none" stroke="#10b981" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round">
        <polyline points="20 6 9 17 4 12"></polyline>
      </svg>
    </div>
    <h1>Signed in to <span class="accent">Foundry</span></h1>
    <p>Authentication succeeded. Your account is now connected to VS Code.</p>
    <div class="hint">You can safely close this tab and return to VS Code.</div>
  </div>
</body>
</html>`);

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

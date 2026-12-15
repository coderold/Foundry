import * as vscode from "vscode";
import * as http from "http";
import * as url from "url";
import { getAuthUrl } from "./api";

const SECRET_KEY = "foundry.jwt";
const USER_KEY = "foundry.user";

export interface AuthUser {
  userId: string;
  username: string;
  displayName: string;
  token: string;
}

export class AuthService {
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
    // Start a local HTTP server to catch the redirect from the API.
    const { token, userId, username, displayName } =
      await this.startLocalCallbackServer();

    const user: AuthUser = { userId, username, displayName, token };
    await this.secrets.store(USER_KEY, JSON.stringify(user));

    return user;
  }

  async signOut(): Promise<void> {
    await this.secrets.delete(USER_KEY);
    await this.secrets.delete(SECRET_KEY);
  }

  private startLocalCallbackServer(): Promise<{
    token: string;
    userId: string;
    username: string;
    displayName: string;
  }> {
    return new Promise((resolve, reject) => {
      const server = http.createServer((req, res) => {
        const parsed = url.parse(req.url ?? "", true);

        // The API redirects to http://localhost:PORT/callback?token=...
        if (parsed.pathname !== "/callback") {
          res.writeHead(404);
          res.end();
          return;
        }

        const { token, userId, username, displayName } = parsed.query as Record<
          string,
          string
        >;

        if (!token) {
          res.writeHead(400);
          res.end("Missing token");
          reject(new Error("No token received from auth callback"));
          server.close();
          return;
        }

        res.writeHead(200, { "Content-Type": "text/html" });
        res.end(`
          <html><body style="font-family:sans-serif;padding:2rem;text-align:center">
            <h2>✅ Signed in to Foundry</h2>
            <p>You can close this tab and return to VS Code.</p>
          </body></html>
        `);

        resolve({ token, userId, username, displayName });
        server.close();
      });

      server.listen(0, "127.0.0.1", () => {
        const addr = server.address() as { port: number };
        const callbackUrl = `http://127.0.0.1:${addr.port}/callback`;
        const authUrl = `${getAuthUrl()}?redirect_uri=${encodeURIComponent(callbackUrl)}`;

        vscode.env.openExternal(vscode.Uri.parse(authUrl));
      });

      server.on("error", reject);

      // Timeout after 5 minutes.
      setTimeout(() => {
        server.close();
        reject(new Error("Sign-in timed out. Please try again."));
      }, 5 * 60 * 1000);
    });
  }
}

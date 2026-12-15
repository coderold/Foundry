import * as vscode from "vscode";
import { AuthService } from "./auth";
import { FoundryPanel } from "./panel";

let panel: FoundryPanel | undefined;

export function activate(context: vscode.ExtensionContext) {
  const auth = new AuthService(context.secrets);

  // Register the webview view provider.
  const provider: vscode.WebviewViewProvider = {
    resolveWebviewView(view) {
      panel = new FoundryPanel(view, auth, context);
      context.subscriptions.push(new vscode.Disposable(() => panel?.dispose()));
    },
  };

  context.subscriptions.push(
    vscode.window.registerWebviewViewProvider("foundry.panel", provider, {
      webviewOptions: { retainContextWhenHidden: true },
    })
  );

  // Commands.
  context.subscriptions.push(
    vscode.commands.registerCommand("foundry.signIn", async () => {
      try {
        await auth.signIn();
        await panel?.refresh();
        vscode.window.showInformationMessage("Signed in to Foundry!");
      } catch (err: unknown) {
        vscode.window.showErrorMessage(`Sign in failed: ${(err as Error).message}`);
      }
    }),

    vscode.commands.registerCommand("foundry.signOut", async () => {
      await auth.signOut();
      await panel?.refresh();
    }),

    vscode.commands.registerCommand("foundry.openPanel", () => {
      vscode.commands.executeCommand("foundry.panel.focus");
    }),

    vscode.commands.registerCommand("foundry.submitTask", async () => {
      if (!panel) {
        vscode.window.showErrorMessage("Open the Foundry panel first.");
        return;
      }
      // The panel handles submission — just refresh to pick up current task.
      await panel.refresh();
    })
  );
}

export function deactivate() {
  panel?.dispose();
}

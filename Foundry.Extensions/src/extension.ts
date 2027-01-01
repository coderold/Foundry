import * as vscode from "vscode";
import { AuthService } from "./auth";
import { FoundryPanel } from "./panel";

let panel: FoundryPanel | undefined;

export function activate(context: vscode.ExtensionContext) {
  const auth = new AuthService(context.secrets);

  // Register the webview view provider.
  const provider: vscode.WebviewViewProvider = {
    resolveWebviewView(view) {
      panel?.dispose();
      const created = new FoundryPanel(view, auth, context);
      panel = created;
      view.onDidDispose(() => {
        if (panel === created) panel = undefined;
      });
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

    vscode.commands.registerCommand("foundry.openPanel", async () => {
      try {
        await vscode.commands.executeCommand("foundry.panel.focus");
      } catch {
        // Ignore if view container is not yet ready.
      }
    }),

    vscode.commands.registerCommand("foundry.submitTask", async () => {
      if (!panel) {
        vscode.window.showErrorMessage("Open the Foundry panel first.");
        return;
      }
      await panel.submitCurrentStep();
    })
  );
}

export function deactivate() {
  panel?.dispose();
}

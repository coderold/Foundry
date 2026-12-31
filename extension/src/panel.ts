import * as vscode from "vscode";
import * as path from "path";
import * as fs from "fs";
import { AuthService } from "./auth";
import {
  getTimeline, getStreak, enroll, completeStep,
  getQuiz, submitQuiz, getLibrary,
  TimelineResult,
} from "./api";
import { runVerification, watchForCommit } from "./verification";

export class FoundryPanel {
  private readonly view: vscode.WebviewView;
  private disposables: vscode.Disposable[] = [];
  private timeline: TimelineResult | undefined;
  private enrollmentId: string | undefined;

  constructor(
    view: vscode.WebviewView,
    private readonly auth: AuthService,
    private readonly context: vscode.ExtensionContext
  ) {
    this.view = view;
    this.view.webview.options = { enableScripts: true };
    this.view.webview.html = this.getHtml();

    this.view.webview.onDidReceiveMessage(
      (msg) => this.handleMessage(msg),
      undefined,
      this.disposables
    );

    const workspaceRoot = vscode.workspace.workspaceFolders?.[0]?.uri.fsPath;
    if (workspaceRoot) {
      const watcher = watchForCommit(workspaceRoot, (sha, message) => {
        this.post({ type: "newCommit", sha, message });
      });
      this.disposables.push(watcher);
    }
  }

  private post(msg: unknown) {
    this.view.webview.postMessage(msg);
  }

  async refresh() {
    const user = await this.auth.getUser();
    if (!user) {
      this.post({ type: "signedOut" });
      return;
    }

    try {
      const streak = await getStreak(user.token);
      const curriculumId = this.context.globalState.get<string>("foundry.curriculumId");

      if (curriculumId) {
        try {
          this.timeline = await getTimeline(user.token, curriculumId);
          this.enrollmentId = this.timeline.enrollmentId;
          this.post({ type: "timeline", username: user.username, streak, timeline: this.timeline });
          return;
        } catch {
          this.context.globalState.update("foundry.curriculumId", undefined);
        }
      }

      this.post({ type: "enroll", username: user.username, streak });
    } catch {
      this.post({ type: "signedOut" });
    }
  }

  private async handleMessage(msg: { command: string; [key: string]: unknown }) {
    switch (msg.command) {
      case "ready":
        await this.refresh();
        break;
      case "signIn":
        await this.handleSignIn();
        break;
      case "signOut":
        await this.auth.signOut();
        await this.refresh();
        break;
      case "enroll":
        await this.handleEnroll(msg.curriculumId as string);
        break;
      case "submitTask":
        await this.handleSubmitStep(msg.taskId as string);
        break;
      case "navigateStep":
        this.post({ type: "navigateStep", moduleIdx: msg.moduleIdx, lessonIdx: msg.lessonIdx, stepIdx: msg.stepIdx });
        break;
      case "getQuiz":
        await this.handleGetQuiz(msg.enrollmentId as string, msg.lessonId as string);
        break;
      case "submitQuiz":
        await this.handleSubmitQuiz(msg.enrollmentId as string, msg.lessonId as string, msg.answers as number[]);
        break;
      case "loadLibrary":
        await this.handleLoadLibrary();
        break;
      case "copyToClipboard":
        await vscode.env.clipboard.writeText(msg.text as string);
        break;
      case "refresh":
        await this.refresh();
        break;
    }
  }

  private async handleSignIn() {
    try {
      await vscode.window.withProgress(
        { location: vscode.ProgressLocation.Notification, title: "Signing in to .NET Foundry..." },
        () => this.auth.signIn()
      );
      await this.refresh();
    } catch (err: unknown) {
      vscode.window.showErrorMessage(`Sign in failed: ${(err as Error).message}`);
    }
  }

  private async handleEnroll(curriculumId: string) {
    const user = await this.auth.getUser();
    if (!user) return;
    try {
      const result = await enroll(user.token, curriculumId);
      this.enrollmentId = result.enrollmentId;
      await this.context.globalState.update("foundry.curriculumId", curriculumId);
      await this.refresh();
    } catch (err: unknown) {
      vscode.window.showErrorMessage(`Enrollment failed: ${(err as Error).message}`);
    }
  }

  private async handleSubmitStep(stepId: string) {
    if (!this.enrollmentId) return;

    const workspaceRoot = vscode.workspace.workspaceFolders?.[0]?.uri.fsPath;

    const user = await this.auth.getUser();
    if (!user) return;

    // Look up the step and its verification checks from the loaded timeline.
    const step = this.timeline?.modules
      .flatMap(m => m.days)
      .flatMap(d => d.steps)
      .find(s => s.id === stepId);

    if (step?.isComplete) {
      this.post({ type: "stepAlreadyComplete" });
      return;
    }

    try {
      const checks = step?.verificationChecks ?? [];
      const { passed, failureMessage, payload } = await runVerification(checks, workspaceRoot);

      if (!passed) {
        this.post({ type: "checkFailed", message: failureMessage });
        return;
      }

      const result = await completeStep(user.token, this.enrollmentId, stepId, payload);

      if (!result.passed) {
        this.post({ type: "checkFailed", message: result.failureMessage });
        return;
      }

      this.post({
        type: "taskComplete",
        taskId: stepId,
        suggestedCommitMessage: result.suggestedCommitMessage,
        commitMessageExplanation: result.commitMessageExplanation,
      });

      // Refresh timeline in background
      setTimeout(async () => {
        try {
          const streak = await getStreak(user.token);
          this.post({ type: "streakUpdate", streak });

          const curriculumId = this.context.globalState.get<string>("foundry.curriculumId")!;
          this.timeline = await getTimeline(user.token, curriculumId);
          this.enrollmentId = this.timeline.enrollmentId;
        } catch { /* silent */ }
      }, 1000);

    } catch (err: unknown) {
      this.post({ type: "checkFailed", message: (err as Error).message });
    }
  }

  private async handleGetQuiz(enrollmentId: string, lessonId: string) {
    const user = await this.auth.getUser();
    if (!user) return;
    try {
      const quiz = await getQuiz(user.token, enrollmentId, lessonId);
      this.post({ type: "quizLoaded", quiz });
    } catch (err: unknown) {
      vscode.window.showErrorMessage(`Failed to load quiz: ${(err as Error).message}`);
    }
  }

  private async handleSubmitQuiz(enrollmentId: string, lessonId: string, answers: number[]) {
    const user = await this.auth.getUser();
    if (!user) return;
    try {
      const result = await submitQuiz(user.token, enrollmentId, lessonId, answers);
      this.post({ type: "quizResult", result });

      // Refresh timeline so progress is updated
      setTimeout(async () => {
        try {
          const curriculumId = this.context.globalState.get<string>("foundry.curriculumId")!;
          this.timeline = await getTimeline(user.token, curriculumId);
        } catch { /* silent */ }
      }, 500);
    } catch (err: unknown) {
      vscode.window.showErrorMessage(`Failed to submit quiz: ${(err as Error).message}`);
    }
  }

  private async handleLoadLibrary() {
    const user = await this.auth.getUser();
    if (!user) return;
    try {
      const library = await getLibrary(user.token);
      this.post({ type: "libraryLoaded", library });
    } catch (err: unknown) {
      vscode.window.showErrorMessage(`Failed to load library: ${(err as Error).message}`);
    }
  }

  private getHtml(): string {
    const distPath = path.join(this.context.extensionPath, "dist", "webview.js");
    let script = "";
    try {
      script = fs.readFileSync(distPath, "utf-8");
    } catch {
      script = "console.error('.NET Foundry: webview.js not found — rebuild the extension')";
    }

    return `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline';">
<style>
  * { box-sizing: border-box; margin: 0; padding: 0; }
  body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); color: var(--vscode-foreground); background: var(--vscode-sideBar-background); overflow-x: hidden; }
  button { font-family: inherit; }
  a { color: var(--vscode-textLink-foreground); }

  .step-body h1 { font-size: 14px; font-weight: 700; margin: 14px 0 8px; }
  .step-body h2 { font-size: 13px; font-weight: 600; margin: 12px 0 6px; }
  .step-body h3 { font-size: 12px; font-weight: 600; margin: 10px 0 4px; }
  .step-body p { font-size: 12px; line-height: 1.65; margin-bottom: 8px; }
  .step-body ul, .step-body ol { padding-left: 16px; margin-bottom: 8px; font-size: 12px; }
  .step-body li { margin-bottom: 3px; line-height: 1.6; }
  .step-body code { font-family: var(--vscode-editor-font-family, monospace); font-size: 11px; background: var(--vscode-editor-background); border: 1px solid var(--vscode-panel-border); border-radius: 3px; padding: 1px 4px; }
  .step-body pre { background: var(--vscode-editor-background); border: 1px solid var(--vscode-panel-border); border-radius: 5px; padding: 10px 12px; overflow-x: auto; margin-bottom: 10px; font-size: 11px; font-family: var(--vscode-editor-font-family, monospace); line-height: 1.65; }
  .step-body pre code { background: none; border: none; padding: 0; font-size: inherit; }
  .step-body blockquote { border-left: 3px solid var(--vscode-focusBorder); padding: 4px 0 4px 10px; margin: 8px 0; color: var(--vscode-descriptionForeground); font-size: 12px; }
  .step-body table { border-collapse: collapse; width: 100%; margin-bottom: 10px; font-size: 11px; }
  .step-body th, .step-body td { border: 1px solid var(--vscode-panel-border); padding: 5px 8px; text-align: left; }
  .step-body th { background: var(--vscode-editor-background); font-weight: 600; }
  .step-body hr { border: none; border-top: 1px solid var(--vscode-panel-border); margin: 12px 0; }
  .step-body strong { font-weight: 700; }
  @keyframes foundry-spin { to { transform: rotate(360deg); } }
  .foundry-spinner {
    display: inline-block;
    border: 2px solid transparent;
    border-radius: 50%;
    animation: foundry-spin 0.7s linear infinite;
    flex-shrink: 0;
  }
  #root { min-height: 100vh; }
</style>
</head>
<body>
<div id="root"></div>
<script>${script}</script>
</body>
</html>`;
  }

  dispose() {
    this.disposables.forEach((d) => d.dispose());
  }
}

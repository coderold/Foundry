import * as vscode from "vscode";
import * as crypto from "crypto";
import { AuthService } from "./auth";
import {
  ApiError,
  getTimeline, getStreak, enroll, completeStep,
  getQuiz, submitQuiz, getLibrary,
  TimelineResult,
} from "./api";
import { runVerification } from "./verification";

export class FoundryPanel {
  private readonly view: vscode.WebviewView;
  private disposables: vscode.Disposable[] = [];
  private timers = new Set<NodeJS.Timeout>();
  private timeline: TimelineResult | undefined;
  private enrollmentId: string | undefined;
  private activeStepId: string | undefined;
  private refreshVersion = 0;

  constructor(
    view: vscode.WebviewView,
    private readonly auth: AuthService,
    private readonly context: vscode.ExtensionContext
  ) {
    this.view = view;
    this.view.webview.options = {
      enableScripts: true,
      localResourceRoots: [vscode.Uri.joinPath(this.context.extensionUri, "dist")],
    };
    this.view.webview.html = this.getHtml();

    this.view.webview.onDidReceiveMessage(
      (msg) => {
        this.handleMessage(msg).catch((err: unknown) => {
          vscode.window.showErrorMessage(`Foundry error: ${(err as Error).message}`);
        });
      },
      undefined,
      this.disposables
    );

    this.view.onDidDispose(() => this.dispose(), undefined, this.disposables);
  }

  private post(msg: unknown) {
    this.view.webview.postMessage(msg);
  }

  private schedule(fn: () => void, delayMs: number) {
    const handle = setTimeout(() => {
      this.timers.delete(handle);
      fn();
    }, delayMs);
    this.timers.add(handle);
  }

  private clearTimers() {
    for (const handle of this.timers) clearTimeout(handle);
    this.timers.clear();
  }

  async submitCurrentStep() {
    if (!this.activeStepId) {
      vscode.window.showInformationMessage("Navigate to a step in the Foundry panel first.");
      return;
    }
    await this.handleSubmitStep(this.activeStepId);
  }

  async refresh() {
    const version = ++this.refreshVersion;
    const user = await this.auth.getUser();
    if (version !== this.refreshVersion) return;
    if (!user) {
      this.timeline = undefined;
      this.enrollmentId = undefined;
      this.post({ type: "signedOut" });
      return;
    }

    try {
      const streak = await getStreak(user.token);
      if (version !== this.refreshVersion) return;

      const curriculumId = this.context.globalState.get<string>("foundry.curriculumId");

      if (curriculumId) {
        try {
          const timeline = await getTimeline(user.token, curriculumId);
          if (version !== this.refreshVersion) return;
          this.timeline = timeline;
          this.enrollmentId = timeline.enrollmentId;
          this.post({ type: "timeline", username: user.username, displayName: user.displayName, streak, timeline });
          return;
        } catch (err: unknown) {
          if (version !== this.refreshVersion) return;
          if (err instanceof ApiError && err.status === 401) {
            await this.auth.signOut();
            this.post({ type: "signedOut" });
            return;
          }
          if (err instanceof ApiError && err.status === 404) {
            await this.context.globalState.update("foundry.curriculumId", undefined);
          } else {
            this.post({ type: "loadError", message: (err as Error).message });
            return;
          }
        }
      }

      this.post({ type: "enroll", username: user.username, displayName: user.displayName, streak });
    } catch (err: unknown) {
      if (version !== this.refreshVersion) return;
      if (err instanceof ApiError && err.status === 401) {
        await this.auth.signOut();
        this.post({ type: "signedOut" });
      } else {
        this.post({ type: "loadError", message: (err as Error).message });
      }
    }
  }

  private async handleMessage(msg: unknown) {
    if (!msg || typeof msg !== "object" || !("command" in msg)) return;
    const m = msg as { command: unknown; [key: string]: unknown };
    if (typeof m.command !== "string") return;

    switch (m.command) {
      case "ready":
      case "refresh":
        await this.refresh();
        break;
      case "signIn":
        await this.handleSignIn();
        break;
      case "signOut":
        this.clearTimers();
        this.timeline = undefined;
        this.enrollmentId = undefined;
        this.activeStepId = undefined;
        await this.auth.signOut();
        await this.refresh();
        break;
      case "enroll":
        if (typeof m.curriculumId === "string") {
          await this.handleEnroll(m.curriculumId);
        }
        break;
      case "activeStep":
        if (typeof m.stepId === "string") {
          this.activeStepId = m.stepId;
        }
        break;
      case "submitTask":
        if (typeof m.taskId === "string") {
          this.activeStepId = m.taskId;
          await this.handleSubmitStep(m.taskId);
        }
        break;
      case "navigateStep":
        this.post({ type: "navigateStep", moduleIdx: m.moduleIdx, lessonIdx: m.lessonIdx, stepIdx: m.stepIdx });
        break;
      case "getQuiz":
        if (typeof m.enrollmentId === "string" && typeof m.lessonId === "string") {
          await this.handleGetQuiz(m.enrollmentId, m.lessonId);
        }
        break;
      case "submitQuiz":
        if (typeof m.enrollmentId === "string" && typeof m.lessonId === "string" && Array.isArray(m.answers)) {
          await this.handleSubmitQuiz(m.enrollmentId, m.lessonId, m.answers as number[]);
        }
        break;
      case "loadLibrary":
        await this.handleLoadLibrary();
        break;
      case "copyToClipboard":
        if (typeof m.text === "string") {
          await vscode.env.clipboard.writeText(m.text);
        }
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
    if (!user) {
      this.post({ type: "signedOut" });
      return;
    }
    try {
      const result = await enroll(user.token, curriculumId);
      this.enrollmentId = result.enrollmentId;
      await this.context.globalState.update("foundry.curriculumId", curriculumId);
      await this.refresh();
    } catch (err: unknown) {
      if (err instanceof ApiError && err.status === 409) {
        await this.context.globalState.update("foundry.curriculumId", curriculumId);
        await this.refresh();
        return;
      }
      const message = (err as Error).message;
      this.post({ type: "enrollError", message });
      vscode.window.showErrorMessage(`Enrollment failed: ${message}`);
    }
  }

  private async handleSubmitStep(stepId: string) {
    if (!this.enrollmentId) {
      this.post({ type: "checkFailed", taskId: stepId, message: "No active enrollment found. Try refreshing." });
      return;
    }

    const workspaceRoot = vscode.workspace.workspaceFolders?.[0]?.uri.fsPath;
    const user = await this.auth.getUser();
    if (!user) {
      this.post({ type: "checkFailed", taskId: stepId, message: "Session expired. Please sign in again." });
      this.post({ type: "signedOut" });
      return;
    }

    const step = this.timeline?.modules
      .flatMap(m => m.days)
      .flatMap(d => d.steps)
      .find(s => s.id === stepId);

    if (!step) {
      this.post({ type: "checkFailed", taskId: stepId, message: "Step not found in current timeline. Try refreshing." });
      return;
    }

    if (step.isComplete) {
      this.post({ type: "stepAlreadyComplete", taskId: stepId });
      return;
    }

    try {
      const { passed, failureMessage, payload } = await runVerification(step.verificationChecks, workspaceRoot);

      if (!passed) {
        this.post({ type: "checkFailed", taskId: stepId, message: failureMessage });
        return;
      }

      const result = await completeStep(user.token, this.enrollmentId, stepId, payload);

      if (!result.passed) {
        this.post({ type: "checkFailed", taskId: stepId, message: result.failureMessage });
        return;
      }

      this.post({
        type: "taskComplete",
        taskId: stepId,
        suggestedCommitMessage: result.suggestedCommitMessage,
        commitMessageExplanation: result.commitMessageExplanation,
      });

      this.schedule(async () => {
        try {
          const currentUser = await this.auth.getUser();
          const curriculumId = this.context.globalState.get<string>("foundry.curriculumId");
          if (!currentUser || !curriculumId) return;

          const streak = await getStreak(currentUser.token);
          this.post({ type: "streakUpdate", streak });

          this.timeline = await getTimeline(currentUser.token, curriculumId);
          this.enrollmentId = this.timeline.enrollmentId;
        } catch { /* silent */ }
      }, 1000);

    } catch (err: unknown) {
      this.post({ type: "checkFailed", taskId: stepId, message: (err as Error).message });
    }
  }

  private async handleGetQuiz(enrollmentId: string, lessonId: string) {
    const user = await this.auth.getUser();
    if (!user) {
      this.post({ type: "quizLoadError", lessonId, message: "Session expired. Please sign in again." });
      return;
    }
    try {
      const quiz = await getQuiz(user.token, enrollmentId, lessonId);
      this.post({ type: "quizLoaded", lessonId, quiz });
    } catch (err: unknown) {
      const message = (err as Error).message;
      this.post({ type: "quizLoadError", lessonId, message });
      vscode.window.showErrorMessage(`Failed to load quiz: ${message}`);
    }
  }

  private async handleSubmitQuiz(enrollmentId: string, lessonId: string, answers: number[]) {
    const user = await this.auth.getUser();
    if (!user) {
      this.post({ type: "quizError", lessonId, message: "Session expired. Please sign in again." });
      return;
    }
    try {
      const result = await submitQuiz(user.token, enrollmentId, lessonId, answers);
      this.post({ type: "quizResult", lessonId, result });

      this.schedule(async () => {
        try {
          const currentUser = await this.auth.getUser();
          const curriculumId = this.context.globalState.get<string>("foundry.curriculumId");
          if (!currentUser || !curriculumId) return;
          this.timeline = await getTimeline(currentUser.token, curriculumId);
        } catch { /* silent */ }
      }, 500);
    } catch (err: unknown) {
      const message = (err as Error).message;
      this.post({ type: "quizError", lessonId, message });
      vscode.window.showErrorMessage(`Failed to submit quiz: ${message}`);
    }
  }

  private async handleLoadLibrary() {
    const user = await this.auth.getUser();
    if (!user) {
      this.post({ type: "libraryError", message: "Session expired. Please sign in again." });
      return;
    }
    try {
      const library = await getLibrary(user.token);
      this.post({ type: "libraryLoaded", library });
    } catch (err: unknown) {
      const message = (err as Error).message;
      this.post({ type: "libraryError", message });
      vscode.window.showErrorMessage(`Failed to load library: ${message}`);
    }
  }

  private getHtml(): string {
    const nonce = crypto.randomBytes(16).toString("base64");
    const scriptUri = this.view.webview.asWebviewUri(
      vscode.Uri.joinPath(this.context.extensionUri, "dist", "webview.js")
    );

    return `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; script-src 'nonce-${nonce}'; style-src 'unsafe-inline';">
<style>
  * { box-sizing: border-box; margin: 0; padding: 0; }
  body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); color: var(--vscode-foreground); background: var(--vscode-sideBar-background); overflow-x: hidden; }
  button { font-family: inherit; }
  a { color: var(--vscode-textLink-foreground); }

  .step-body h1 { font-size: 14px; font-weight: 700; margin: 14px 0 8px; color: var(--vscode-foreground); }
  .step-body h2 { font-size: 13px; font-weight: 600; margin: 12px 0 6px; color: #818cf8; }
  .step-body h3 { font-size: 12px; font-weight: 600; margin: 10px 0 4px; color: #fbbf24; }
  .step-body p { font-size: 12px; line-height: 1.65; margin-bottom: 8px; }
  .step-body ul, .step-body ol { padding-left: 16px; margin-bottom: 8px; font-size: 12px; }
  .step-body li { margin-bottom: 3px; line-height: 1.6; }
  .step-body code { font-family: var(--vscode-editor-font-family, monospace); font-size: 11px; background: color-mix(in srgb, #6366f1 14%, var(--vscode-editor-background)); color: #a5b4fc; border: 1px solid color-mix(in srgb, #6366f1 30%, var(--vscode-panel-border)); border-radius: 4px; padding: 1px 5px; }
  .step-body pre { background: var(--vscode-editor-background); border: 1px solid color-mix(in srgb, #6366f1 25%, var(--vscode-panel-border)); border-left: 3px solid #6366f1; border-radius: 6px; padding: 10px 12px; overflow-x: auto; margin-bottom: 10px; font-size: 11px; font-family: var(--vscode-editor-font-family, monospace); line-height: 1.65; }
  .step-body pre code { background: none; border: none; padding: 0; font-size: inherit; color: var(--vscode-foreground); }
  .step-body blockquote { border-left: 3px solid #f59e0b; background: color-mix(in srgb, #f59e0b 8%, transparent); border-radius: 0 4px 4px 0; padding: 6px 10px; margin: 8px 0; color: var(--vscode-foreground); font-size: 12px; }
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
  @keyframes pet-bob {
    0%, 100% { transform: translateY(0px); }
    50% { transform: translateY(-2.5px); }
  }
  @keyframes pet-spark {
    0%, 100% { opacity: 1; transform: scale(1); }
    50% { opacity: 0.75; transform: scale(0.92); }
  }
  @keyframes pet-blink {
    0%, 92%, 100% { transform: scaleY(1); }
    95% { transform: scaleY(0.15); }
  }
  @keyframes pet-pop {
    0% { opacity: 0; transform: translateY(4px) scale(0.96); }
    100% { opacity: 1; transform: translateY(0) scale(1); }
  }
  .foundry-pet-wrap {
    position: fixed;
    right: 10px;
    bottom: 10px;
    z-index: 30;
    display: flex;
    flex-direction: column;
    align-items: flex-end;
    gap: 6px;
    pointer-events: none;
  }
  .foundry-pet-btn {
    pointer-events: auto;
    background: color-mix(in srgb, #6366f1 14%, var(--vscode-editor-background));
    border: 1px solid color-mix(in srgb, #6366f1 40%, var(--vscode-panel-border));
    border-radius: 10px;
    padding: 4px;
    cursor: pointer;
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.3);
    animation: pet-bob 3.6s ease-in-out infinite;
    transition: transform 0.15s ease, border-color 0.15s ease;
  }
  .foundry-pet-btn:hover {
    border-color: #f59e0b;
  }
  .foundry-pet-spark {
    transform-origin: center;
    animation: pet-spark 2.2s ease-in-out infinite;
  }
  .foundry-pet-eyes {
    transform-box: fill-box;
    transform-origin: center;
    animation: pet-blink 5.5s ease-in-out infinite;
  }
  .foundry-pet-bubble {
    pointer-events: auto;
    position: relative;
    max-width: 210px;
    padding: 8px 10px;
    font-size: 11px;
    line-height: 1.45;
    color: var(--vscode-foreground);
    background: var(--vscode-editor-background);
    border: 1.5px solid #6366f1;
    border-radius: 8px;
    box-shadow: 0 6px 18px rgba(0, 0, 0, 0.38);
    animation: pet-pop 0.2s ease-out;
  }
  .foundry-pet-bubble::after {
    content: "";
    position: absolute;
    right: 13px;
    bottom: -6px;
    width: 10px;
    height: 10px;
    background: var(--vscode-editor-background);
    border-right: 1.5px solid #6366f1;
    border-bottom: 1.5px solid #6366f1;
    transform: rotate(45deg);
  }
  @media (prefers-reduced-motion: reduce) {
    .foundry-pet-btn, .foundry-pet-spark, .foundry-pet-eyes { animation: none; }
  }
  #root { min-height: 100vh; padding-bottom: 52px; }
</style>
</head>
<body>
  <div id="root"></div>
<script nonce="${nonce}" src="${scriptUri}"></script>
</body>
</html>`;
  }

  dispose() {
    this.clearTimers();
    this.disposables.forEach((d) => d.dispose());
    this.disposables = [];
  }
}

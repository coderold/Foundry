import * as vscode from "vscode";
import { AuthService, AuthUser } from "./auth";
import { getTimeline, getStreak, enroll, completeTask, TimelineResult } from "./api";
import { runVerification, watchForCommit } from "./verification";

export class FoundryPanel {
  public static current: FoundryPanel | undefined;
  private readonly panel: vscode.WebviewView;
  private disposables: vscode.Disposable[] = [];
  private timeline: TimelineResult | undefined;
  private enrollmentId: string | undefined;

  constructor(
    private readonly view: vscode.WebviewView,
    private readonly auth: AuthService,
    private readonly context: vscode.ExtensionContext
  ) {
    this.panel = view;
    this.panel.webview.options = { enableScripts: true };
    this.panel.webview.onDidReceiveMessage(
      (msg) => this.handleMessage(msg),
      undefined,
      this.disposables
    );

    // Watch for new commits and auto-prompt submission.
    const workspaceRoot = vscode.workspace.workspaceFolders?.[0]?.uri.fsPath;
    if (workspaceRoot) {
      const watcher = watchForCommit(workspaceRoot, (sha, message) => {
        this.panel.webview.postMessage({ type: "newCommit", sha, message });
      });
      this.disposables.push(watcher);
    }

    this.refresh();
  }

  async refresh() {
    const user = await this.auth.getUser();
    if (!user) {
      this.render({ type: "signedOut" });
      return;
    }

    try {
      const streak = await getStreak(user.token);
      // Try to load timeline if we have an enrolled curriculum.
      const curriculumId = this.context.globalState.get<string>("foundry.curriculumId");
      if (curriculumId) {
        try {
          this.timeline = await getTimeline(user.token, curriculumId);
          this.enrollmentId = this.timeline.enrollmentId;
          this.render({ type: "timeline", user, streak, timeline: this.timeline });
          return;
        } catch {
          // Not enrolled yet or curriculum not found.
          this.context.globalState.update("foundry.curriculumId", undefined);
        }
      }
      this.render({ type: "enroll", user, streak });
    } catch {
      this.render({ type: "signedOut" });
    }
  }

  private async handleMessage(msg: { command: string; [key: string]: unknown }) {
    switch (msg.command) {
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
        await this.handleSubmitTask(msg.taskId as string);
        break;
      case "refresh":
        await this.refresh();
        break;
    }
  }

  private async handleSignIn() {
    try {
      await vscode.window.withProgress(
        { location: vscode.ProgressLocation.Notification, title: "Signing in to Foundry..." },
        async () => {
          await this.auth.signIn();
        }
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

  private async handleSubmitTask(taskId: string) {
    if (!this.enrollmentId || !this.timeline) return;

    const workspaceRoot = vscode.workspace.workspaceFolders?.[0]?.uri.fsPath;
    if (!workspaceRoot) {
      vscode.window.showErrorMessage("No workspace folder open.");
      return;
    }

    // Find the task's verification checks.
    const task = this.timeline.modules
      .flatMap((m) => m.days)
      .flatMap((d) => d.tasks)
      .find((t) => t.id === taskId);

    if (!task) return;

    const user = await this.auth.getUser();
    if (!user) return;

    await vscode.window.withProgress(
      { location: vscode.ProgressLocation.Notification, title: "Running checks..." },
      async (progress) => {
        try {
          // Run local verification.
          const { passed, failureMessage, payload } = await runVerification([], workspaceRoot);

          if (!passed) {
            vscode.window.showErrorMessage(`Check failed: ${failureMessage}`);
            return;
          }

          progress.report({ message: "Submitting to Foundry..." });

          const result = await completeTask(
            user.token,
            this.enrollmentId!,
            taskId,
            payload
          );

          if (!result.passed) {
            this.panel.webview.postMessage({
              type: "checkFailed",
              message: result.failureMessage,
            });
            vscode.window.showWarningMessage(`Not quite: ${result.failureMessage}`);
            return;
          }

          // Show suggested commit message.
          if (result.suggestedCommitMessage) {
            this.panel.webview.postMessage({
              type: "taskComplete",
              taskId,
              suggestedCommitMessage: result.suggestedCommitMessage,
              commitMessageExplanation: result.commitMessageExplanation,
            });

            const copy = "Copy commit message";
            const action = await vscode.window.showInformationMessage(
              `✅ Task complete! Suggested commit: ${result.suggestedCommitMessage}`,
              copy
            );
            if (action === copy) {
              await vscode.env.clipboard.writeText(result.suggestedCommitMessage);
            }
          }

          await this.refresh();
        } catch (err: unknown) {
          vscode.window.showErrorMessage(`Submission failed: ${(err as Error).message}`);
        }
      }
    );
  }

  private render(state: RenderState) {
    this.panel.webview.html = generateHtml(state);
  }

  dispose() {
    this.disposables.forEach((d) => d.dispose());
  }
}

type RenderState =
  | { type: "signedOut" }
  | { type: "enroll"; user: AuthUser; streak: import("./api").StreakDto }
  | { type: "timeline"; user: AuthUser; streak: import("./api").StreakDto; timeline: TimelineResult };

function generateHtml(state: RenderState): string {
  const style = `
    <style>
      * { box-sizing: border-box; margin: 0; padding: 0; }
      body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); color: var(--vscode-foreground); background: var(--vscode-sideBar-background); padding: 12px; }
      h2 { font-size: 1.1em; margin-bottom: 8px; }
      p { opacity: 0.8; margin-bottom: 12px; line-height: 1.5; }
      button { background: var(--vscode-button-background); color: var(--vscode-button-foreground); border: none; padding: 6px 14px; border-radius: 3px; cursor: pointer; font-size: 0.9em; }
      button:hover { background: var(--vscode-button-hoverBackground); }
      button.secondary { background: var(--vscode-button-secondaryBackground); color: var(--vscode-button-secondaryForeground); }
      .streak { display: flex; gap: 12px; margin-bottom: 16px; padding: 10px; background: var(--vscode-editor-background); border-radius: 4px; }
      .streak-stat { text-align: center; }
      .streak-stat .value { font-size: 1.4em; font-weight: bold; }
      .streak-stat .label { font-size: 0.75em; opacity: 0.6; }
      .module { margin-bottom: 16px; }
      .module-title { font-weight: bold; margin-bottom: 6px; font-size: 0.9em; opacity: 0.7; text-transform: uppercase; letter-spacing: 0.05em; }
      .day { padding: 8px; background: var(--vscode-editor-background); border-radius: 4px; margin-bottom: 6px; }
      .day-title { font-weight: 600; margin-bottom: 2px; }
      .day-summary { font-size: 0.85em; opacity: 0.7; margin-bottom: 6px; }
      .day.complete .day-title::before { content: "✅ "; }
      .day.locked { opacity: 0.4; }
      .task { padding: 4px 8px; font-size: 0.85em; display: flex; align-items: center; gap: 8px; }
      .task.complete::before { content: "✓"; color: var(--vscode-testing-iconPassed); }
      .task.pending::before { content: "○"; opacity: 0.4; }
      .submit-btn { margin-top: 6px; }
      .header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
      .user { font-size: 0.85em; opacity: 0.7; }
      .lives { color: var(--vscode-testing-iconFailed); }
    </style>
  `;

  const vscode_api = `<script>const vscode = acquireVsCodeApi();</script>`;

  if (state.type === "signedOut") {
    return `<!DOCTYPE html><html><head>${style}</head><body>${vscode_api}
      <h2>Welcome to Foundry</h2>
      <p>Learn full-stack .NET by building a real project, one task at a time.</p>
      <button onclick="vscode.postMessage({command:'signIn'})">Sign in with GitHub</button>
    </body></html>`;
  }

  const { user, streak } = state;

  const streakHtml = `
    <div class="streak">
      <div class="streak-stat">
        <div class="value">🔥 ${streak.currentStreak}</div>
        <div class="label">Streak</div>
      </div>
      <div class="streak-stat">
        <div class="value">${streak.longestStreak}</div>
        <div class="label">Best</div>
      </div>
      <div class="streak-stat">
        <div class="value lives">${"❤️".repeat(streak.livesRemaining)}${"🖤".repeat(3 - streak.livesRemaining)}</div>
        <div class="label">Lives</div>
      </div>
    </div>
  `;

  const headerHtml = `
    <div class="header">
      <div class="user">@${user.username}</div>
      <button class="secondary" onclick="vscode.postMessage({command:'signOut'})">Sign out</button>
    </div>
  `;

  if (state.type === "enroll") {
    // Hardcode the first curriculum ID — will be dynamic in Phase 9.
    return `<!DOCTYPE html><html><head>${style}</head><body>${vscode_api}
      ${headerHtml}
      ${streakHtml}
      <h2>.NET Full-Stack</h2>
      <p>Eight modules covering C#, ASP.NET Core, EF Core, Docker, Git, and Azure.</p>
      <button onclick="vscode.postMessage({command:'enroll',curriculumId:'a1b2c3d4-e5f6-7890-abcd-ef1234567890'})">Start Learning</button>
    </body></html>`;
  }

  const { timeline } = state;

  const modulesHtml = timeline.modules.map((mod) => {
    const daysHtml = mod.days.map((day) => {
      const isLocked = !day.isStarted && !day.isComplete &&
        mod.days.filter(d => d.order < day.order).some(d => !d.isComplete);

      const tasksHtml = day.tasks.map((task) => `
        <div class="task ${task.isComplete ? "complete" : "pending"}">
          <span>${task.title}</span>
          ${!task.isComplete && !isLocked ? `<button class="submit-btn" onclick="vscode.postMessage({command:'submitTask',taskId:'${task.id}'})">Submit</button>` : ""}
        </div>
      `).join("");

      return `
        <div class="day ${day.isComplete ? "complete" : ""} ${isLocked ? "locked" : ""}">
          <div class="day-title">Day ${day.order}: ${day.title}</div>
          <div class="day-summary">${day.summary}</div>
          ${tasksHtml}
        </div>
      `;
    }).join("");

    return `
      <div class="module">
        <div class="module-title">Module ${mod.order}: ${mod.title}</div>
        ${daysHtml}
      </div>
    `;
  }).join("");

  return `<!DOCTYPE html><html><head>${style}</head><body>${vscode_api}
    ${headerHtml}
    ${streakHtml}
    <h2>${timeline.curriculumTitle}</h2>
    ${modulesHtml}
  </body></html>`;
}

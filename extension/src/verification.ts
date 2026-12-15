import * as vscode from "vscode";
import * as cp from "child_process";
import * as fs from "fs";
import * as path from "path";
import { promisify } from "util";
import simpleGit from "simple-git";

const exec = promisify(cp.exec);

export interface VerificationPayload {
  commitSha: string;
  commitMessage: string;
  commandOutput?: string;
  commandExitCode?: number;
  fileContents: Record<string, string>;
}

export interface VerificationCheckConfig {
  type: "CommandSucceeds" | "FileExists" | "FileContains" | "PatternMatches";
  configJson: string;
  order: number;
}

/** Runs all verification checks for a task locally and returns the payload to send to the API. */
export async function runVerification(
  checks: VerificationCheckConfig[],
  workspaceRoot: string
): Promise<{ passed: boolean; failureMessage?: string; payload: VerificationPayload }> {
  const git = simpleGit(workspaceRoot);

  // Get latest commit info.
  const log = await git.log({ maxCount: 1 });
  const latest = log.latest;

  if (!latest) {
    return {
      passed: false,
      failureMessage: "No commits found in this repository. Make a commit first.",
      payload: { commitSha: "", commitMessage: "", fileContents: {} },
    };
  }

  const commitSha = latest.hash;
  const commitMessage = latest.message;

  // Collect file contents for file-based checks.
  const fileContents: Record<string, string> = {};
  const filePaths = extractFilePaths(checks);

  for (const relPath of filePaths) {
    const absPath = path.join(workspaceRoot, relPath);
    if (fs.existsSync(absPath)) {
      try {
        fileContents[relPath] = fs.readFileSync(absPath, "utf-8");
      } catch {
        // File exists but can't be read — leave it out.
      }
    }
  }

  // Run command checks.
  let commandOutput: string | undefined;
  let commandExitCode: number | undefined;

  const commandCheck = checks
    .sort((a, b) => a.order - b.order)
    .find((c) => c.type === "CommandSucceeds");

  if (commandCheck) {
    const config = JSON.parse(commandCheck.configJson) as {
      command: string;
      workingDirectory?: string;
    };

    const cwd = config.workingDirectory
      ? path.join(workspaceRoot, config.workingDirectory.replace("${workspaceRoot}", ""))
      : workspaceRoot;

    try {
      const result = await exec(config.command, { cwd });
      commandOutput = result.stdout + result.stderr;
      commandExitCode = 0;
    } catch (err: unknown) {
      const execErr = err as { stdout?: string; stderr?: string; code?: number };
      commandOutput = (execErr.stdout ?? "") + (execErr.stderr ?? "");
      commandExitCode = execErr.code ?? 1;
    }
  }

  const payload: VerificationPayload = {
    commitSha,
    commitMessage,
    commandOutput,
    commandExitCode,
    fileContents,
  };

  return { passed: true, payload };
}

/** Gets the most recent commit from the workspace git repo. */
export async function getLatestCommit(
  workspaceRoot: string
): Promise<{ sha: string; message: string } | undefined> {
  try {
    const git = simpleGit(workspaceRoot);
    const log = await git.log({ maxCount: 1 });
    if (!log.latest) return undefined;
    return { sha: log.latest.hash, message: log.latest.message };
  } catch {
    return undefined;
  }
}

/** Watches for new commits and fires the callback when one is detected. */
export function watchForCommit(
  workspaceRoot: string,
  onCommit: (sha: string, message: string) => void
): vscode.Disposable {
  let lastSha: string | undefined;

  const check = async () => {
    const commit = await getLatestCommit(workspaceRoot);
    if (!commit) return;
    if (commit.sha !== lastSha) {
      lastSha = commit.sha;
      if (lastSha) {
        // Don't fire on initial population — only on new commits.
        onCommit(commit.sha, commit.message);
      }
    }
  };

  // Seed the initial SHA without firing.
  getLatestCommit(workspaceRoot).then((c) => {
    lastSha = c?.sha;
  });

  const interval = setInterval(check, 3000);
  return new vscode.Disposable(() => clearInterval(interval));
}

function extractFilePaths(checks: VerificationCheckConfig[]): string[] {
  const paths: string[] = [];
  for (const check of checks) {
    if (
      check.type === "FileExists" ||
      check.type === "FileContains" ||
      check.type === "PatternMatches"
    ) {
      try {
        const config = JSON.parse(check.configJson) as { path?: string };
        if (config.path) paths.push(config.path);
      } catch {
        // Invalid config — skip.
      }
    }
  }
  return [...new Set(paths)];
}

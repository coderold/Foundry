import * as vscode from "vscode";
import * as cp from "child_process";
import * as fs from "fs";
import * as os from "os";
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
  workspaceRoot: string | undefined
): Promise<{ passed: boolean; failureMessage?: string; payload: VerificationPayload }> {
  const filePaths = extractFilePaths(checks);
  const needsCommit = checks.some((c) => {
    if (c.type !== "PatternMatches") return false;
    try {
      const cfg = JSON.parse(c.configJson) as { target?: string };
      return !cfg.target || cfg.target === "commitMessage";
    } catch {
      return false;
    }
  });

  if (!workspaceRoot && (filePaths.length > 0 || needsCommit)) {
    return {
      passed: false,
      failureMessage: "Open your project folder in VS Code first.",
      payload: { commitSha: "", commitMessage: "", fileContents: {} },
    };
  }

  // Get latest commit info when a git repository exists.
  const latest = workspaceRoot ? await getLatestCommit(workspaceRoot) : undefined;

  if (!latest && needsCommit) {
    return {
      passed: false,
      failureMessage: "No commits found in this repository. Make a commit first.",
      payload: { commitSha: "", commitMessage: "", fileContents: {} },
    };
  }

  // Steps before `git init` / first commit (e.g. Module 0 setup) still require a valid
  // 7-40 char hex SHA and non-empty commit message on the API validator.
  const commitSha = latest?.sha ?? "0000000";
  const commitMessage = latest?.message ?? "setup";

  // Collect file contents for file-based checks.
  const fileContents: Record<string, string> = {};

  if (workspaceRoot) {
    for (const relPath of filePaths) {
      const absPath = path.join(workspaceRoot, relPath);
      if (fs.existsSync(absPath)) {
        try {
          const stat = fs.statSync(absPath);
          fileContents[relPath] = stat.isDirectory()
            ? ""
            : fs.readFileSync(absPath, "utf-8");
        } catch {
          // Entry exists but can't be read — leave it out.
        }
      }
    }
  }

  // Run command checks.
  let commandOutput: string | undefined;
  let commandExitCode: number | undefined;

  const commandCheck = [...checks]
    .sort((a, b) => a.order - b.order)
    .find((c) => c.type === "CommandSucceeds");

  if (commandCheck) {
    const config = JSON.parse(commandCheck.configJson) as {
      command: string;
      workingDirectory?: string;
    };

    const baseDir = workspaceRoot ?? os.homedir();
    let cwd = baseDir;
    if (config.workingDirectory) {
      const subDir = config.workingDirectory.replace("${workspaceRoot}", "").replace(/^\/+/, "");
      if (subDir) {
        const candidate = path.join(baseDir, subDir);
        if (fs.existsSync(candidate)) {
          cwd = candidate;
        } else if (workspaceRoot && path.basename(workspaceRoot) === subDir) {
          cwd = workspaceRoot;
        } else {
          return {
            passed: false,
            failureMessage: `Directory \`${subDir}\` was not found. Create it or open your project folder in VS Code first.`,
            payload: { commitSha, commitMessage, fileContents },
          };
        }
      }
    }

    try {
      const result = await exec(config.command, { cwd });
      commandOutput = result.stdout + result.stderr;
      commandExitCode = 0;
    } catch (err: unknown) {
      const execErr = err as { stdout?: string; stderr?: string; code?: number | string; message?: string };
      commandOutput = (execErr.stdout ?? "") + (execErr.stderr ?? "") || (execErr.message ?? "");
      commandExitCode = typeof execErr.code === "number" ? execErr.code : 1;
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
      const hadPrevious = lastSha !== undefined;
      lastSha = commit.sha;
      if (hadPrevious) {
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
    if (check.type === "FileExists" || check.type === "FileContains") {
      try {
        const config = JSON.parse(check.configJson) as { path?: string };
        if (config.path) paths.push(config.path);
      } catch {
        // Invalid config — skip.
      }
    } else if (check.type === "PatternMatches") {
      try {
        const config = JSON.parse(check.configJson) as { target?: string };
        if (config.target && config.target !== "commitMessage") {
          paths.push(config.target);
        }
      } catch {
        // Invalid config — skip.
      }
    }
  }
  return [...new Set(paths)];
}

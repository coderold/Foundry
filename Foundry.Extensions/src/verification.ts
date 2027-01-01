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

  // Collect file contents for file-based checks with path containment & size limits.
  const MAX_FILE_BYTES = 1_048_576; // 1 MB
  const fileContents: Record<string, string> = {};

  if (workspaceRoot) {
    for (const relPath of filePaths) {
      const safePath = resolveSafeWorkspacePath(workspaceRoot, relPath);
      if (!safePath) continue;
      try {
        const stat = fs.statSync(safePath);
        if (stat.isFile() && stat.size <= MAX_FILE_BYTES) {
          fileContents[relPath] = fs.readFileSync(safePath, "utf-8");
        }
      } catch {
        // Entry doesn't exist or can't be read — leave it out.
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
    let config: { command?: string; workingDirectory?: string };
    try {
      config = JSON.parse(commandCheck.configJson) as {
        command?: string;
        workingDirectory?: string;
      };
    } catch {
      return {
        passed: false,
        failureMessage: "Invalid CommandSucceeds configuration.",
        payload: { commitSha, commitMessage, fileContents },
      };
    }

    if (!config.command || typeof config.command !== "string") {
      return {
        passed: false,
        failureMessage: "CommandSucceeds check is missing a command.",
        payload: { commitSha, commitMessage, fileContents },
      };
    }

    let cwd = workspaceRoot ?? os.homedir();
    if (config.workingDirectory) {
      const subDir = config.workingDirectory
        .replace("${workspaceRoot}", "")
        .replace(/^[/\\]+/, "");

      if (subDir) {
        if (!workspaceRoot) {
          return {
            passed: false,
            failureMessage: "Open your project folder in VS Code first.",
            payload: { commitSha, commitMessage, fileContents },
          };
        }

        const safeDir = resolveSafeWorkspacePath(workspaceRoot, subDir);
        if (safeDir && fs.existsSync(safeDir) && fs.statSync(safeDir).isDirectory()) {
          cwd = safeDir;
        } else if (path.basename(workspaceRoot) === subDir) {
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
      const result = await exec(config.command, {
        cwd,
        timeout: 60_000,
        maxBuffer: 5 * 1024 * 1024,
      });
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

function resolveSafeWorkspacePath(workspaceRoot: string, relPath: string): string | undefined {
  if (!relPath || path.isAbsolute(relPath)) return undefined;
  const normalized = relPath.replace(/\\/g, "/");
  if (normalized.split("/").includes("..")) return undefined;

  try {
    const rootReal = fs.realpathSync(workspaceRoot);
    const candidate = path.resolve(rootReal, relPath);
    const targetReal = fs.realpathSync(candidate);
    const rel = path.relative(rootReal, targetReal);
    if (rel.startsWith("..") || path.isAbsolute(rel)) return undefined;
    return targetReal;
  } catch {
    return undefined;
  }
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

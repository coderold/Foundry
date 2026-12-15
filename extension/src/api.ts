import * as vscode from "vscode";

export interface TimelineTask {
  id: string;
  title: string;
  order: number;
  isComplete: boolean;
  commitSha: string | null;
}

export interface TimelineDay {
  id: string;
  title: string;
  summary: string;
  order: number;
  isStarted: boolean;
  isComplete: boolean;
  tasks: TimelineTask[];
}

export interface TimelineModule {
  id: string;
  title: string;
  order: number;
  days: TimelineDay[];
}

export interface TimelineResult {
  enrollmentId: string;
  curriculumTitle: string;
  currentStreak: number;
  longestStreak: number;
  livesRemaining: number;
  modules: TimelineModule[];
}

export interface StreakDto {
  currentStreak: number;
  longestStreak: number;
  livesRemaining: number;
  lastActivityDateLocal: string | null;
}

export interface CompleteTaskResult {
  passed: boolean;
  failureMessage: string | null;
  suggestedCommitMessage: string | null;
  commitMessageExplanation: string | null;
}

export interface Curriculum {
  id: string;
  title: string;
  description: string;
}

function apiUrl(): string {
  return vscode.workspace
    .getConfiguration("foundry")
    .get<string>("apiUrl", "https://foundry-api-coderold.azurewebsites.net")
    .replace(/\/$/, "");
}

async function request<T>(
  path: string,
  token: string | undefined,
  options: RequestInit = {}
): Promise<T> {
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(options.headers as Record<string, string>),
  };

  if (token) {
    headers["Authorization"] = `Bearer ${token}`;
  }

  const response = await fetch(`${apiUrl()}${path}`, {
    ...options,
    headers,
  });

  if (!response.ok) {
    const text = await response.text().catch(() => response.statusText);
    throw new Error(`API error ${response.status}: ${text}`);
  }

  return response.json() as Promise<T>;
}

export async function getTimeline(
  token: string,
  curriculumId: string
): Promise<TimelineResult> {
  return request<TimelineResult>(
    `/api/curricula/${curriculumId}/timeline`,
    token
  );
}

export async function getStreak(token: string): Promise<StreakDto> {
  return request<StreakDto>("/api/streak", token);
}

export async function enroll(
  token: string,
  curriculumId: string
): Promise<{ enrollmentId: string }> {
  return request<{ enrollmentId: string }>(
    `/api/curricula/${curriculumId}/enroll`,
    token,
    { method: "POST" }
  );
}

export async function completeTask(
  token: string,
  enrollmentId: string,
  taskId: string,
  payload: {
    commitSha: string;
    commitMessage: string;
    commandOutput?: string;
    commandExitCode?: number;
    fileContents?: Record<string, string>;
  }
): Promise<CompleteTaskResult> {
  return request<CompleteTaskResult>(
    `/api/enrollments/${enrollmentId}/tasks/${taskId}/complete`,
    token,
    { method: "POST", body: JSON.stringify(payload) }
  );
}

export function getAuthUrl(): string {
  return `${apiUrl()}/api/auth/github`;
}

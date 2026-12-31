import * as vscode from "vscode";

// ── DTOs matching the API responses ──────────────────────────────────────────

export interface VerificationCheckDto {
  type: "CommandSucceeds" | "FileExists" | "FileContains" | "PatternMatches";
  configJson: string;
  order: number;
}

export interface StepDto {
  id: string;
  title: string;
  body: string;
  tip: string;
  order: number;
  requiresVerification: boolean;
  isComplete: boolean;
  commitSha: string | null;
  suggestedCommitMessage: string;
  commitMessageExplanation: string;
  verificationChecks: VerificationCheckDto[];
}

export interface LessonDto {
  id: string;
  title: string;
  summary: string;
  concept: string;
  order: number;
  isStarted: boolean;
  isComplete: boolean;
  quizComplete: boolean;
  hasQuiz?: boolean;
  currentStepOrder: number;
  steps: StepDto[];
}

export interface ModuleDto {
  id: string;
  title: string;
  order: number;
  isFree: boolean;
  days: LessonDto[];
}

export interface TimelineResult {
  enrollmentId: string;
  curriculumTitle: string;
  currentStreak: number;
  longestStreak: number;
  livesRemaining: number;
  modules: ModuleDto[];
}

export interface StreakDto {
  currentStreak: number;
  longestStreak: number;
  livesRemaining: number;
  lastActivityDateLocal: string | null;
}

export interface CompleteStepResult {
  passed: boolean;
  failureMessage: string | null;
  suggestedCommitMessage: string | null;
  commitMessageExplanation: string | null;
}

export interface QuizQuestionDto {
  id: string;
  question: string;
  options: string[];
  order: number;
}

export interface GetQuizResult {
  lessonId: string;
  lessonTitle: string;
  alreadyPassed: boolean;
  questions: QuizQuestionDto[];
}

export interface QuizAnswerFeedback {
  questionId: string;
  question: string;
  chosenIndex: number;
  correctIndex: number;
  correct: boolean;
  explanation: string;
}

export interface SubmitQuizResult {
  passed: boolean;
  score: number;
  total: number;
  feedback: QuizAnswerFeedback[];
}

export interface LibraryEntryDto {
  lessonId: string;
  lessonTitle: string;
  concept: string;
  unlockedAt: string;
}

export interface LibraryModuleDto {
  id: string;
  title: string;
  order: number;
  entries: LibraryEntryDto[];
}

export interface LibraryResult {
  modules: LibraryModuleDto[];
}

// ── HTTP client ───────────────────────────────────────────────────────────────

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
  if (token) headers["Authorization"] = `Bearer ${token}`;

  const response = await fetch(`${apiUrl()}${path}`, { ...options, headers });

  if (!response.ok) {
    const text = await response.text().catch(() => response.statusText);
    throw new Error(`${response.status}: ${text}`);
  }

  return response.json() as Promise<T>;
}

// ── API calls ─────────────────────────────────────────────────────────────────

export const getTimeline = (token: string, curriculumId: string) =>
  request<TimelineResult>(`/api/curricula/${curriculumId}/timeline`, token);

export const getStreak = (token: string) =>
  request<StreakDto>("/api/streak", token);

export const enroll = (token: string, curriculumId: string) =>
  request<{ enrollmentId: string }>(
    `/api/curricula/${curriculumId}/enroll`, token, { method: "POST" });

export const completeStep = (
  token: string,
  enrollmentId: string,
  stepId: string,
  payload: {
    commitSha: string;
    commitMessage: string;
    commandOutput?: string;
    commandExitCode?: number;
    fileContents?: Record<string, string>;
  }
) =>
  request<CompleteStepResult>(
    `/api/enrollments/${enrollmentId}/steps/${stepId}/complete`,
    token,
    { method: "POST", body: JSON.stringify(payload) });

export const getQuiz = (token: string, enrollmentId: string, lessonId: string) =>
  request<GetQuizResult>(
    `/api/enrollments/${enrollmentId}/lessons/${lessonId}/quiz`, token);

export const submitQuiz = (
  token: string,
  enrollmentId: string,
  lessonId: string,
  answers: number[]
) =>
  request<SubmitQuizResult>(
    `/api/enrollments/${enrollmentId}/lessons/${lessonId}/quiz`,
    token,
    { method: "POST", body: JSON.stringify({ answers }) });

export const getLibrary = (token: string) =>
  request<LibraryResult>("/api/library", token);

export const getAuthUrl = () =>
  `${apiUrl()}/api/auth/github`;

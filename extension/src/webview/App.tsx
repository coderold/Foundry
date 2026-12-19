import { useState, useEffect, useCallback } from "react";
import { marked } from "marked";
import type {
  TimelineResult,
  TimelineModuleDto,
  TimelineDayDto,
  TimelineTaskDto,
  StreakDto,
} from "../api";

// VS Code webview API
declare function acquireVsCodeApi(): {
  postMessage(msg: unknown): void;
};
const vscode = acquireVsCodeApi();

// ── Types ─────────────────────────────────────────────────────────────────────

type AppState =
  | { type: "loading" }
  | { type: "signed_out" }
  | { type: "enroll"; username: string; streak: StreakDto }
  | { type: "timeline"; username: string; streak: StreakDto; timeline: TimelineResult }
  | { type: "lesson"; username: string; streak: StreakDto; timeline: TimelineResult; moduleIdx: number; lessonIdx: number };

interface CheckResult {
  passed: boolean;
  message: string | null;
  suggestedCommitMessage: string | null;
  commitMessageExplanation: string | null;
}

// ── Helpers ───────────────────────────────────────────────────────────────────

function renderMarkdown(md: string): string {
  return marked.parse(md, { breaks: true }) as string;
}

function totalLessons(mod: TimelineModuleDto) {
  return mod.days.length;
}

function completedLessons(mod: TimelineModuleDto) {
  return mod.days.filter((d) => d.isComplete).length;
}

function findActiveLesson(timeline: TimelineResult): [number, number] {
  for (let mi = 0; mi < timeline.modules.length; mi++) {
    const mod = timeline.modules[mi];
    for (let li = 0; li < mod.days.length; li++) {
      if (!mod.days[li].isComplete) return [mi, li];
    }
  }
  // All complete — point to last
  const mi = timeline.modules.length - 1;
  return [mi, timeline.modules[mi].days.length - 1];
}

// ── Components ────────────────────────────────────────────────────────────────

function Spinner() {
  return (
    <div style={{ padding: "24px", textAlign: "center", opacity: 0.5 }}>
      Loading...
    </div>
  );
}

function StreakBar({ streak }: { streak: StreakDto }) {
  const lives = Array.from({ length: 3 }, (_, i) => i < streak.livesRemaining);
  return (
    <div style={{
      display: "flex",
      alignItems: "center",
      gap: "12px",
      padding: "8px 12px",
      background: "var(--vscode-editor-background)",
      borderBottom: "1px solid var(--vscode-panel-border)",
      fontSize: "12px",
    }}>
      <span style={{ fontWeight: 600 }}>🔥 {streak.currentStreak}</span>
      <span style={{ opacity: 0.6 }}>streak</span>
      <span style={{ marginLeft: "auto", display: "flex", gap: "3px" }}>
        {lives.map((alive, i) => (
          <span key={i} style={{ opacity: alive ? 1 : 0.25 }}>❤️</span>
        ))}
      </span>
    </div>
  );
}

function ModuleProgressStrip({ timeline, activeModuleIdx, onModuleClick }: {
  timeline: TimelineResult;
  activeModuleIdx: number;
  onModuleClick: (idx: number) => void;
}) {
  return (
    <div style={{
      display: "flex",
      gap: "4px",
      padding: "8px 12px",
      background: "var(--vscode-sideBar-background)",
      borderBottom: "1px solid var(--vscode-panel-border)",
      alignItems: "center",
    }}>
      {timeline.modules.map((mod, idx) => {
        const done = completedLessons(mod);
        const total = totalLessons(mod);
        const pct = total > 0 ? done / total : 0;
        const isActive = idx === activeModuleIdx;
        return (
          <button
            key={mod.id}
            onClick={() => onModuleClick(idx)}
            title={`Module ${mod.order}: ${mod.title} (${done}/${total})`}
            style={{
              flex: 1,
              height: "6px",
              border: "none",
              borderRadius: "3px",
              cursor: "pointer",
              padding: 0,
              background: isActive
                ? "var(--vscode-focusBorder)"
                : pct === 1
                ? "var(--vscode-testing-iconPassed)"
                : "var(--vscode-panel-border)",
              opacity: isActive ? 1 : 0.7,
              position: "relative",
              overflow: "hidden",
            }}
          >
            {pct > 0 && pct < 1 && (
              <span style={{
                position: "absolute",
                left: 0,
                top: 0,
                height: "100%",
                width: `${pct * 100}%`,
                background: "var(--vscode-testing-iconPassed)",
                opacity: 0.6,
              }} />
            )}
          </button>
        );
      })}
    </div>
  );
}

function SignedOutScreen() {
  return (
    <div style={{ padding: "24px 16px" }}>
      <div style={{ marginBottom: "16px" }}>
        <div style={{ fontSize: "16px", fontWeight: 700, marginBottom: "6px" }}>
          .NET Foundry
        </div>
        <div style={{ fontSize: "12px", opacity: 0.7, lineHeight: 1.6 }}>
          Learn full-stack .NET by building a real project — one task at a time, one commit at a time.
        </div>
      </div>
      <button
        onClick={() => vscode.postMessage({ command: "signIn" })}
        style={btnStyle("primary")}
      >
        Sign in with GitHub
      </button>
    </div>
  );
}

function EnrollScreen({ username, streak }: { username: string; streak: StreakDto }) {
  return (
    <div>
      <StreakBar streak={streak} />
      <div style={{ padding: "16px" }}>
        <div style={{ fontSize: "11px", opacity: 0.5, marginBottom: "12px" }}>
          @{username}
        </div>
        <div style={{ fontWeight: 700, fontSize: "15px", marginBottom: "8px" }}>
          Evently
        </div>
        <div style={{ fontSize: "12px", opacity: 0.75, lineHeight: 1.6, marginBottom: "16px" }}>
          Build a real event booking platform. 8 modules covering C#, ASP.NET Core, EF Core, Docker, and React.
        </div>
        <button
          onClick={() => vscode.postMessage({ command: "enroll", curriculumId: "a1b2c3d4-e5f6-7890-abcd-ef1234567890" })}
          style={btnStyle("primary")}
        >
          Start Learning
        </button>
      </div>
    </div>
  );
}

function LessonView({
  username,
  streak,
  timeline,
  moduleIdx,
  lessonIdx,
  onBack,
  onModuleClick,
}: {
  username: string;
  streak: StreakDto;
  timeline: TimelineResult;
  moduleIdx: number;
  lessonIdx: number;
  onBack: () => void;
  onModuleClick: (idx: number) => void;
}) {
  const mod = timeline.modules[moduleIdx];
  const lesson = mod.days[lessonIdx];
  const [checkResult, setCheckResult] = useState<CheckResult | null>(null);
  const [checking, setChecking] = useState(false);
  const [copied, setCopied] = useState(false);

  // Reset state when lesson changes
  useEffect(() => {
    setCheckResult(null);
    setCopied(false);
  }, [lesson.id]);

  // Listen for messages from the extension
  useEffect(() => {
    const handler = (event: MessageEvent) => {
      const msg = event.data;
      if (msg.type === "taskComplete") {
        setCheckResult({
          passed: true,
          message: null,
          suggestedCommitMessage: msg.suggestedCommitMessage,
          commitMessageExplanation: msg.commitMessageExplanation,
        });
        setChecking(false);
      } else if (msg.type === "checkFailed") {
        setCheckResult({
          passed: false,
          message: msg.message,
          suggestedCommitMessage: null,
          commitMessageExplanation: null,
        });
        setChecking(false);
      }
    };
    window.addEventListener("message", handler);
    return () => window.removeEventListener("message", handler);
  }, []);

  const activeTask = lesson.tasks.find((t) => !t.isComplete) ?? lesson.tasks[lesson.tasks.length - 1];

  function handleCheck() {
    if (!activeTask) return;
    setChecking(true);
    setCheckResult(null);
    vscode.postMessage({ command: "submitTask", taskId: activeTask.id });
  }

  function handleCopy(text: string) {
    vscode.postMessage({ command: "copyToClipboard", text });
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  }

  const doneCount = lesson.tasks.filter((t) => t.isComplete).length;
  const totalCount = lesson.tasks.length;

  return (
    <div style={{ display: "flex", flexDirection: "column", height: "100%" }}>
      <StreakBar streak={streak} />
      <ModuleProgressStrip
        timeline={timeline}
        activeModuleIdx={moduleIdx}
        onModuleClick={onModuleClick}
      />

      {/* Breadcrumb */}
      <div style={{
        display: "flex",
        alignItems: "center",
        gap: "6px",
        padding: "8px 12px",
        fontSize: "11px",
        opacity: 0.6,
        borderBottom: "1px solid var(--vscode-panel-border)",
      }}>
        <button onClick={onBack} style={btnStyle("ghost", "11px")}>
          ← Modules
        </button>
        <span>/</span>
        <span>Module {mod.order}</span>
        <span>/</span>
        <span style={{ opacity: 1, fontWeight: 600 }}>Lesson {lesson.order}</span>
      </div>

      <div style={{ flex: 1, overflowY: "auto", padding: "0 0 24px" }}>
        {/* Lesson header */}
        <div style={{ padding: "12px 14px 0" }}>
          <div style={{ fontSize: "14px", fontWeight: 700, marginBottom: "4px" }}>
            {lesson.title}
          </div>
          <div style={{ display: "flex", alignItems: "center", gap: "8px" }}>
            <div style={{
              height: "4px",
              flex: 1,
              background: "var(--vscode-panel-border)",
              borderRadius: "2px",
              overflow: "hidden",
            }}>
              <div style={{
                height: "100%",
                width: `${totalCount > 0 ? (doneCount / totalCount) * 100 : 0}%`,
                background: "var(--vscode-testing-iconPassed)",
                borderRadius: "2px",
                transition: "width 0.3s ease",
              }} />
            </div>
            <span style={{ fontSize: "10px", opacity: 0.5, whiteSpace: "nowrap" }}>
              {doneCount}/{totalCount} tasks
            </span>
          </div>
        </div>

        {/* Concept (markdown) */}
        {lesson.concept && (
          <div
            style={{
              padding: "12px 14px",
              fontSize: "12px",
              lineHeight: 1.7,
              color: "var(--vscode-foreground)",
            }}
            className="concept-content"
            dangerouslySetInnerHTML={{ __html: renderMarkdown(lesson.concept) }}
          />
        )}

        {/* Task separator */}
        <div style={{
          margin: "0 14px",
          borderTop: "1px solid var(--vscode-panel-border)",
          paddingTop: "12px",
        }}>
          {/* Completed tasks */}
          {lesson.tasks.filter((t) => t.isComplete).map((task) => (
            <div key={task.id} style={{
              display: "flex",
              alignItems: "flex-start",
              gap: "8px",
              padding: "6px 0",
              opacity: 0.5,
            }}>
              <span style={{ color: "var(--vscode-testing-iconPassed)", marginTop: "1px" }}>✓</span>
              <span style={{ fontSize: "12px", textDecoration: "line-through" }}>{task.title}</span>
            </div>
          ))}

          {/* Active task */}
          {activeTask && !lesson.isComplete && (
            <div style={{
              background: "var(--vscode-editor-background)",
              border: "1px solid var(--vscode-focusBorder)",
              borderRadius: "6px",
              padding: "12px",
              marginTop: "4px",
            }}>
              <div style={{ fontSize: "12px", fontWeight: 600, marginBottom: "8px" }}>
                {activeTask.title}
              </div>

              {/* Check result */}
              {checkResult && (
                <div style={{
                  padding: "8px 10px",
                  borderRadius: "4px",
                  marginBottom: "10px",
                  fontSize: "12px",
                  background: checkResult.passed
                    ? "color-mix(in srgb, var(--vscode-testing-iconPassed) 15%, transparent)"
                    : "color-mix(in srgb, var(--vscode-testing-iconFailed) 15%, transparent)",
                  border: `1px solid ${checkResult.passed ? "var(--vscode-testing-iconPassed)" : "var(--vscode-testing-iconFailed)"}`,
                  color: checkResult.passed
                    ? "var(--vscode-testing-iconPassed)"
                    : "var(--vscode-testing-iconFailed)",
                  lineHeight: 1.5,
                }}>
                  {checkResult.passed ? "✓ All checks passed!" : `✗ ${checkResult.message}`}
                </div>
              )}

              {/* Commit guidance — shown after passing */}
              {checkResult?.passed && checkResult.suggestedCommitMessage && (
                <div style={{
                  background: "var(--vscode-sideBar-background)",
                  border: "1px solid var(--vscode-panel-border)",
                  borderRadius: "4px",
                  padding: "10px 12px",
                  marginBottom: "10px",
                  fontSize: "12px",
                }}>
                  <div style={{ fontWeight: 600, marginBottom: "6px" }}>
                    Now make your commit
                  </div>
                  <div style={{ opacity: 0.8, marginBottom: "8px", lineHeight: 1.5 }}>
                    {checkResult.commitMessageExplanation}
                  </div>
                  <div style={{
                    display: "flex",
                    alignItems: "center",
                    gap: "8px",
                    background: "var(--vscode-editor-background)",
                    border: "1px solid var(--vscode-panel-border)",
                    borderRadius: "4px",
                    padding: "6px 10px",
                    fontFamily: "var(--vscode-editor-font-family, monospace)",
                    fontSize: "11px",
                  }}>
                    <span style={{ flex: 1, wordBreak: "break-all" }}>
                      git commit -m "{checkResult.suggestedCommitMessage}"
                    </span>
                    <button
                      onClick={() => handleCopy(`git commit -m "${checkResult.suggestedCommitMessage}"`)}
                      style={btnStyle("ghost", "11px")}
                    >
                      {copied ? "Copied!" : "Copy"}
                    </button>
                  </div>
                </div>
              )}

              <button
                onClick={handleCheck}
                disabled={checking || lesson.isComplete}
                style={btnStyle("primary", "12px", checking || lesson.isComplete)}
              >
                {checking ? "Checking..." : "Check my work"}
              </button>
            </div>
          )}

          {/* All done */}
          {lesson.isComplete && (
            <div style={{
              padding: "12px",
              textAlign: "center",
              fontSize: "12px",
              color: "var(--vscode-testing-iconPassed)",
              marginTop: "8px",
            }}>
              ✓ Lesson complete
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

function ModuleListScreen({
  username,
  streak,
  timeline,
  onSelectLesson,
}: {
  username: string;
  streak: StreakDto;
  timeline: TimelineResult;
  onSelectLesson: (moduleIdx: number, lessonIdx: number) => void;
}) {
  const [expanded, setExpanded] = useState<number | null>(() => {
    const [mi] = findActiveLesson(timeline);
    return mi;
  });

  return (
    <div>
      <StreakBar streak={streak} />
      <div style={{ padding: "10px 12px 4px", display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <div style={{ fontSize: "13px", fontWeight: 700 }}>{timeline.curriculumTitle}</div>
        <div style={{ fontSize: "11px", opacity: 0.5 }}>@{username}</div>
      </div>

      {timeline.modules.map((mod, mi) => {
        const done = completedLessons(mod);
        const total = totalLessons(mod);
        const pct = total > 0 ? done / total : 0;
        const isExpanded = expanded === mi;

        return (
          <div key={mod.id} style={{ borderBottom: "1px solid var(--vscode-panel-border)" }}>
            <button
              onClick={() => setExpanded(isExpanded ? null : mi)}
              style={{
                width: "100%",
                display: "flex",
                alignItems: "center",
                gap: "10px",
                padding: "10px 12px",
                background: "none",
                border: "none",
                cursor: "pointer",
                color: "var(--vscode-foreground)",
                textAlign: "left",
              }}
            >
              <span style={{
                width: "20px",
                height: "20px",
                borderRadius: "50%",
                background: pct === 1
                  ? "var(--vscode-testing-iconPassed)"
                  : "var(--vscode-panel-border)",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                fontSize: "10px",
                fontWeight: 700,
                flexShrink: 0,
                color: pct === 1 ? "#fff" : "var(--vscode-foreground)",
              }}>
                {pct === 1 ? "✓" : mod.order}
              </span>
              <div style={{ flex: 1, minWidth: 0 }}>
                <div style={{ fontSize: "12px", fontWeight: 600, marginBottom: "2px" }}>
                  {mod.title}
                </div>
                <div style={{
                  height: "3px",
                  background: "var(--vscode-panel-border)",
                  borderRadius: "2px",
                  overflow: "hidden",
                }}>
                  <div style={{
                    height: "100%",
                    width: `${pct * 100}%`,
                    background: "var(--vscode-testing-iconPassed)",
                    borderRadius: "2px",
                  }} />
                </div>
              </div>
              <span style={{ fontSize: "10px", opacity: 0.5 }}>{done}/{total}</span>
              <span style={{ fontSize: "10px", opacity: 0.4 }}>{isExpanded ? "▲" : "▼"}</span>
            </button>

            {isExpanded && (
              <div style={{ padding: "0 12px 8px 42px" }}>
                {mod.days.map((lesson, li) => (
                  <button
                    key={lesson.id}
                    onClick={() => onSelectLesson(mi, li)}
                    style={{
                      display: "flex",
                      alignItems: "center",
                      gap: "8px",
                      width: "100%",
                      padding: "6px 8px",
                      background: "none",
                      border: "none",
                      cursor: "pointer",
                      color: "var(--vscode-foreground)",
                      textAlign: "left",
                      borderRadius: "4px",
                    }}
                    onMouseEnter={(e) => {
                      (e.currentTarget as HTMLButtonElement).style.background =
                        "var(--vscode-list-hoverBackground)";
                    }}
                    onMouseLeave={(e) => {
                      (e.currentTarget as HTMLButtonElement).style.background = "none";
                    }}
                  >
                    <span style={{
                      fontSize: "11px",
                      color: lesson.isComplete
                        ? "var(--vscode-testing-iconPassed)"
                        : "var(--vscode-panel-border)",
                    }}>
                      {lesson.isComplete ? "✓" : "○"}
                    </span>
                    <span style={{
                      fontSize: "12px",
                      opacity: lesson.isComplete ? 0.6 : 1,
                    }}>
                      {lesson.title}
                    </span>
                  </button>
                ))}
              </div>
            )}
          </div>
        );
      })}
    </div>
  );
}

// ── Styles ────────────────────────────────────────────────────────────────────

function btnStyle(
  variant: "primary" | "ghost",
  fontSize = "12px",
  disabled = false
): React.CSSProperties {
  const base: React.CSSProperties = {
    fontSize,
    border: "none",
    borderRadius: "4px",
    cursor: disabled ? "not-allowed" : "pointer",
    padding: variant === "primary" ? "7px 14px" : "4px 8px",
    opacity: disabled ? 0.5 : 1,
    fontFamily: "inherit",
  };
  if (variant === "primary") {
    return {
      ...base,
      background: "var(--vscode-button-background)",
      color: "var(--vscode-button-foreground)",
    };
  }
  return {
    ...base,
    background: "none",
    color: "var(--vscode-foreground)",
    opacity: disabled ? 0.5 : 0.7,
  };
}

// ── Root App ──────────────────────────────────────────────────────────────────

export function App() {
  const [state, setState] = useState<AppState>({ type: "loading" });

  useEffect(() => {
    const handler = (event: MessageEvent) => {
      const msg = event.data;
      switch (msg.type) {
        case "signedOut":
          setState({ type: "signed_out" });
          break;
        case "enroll":
          setState({ type: "enroll", username: msg.username, streak: msg.streak });
          break;
        case "timeline": {
          const [mi, li] = findActiveLesson(msg.timeline);
          setState({
            type: "lesson",
            username: msg.username,
            streak: msg.streak,
            timeline: msg.timeline,
            moduleIdx: mi,
            lessonIdx: li,
          });
          break;
        }
        case "streakUpdate":
          setState((prev) => {
            if (prev.type === "lesson" || prev.type === "timeline" || prev.type === "enroll") {
              return { ...prev, streak: msg.streak };
            }
            return prev;
          });
          break;
      }
    };
    window.addEventListener("message", handler);
    // Tell the extension the webview is ready
    vscode.postMessage({ command: "ready" });
    return () => window.removeEventListener("message", handler);
  }, []);

  if (state.type === "loading") return <Spinner />;
  if (state.type === "signed_out") return <SignedOutScreen />;
  if (state.type === "enroll") return <EnrollScreen username={state.username} streak={state.streak} />;

  if (state.type === "timeline") {
    return (
      <ModuleListScreen
        username={state.username}
        streak={state.streak}
        timeline={state.timeline}
        onSelectLesson={(mi, li) =>
          setState({ ...state, type: "lesson", moduleIdx: mi, lessonIdx: li })
        }
      />
    );
  }

  if (state.type === "lesson") {
    return (
      <LessonView
        username={state.username}
        streak={state.streak}
        timeline={state.timeline}
        moduleIdx={state.moduleIdx}
        lessonIdx={state.lessonIdx}
        onBack={() => setState({ ...state, type: "timeline" })}
        onModuleClick={(mi) => setState({ ...state, moduleIdx: mi, lessonIdx: 0 })}
      />
    );
  }

  return null;
}

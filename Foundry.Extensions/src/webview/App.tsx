import { useState, useEffect, useRef } from "react";
import { marked } from "marked";
import type {
  TimelineResult,
  ModuleDto,
  LessonDto,
  StepDto,
  StreakDto,
  GetQuizResult,
  SubmitQuizResult,
  LibraryResult,
} from "../api";

declare function acquireVsCodeApi(): {
  postMessage(msg: unknown): void;
};
const vscode = acquireVsCodeApi();

const safeRenderer = new marked.Renderer();
safeRenderer.html = ({ text }) =>
  text
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
safeRenderer.link = function ({ href, title, tokens }) {
  const safeHref = href && /^(https?:\/\/|#)/i.test(href.trim()) ? href.trim() : "#";
  const escapedHref = safeHref.replace(/&/g, "&amp;").replace(/"/g, "&quot;");
  const titleAttr = title ? ` title="${title.replace(/&/g, "&amp;").replace(/"/g, "&quot;")}"` : "";
  // Render link text through the inline parser so nested raw HTML still goes
  // through the escaping `html` renderer above (raw `text` would bypass it).
  const inner = this.parser.parseInline(tokens);
  return `<a href="${escapedHref}"${titleAttr}>${inner}</a>`;
};

function md(text: string) {
  return { __html: marked.parse(text, { breaks: true, renderer: safeRenderer }) as string };
}

function escapeShellDoubleQuotes(value: string): string {
  return value.replace(/([\\"`$])/g, "\\$1");
}

// ── State machine ─────────────────────────────────────────────────────────────

type Screen =
  | { name: "loading" }
  | { name: "load_error"; message: string }
  | { name: "signed_out" }
  | { name: "enroll"; username: string; displayName: string; streak: StreakDto }
  | { name: "modules"; username: string; displayName: string; streak: StreakDto; timeline: TimelineResult }
  | { name: "profile"; username: string; displayName: string; streak: StreakDto; timeline: TimelineResult }
  | { name: "step"; username: string; displayName: string; streak: StreakDto; timeline: TimelineResult; moduleIdx: number; lessonIdx: number; stepIdx: number }
  | { name: "quiz"; username: string; displayName: string; streak: StreakDto; timeline: TimelineResult; moduleIdx: number; lessonIdx: number }
  | { name: "quiz_result"; username: string; displayName: string; streak: StreakDto; timeline: TimelineResult; moduleIdx: number; lessonIdx: number; result: SubmitQuizResult }
  | { name: "library"; username: string; displayName: string; streak: StreakDto; timeline: TimelineResult; library: LibraryResult };

// ── Helpers ───────────────────────────────────────────────────────────────────

function findActiveStep(timeline: TimelineResult): [number, number, number] {
  for (let mi = 0; mi < timeline.modules.length; mi++) {
    const mod = timeline.modules[mi];
    for (let li = 0; li < mod.days.length; li++) {
      const lesson = mod.days[li];
      if (!lesson.isComplete || !lesson.quizComplete) {
        const stepIdx = Math.max(0, (lesson.currentStepOrder ?? 1) - 1);
        const maxIdx = Math.max(0, lesson.steps.length - 1);
        return [mi, li, Math.min(stepIdx, maxIdx)];
      }
    }
  }
  if (timeline.modules.length === 0) return [0, 0, 0];
  for (let mi = timeline.modules.length - 1; mi >= 0; mi--) {
    const mod = timeline.modules[mi];
    if (mod.days.length > 0) {
      const li = mod.days.length - 1;
      const maxIdx = Math.max(0, mod.days[li].steps.length - 1);
      return [mi, li, maxIdx];
    }
  }
  return [0, 0, 0];
}

function completedLessons(mod: ModuleDto) {
  return mod.days.filter(d => d.isComplete && d.quizComplete).length;
}

function findNextLesson(
  timeline: TimelineResult,
  moduleIdx: number,
  lessonIdx: number
): [number, number] | null {
  const mod = timeline.modules[moduleIdx];
  if (mod && lessonIdx + 1 < mod.days.length) return [moduleIdx, lessonIdx + 1];
  for (let mi = moduleIdx + 1; mi < timeline.modules.length; mi++) {
    if (timeline.modules[mi].days.length > 0) return [mi, 0];
  }
  return null;
}

// ── Design tokens (VS Code CSS vars) ─────────────────────────────────────────

const c = {
  bg: "var(--vscode-sideBar-background)",
  surface: "var(--vscode-editor-background)",
  border: "var(--vscode-panel-border)",
  fg: "var(--vscode-foreground)",
  muted: "var(--vscode-descriptionForeground)",
  primary: "var(--vscode-button-background)",
  primaryFg: "var(--vscode-button-foreground)",
  primaryHover: "var(--vscode-button-hoverBackground)",
  passed: "#10b981",
  failed: "#f43f5e",
  focus: "#6366f1",
  link: "var(--vscode-textLink-foreground)",
  listHover: "var(--vscode-list-hoverBackground)",
  indigo: "#6366f1",
  indigoSoft: "#818cf8",
  amber: "#f59e0b",
  violet: "#a855f7",
  sky: "#0ea5e9",
};

const moduleColors = [
  "#6366f1", "#8b5cf6", "#0ea5e9", "#10b981", "#f59e0b",
  "#ec4899", "#14b8a6", "#f97316", "#3b82f6", "#a855f7",
];

// ── Primitive components ──────────────────────────────────────────────────────

function Spinner({ size = 14, color = "currentColor" }: { size?: number; color?: string }) {
  return (
    <span
      className="foundry-spinner"
      aria-hidden="true"
      style={{
        width: `${size}px`,
        height: `${size}px`,
        borderColor: `color-mix(in srgb, ${color} 25%, transparent)`,
        borderTopColor: color,
      }}
    />
  );
}

function Btn({
  children, onClick, variant = "primary", disabled = false, style = {}
}: {
  children: React.ReactNode;
  onClick?: () => void;
  variant?: "primary" | "secondary" | "ghost";
  disabled?: boolean;
  style?: React.CSSProperties;
}) {
  const base: React.CSSProperties = {
    display: "inline-flex",
    alignItems: "center",
    justifyContent: "center",
    gap: "6px",
    fontFamily: "inherit",
    fontSize: "12px",
    border: "none",
    borderRadius: "4px",
    cursor: disabled ? "not-allowed" : "pointer",
    opacity: disabled ? 0.5 : 1,
    padding: variant === "ghost" ? "3px 6px" : "7px 14px",
    ...style,
  };
  if (variant === "primary") {
    return <button style={{ ...base, background: c.primary, color: c.primaryFg }} onClick={onClick} disabled={disabled}>{children}</button>;
  }
  if (variant === "secondary") {
    return <button style={{ ...base, background: c.surface, color: c.fg, border: `1px solid ${c.border}` }} onClick={onClick} disabled={disabled}>{children}</button>;
  }
  return <button style={{ ...base, background: "none", color: c.muted }} onClick={onClick} disabled={disabled}>{children}</button>;
}

function StreakBar({ streak, onLibrary, onProfile, showLibraryButton = true, showProfileButton = true }: {
  streak: StreakDto;
  onLibrary: () => void;
  onProfile?: () => void;
  showLibraryButton?: boolean;
  showProfileButton?: boolean;
}) {
  const lives = Array.from({ length: 3 }, (_, i) => i < streak.livesRemaining);
  return (
    <div
      style={{
        display: "flex",
        alignItems: "center",
        gap: "8px",
        padding: "7px 12px",
        borderBottom: `1px solid ${c.border}`,
        fontSize: "11px",
        background: `linear-gradient(90deg, color-mix(in srgb, ${c.indigo} 12%, var(--vscode-editor-background)), color-mix(in srgb, ${c.amber} 8%, var(--vscode-editor-background)))`,
      }}
    >
      <span
        style={{
          display: "inline-flex",
          alignItems: "center",
          gap: "4px",
          padding: "2px 7px",
          borderRadius: "999px",
          background: `color-mix(in srgb, ${c.amber} 18%, transparent)`,
          border: `1px solid color-mix(in srgb, ${c.amber} 40%, transparent)`,
          color: c.amber,
          fontWeight: 700,
        }}
      >
        🔥 {streak.currentStreak}d
      </span>
      <span style={{ color: c.muted, fontSize: "10px" }}>streak</span>
      <span style={{ display: "flex", gap: "3px", marginLeft: "auto" }}>
        {lives.map((alive, i) => (
          <span key={i} style={{ opacity: alive ? 1 : 0.2, filter: alive ? "none" : "grayscale(1)" }}>❤️</span>
        ))}
      </span>
      {showLibraryButton && (
        <button
          onClick={onLibrary}
          title="Knowledge Library"
          style={{
            background: `color-mix(in srgb, ${c.indigo} 16%, transparent)`,
            border: `1px solid color-mix(in srgb, ${c.indigo} 35%, transparent)`,
            borderRadius: "4px",
            cursor: "pointer",
            fontSize: "12px",
            padding: "2px 6px",
            color: c.fg,
          }}
        >
          📚
        </button>
      )}
      {showProfileButton && onProfile && (
        <button
          onClick={onProfile}
          title="Profile"
          style={{
            background: `color-mix(in srgb, ${c.violet} 16%, transparent)`,
            border: `1px solid color-mix(in srgb, ${c.violet} 35%, transparent)`,
            borderRadius: "4px",
            cursor: "pointer",
            fontSize: "12px",
            padding: "2px 6px",
            color: c.fg,
          }}
        >
          👤
        </button>
      )}
    </div>
  );
}

function ModuleStrip({ timeline, activeModuleIdx, onModuleClick }: {
  timeline: TimelineResult;
  activeModuleIdx: number;
  onModuleClick: (idx: number) => void;
}) {
  return (
    <div style={{ display: "flex", gap: "4px", padding: "6px 12px", borderBottom: `1px solid ${c.border}`, background: c.bg }}>
      {timeline.modules.map((mod, idx) => {
        const done = completedLessons(mod);
        const total = mod.days.length;
        const pct = total > 0 ? done / total : 0;
        const isActive = idx === activeModuleIdx;
        const accent = moduleColors[idx % moduleColors.length];
        return (
          <button
            key={mod.id}
            onClick={() => onModuleClick(idx)}
            title={`M${mod.order}: ${mod.title} (${done}/${total})`}
            style={{
              flex: 1,
              height: "6px",
              border: "none",
              borderRadius: "999px",
              cursor: "pointer",
              padding: 0,
              position: "relative",
              overflow: "hidden",
              background: isActive ? accent : pct === 1 ? c.passed : c.border,
              opacity: isActive ? 1 : pct === 1 ? 0.85 : 0.55,
              boxShadow: isActive ? `0 0 6px color-mix(in srgb, ${accent} 60%, transparent)` : "none",
            }}
          >
            {pct > 0 && pct < 1 && (
              <span style={{ position: "absolute", left: 0, top: 0, height: "100%", width: `${pct * 100}%`, background: c.passed, opacity: 0.7 }} />
            )}
          </button>
        );
      })}
    </div>
  );
}

// ── Screens ───────────────────────────────────────────────────────────────────

const PET_TIPS = [
  "Small commits are easy to understand and undo.",
  "Read error messages from the top line down.",
  "Stuck? Check your terminal is inside the Evently folder.",
  "Ctrl + ` opens the integrated terminal fast.",
  "Try typing the code yourself — it sticks way better.",
  "Don't forget to commit after passing a check!",
  "One step a day keeps your streak alive.",
];

function PixelPet({ contextTip }: { contextTip?: string | null }) {
  const [bubble, setBubble] = useState<string | null>(null);
  const [tipIdx, setTipIdx] = useState(0);
  const timerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  const showMessage = (text: string, autoHideMs = 7000) => {
    setBubble(text);
    if (timerRef.current) clearTimeout(timerRef.current);
    timerRef.current = setTimeout(() => setBubble(null), autoHideMs);
  };

  useEffect(() => {
    return () => {
      if (timerRef.current) clearTimeout(timerRef.current);
    };
  }, []);

  // Occasionally surface a subtle tip every ~90 seconds while active.
  useEffect(() => {
    const interval = setInterval(() => {
      const next = contextTip || PET_TIPS[Math.floor(Math.random() * PET_TIPS.length)];
      showMessage(next, 6500);
    }, 90_000);
    return () => clearInterval(interval);
  }, [contextTip]);

  function handleClick() {
    if (bubble) {
      setBubble(null);
      if (timerRef.current) clearTimeout(timerRef.current);
      return;
    }
    if (contextTip && tipIdx === 0) {
      setTipIdx(1);
      showMessage(contextTip, 8000);
      return;
    }
    const msg = PET_TIPS[tipIdx % PET_TIPS.length];
    setTipIdx(i => i + 1);
    showMessage(msg, 7500);
  }

  return (
    <div className="foundry-pet-wrap" aria-live="polite">
      {bubble && (
        <div
          className="foundry-pet-bubble"
          role="status"
          onClick={() => setBubble(null)}
          title="Click to dismiss"
          style={{ cursor: "pointer" }}
        >
          {bubble}
        </div>
      )}
      <button
        type="button"
        className="foundry-pet-btn"
        onClick={handleClick}
        title="Forge Buddy — click for a quick tip"
        aria-label="Forge Buddy companion — click for a quick tip"
      >
        {/* Crisp 12x12 pixel-art forge sprite */}
        <svg
          width="30"
          height="30"
          viewBox="0 0 12 12"
          shapeRendering="crispEdges"
          aria-hidden="true"
          style={{ display: "block" }}
        >
          {/* Flickering amber flame spark on head */}
          <g className="foundry-pet-spark">
            <rect x="5" y="0" width="2" height="2" fill="#f59e0b" />
            <rect x="4" y="2" width="4" height="1" fill="#fcd34d" />
          </g>
          {/* Indigo pixel body */}
          <rect x="3" y="3" width="6" height="1" fill="#818cf8" />
          <rect x="2" y="4" width="8" height="4" fill="#6366f1" />
          <rect x="3" y="4" width="6" height="1" fill="#818cf8" />
          {/* Little arms */}
          <rect x="1" y="5" width="1" height="2" fill="#4f46e5" />
          <rect x="10" y="5" width="1" height="2" fill="#4f46e5" />
          {/* Blinking eyes */}
          <g className="foundry-pet-eyes">
            <rect x="4" y="5" width="1" height="2" fill="#fef3c7" />
            <rect x="7" y="5" width="1" height="2" fill="#fef3c7" />
          </g>
          {/* Happy mouth pixel */}
          <rect x="5" y="7" width="2" height="1" fill="#312e81" />
          {/* Base & little feet */}
          <rect x="2" y="8" width="8" height="1" fill="#4f46e5" />
          <rect x="3" y="9" width="2" height="2" fill="#312e81" />
          <rect x="7" y="9" width="2" height="2" fill="#312e81" />
        </svg>
      </button>
    </div>
  );
}

function LoadingScreen({ label = "Loading..." }: { label?: string }) {
  return (
    <div style={{ display: "flex", alignItems: "center", gap: "8px", padding: "24px", color: c.muted, fontSize: "12px" }}>
      <Spinner size={15} />
      <span>{label}</span>
    </div>
  );
}

function SignedOutScreen() {
  return (
    <div style={{ padding: "20px 16px" }}>
      <div
        style={{
          padding: "16px",
          borderRadius: "8px",
          border: `1px solid color-mix(in srgb, ${c.indigo} 35%, ${c.border})`,
          background: `linear-gradient(145deg, color-mix(in srgb, ${c.indigo} 14%, var(--vscode-editor-background)), color-mix(in srgb, ${c.amber} 7%, var(--vscode-editor-background)))`,
          marginBottom: "14px",
        }}
      >
        <div
          style={{
            display: "inline-block",
            fontSize: "10px",
            fontWeight: 700,
            color: c.amber,
            background: `color-mix(in srgb, ${c.amber} 16%, transparent)`,
            border: `1px solid color-mix(in srgb, ${c.amber} 35%, transparent)`,
            borderRadius: "999px",
            padding: "2px 8px",
            marginBottom: "8px",
          }}
        >
          ⚡ Hands-on .NET
        </div>
        <div style={{ fontSize: "16px", fontWeight: 700, marginBottom: "6px" }}>.NET Foundry</div>
        <div style={{ fontSize: "12px", color: c.muted, lineHeight: 1.6, marginBottom: "14px" }}>
          Learn full-stack .NET by building a real project — one verified step at a time.
        </div>
        <Btn
          onClick={() => vscode.postMessage({ command: "signIn" })}
          style={{ background: c.indigo, color: "#ffffff", fontWeight: 600 }}
        >
          Sign in with GitHub
        </Btn>
      </div>
    </div>
  );
}

function LoadErrorScreen({ message }: { message: string }) {
  return (
    <div style={{ padding: "24px 16px" }}>
      <div style={{ fontWeight: 700, fontSize: "13px", color: c.failed, marginBottom: "6px" }}>Could not reach Foundry API</div>
      <div style={{ fontSize: "12px", color: c.muted, lineHeight: 1.5, marginBottom: "14px" }}>{message}</div>
      <div style={{ display: "flex", gap: "8px" }}>
        <Btn onClick={() => vscode.postMessage({ command: "refresh" })}>Retry</Btn>
        <Btn variant="ghost" onClick={() => vscode.postMessage({ command: "signOut" })}>Sign out</Btn>
      </div>
    </div>
  );
}

function EnrollScreen({ username, streak }: { username: string; streak: StreakDto }) {
  const [enrolling, setEnrolling] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    const handler = (e: MessageEvent) => {
      if (e.data?.type === "enrollError") {
        setError(e.data.message || "Enrollment failed.");
        setEnrolling(false);
      }
    };
    window.addEventListener("message", handler);
    return () => window.removeEventListener("message", handler);
  }, []);

  return (
    <div>
      <StreakBar streak={streak} onLibrary={() => {}} showLibraryButton={false} />
      <div style={{ padding: "16px" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "12px" }}>
          <div style={{ fontSize: "11px", color: c.muted }}>@{username}</div>
          <Btn variant="ghost" onClick={() => vscode.postMessage({ command: "signOut" })}>Sign out</Btn>
        </div>
        <div
          style={{
            padding: "14px",
            borderRadius: "8px",
            border: `1px solid color-mix(in srgb, ${c.indigo} 35%, ${c.border})`,
            background: `linear-gradient(145deg, color-mix(in srgb, ${c.indigo} 12%, var(--vscode-editor-background)), color-mix(in srgb, ${c.violet} 8%, var(--vscode-editor-background)))`,
            marginBottom: "14px",
          }}
        >
          <div style={{ fontWeight: 700, fontSize: "14px", marginBottom: "6px" }}>Evently</div>
          <div style={{ fontSize: "12px", color: c.muted, lineHeight: 1.6, marginBottom: "10px" }}>
            Build a real event booking platform. 10 modules from C# basics to a deployed API with a React frontend.
          </div>
          <div style={{ display: "flex", gap: "6px", flexWrap: "wrap" }}>
            <span style={{ fontSize: "10px", padding: "2px 7px", borderRadius: "999px", background: `color-mix(in srgb, ${c.indigo} 18%, transparent)`, color: c.indigoSoft }}>10 Modules</span>
            <span style={{ fontSize: "10px", padding: "2px 7px", borderRadius: "999px", background: `color-mix(in srgb, ${c.passed} 18%, transparent)`, color: c.passed }}>Real Git Commits</span>
            <span style={{ fontSize: "10px", padding: "2px 7px", borderRadius: "999px", background: `color-mix(in srgb, ${c.amber} 18%, transparent)`, color: c.amber }}>Instant Checks</span>
          </div>
        </div>
        {error && (
          <div style={{ marginBottom: "12px", padding: "8px 10px", borderRadius: "4px", border: `1px solid ${c.failed}`, color: c.failed, fontSize: "11px" }}>
            ✗ {error}
          </div>
        )}
        <Btn
          disabled={enrolling}
          onClick={() => {
            setEnrolling(true);
            setError(null);
            vscode.postMessage({ command: "enroll", curriculumId: "a1b2c3d4-e5f6-7890-abcd-ef1234567890" });
          }}
        >
          {enrolling ? (
            <>
              <Spinner size={12} />
              <span>Enrolling...</span>
            </>
          ) : (
            "Start Learning →"
          )}
        </Btn>
      </div>
    </div>
  );
}

function ProfileScreen({ username, displayName, streak, timeline, onBack, onLibrary }: {
  username: string;
  displayName: string;
  streak: StreakDto;
  timeline: TimelineResult;
  onBack: () => void;
  onLibrary: () => void;
}) {
  const totalLessons = timeline.modules.reduce((sum, m) => sum + m.days.length, 0);
  const doneLessons = timeline.modules.reduce((sum, m) => sum + completedLessons(m), 0);
  const pct = totalLessons > 0 ? Math.round((doneLessons / totalLessons) * 100) : 0;
  const initials = (displayName || username || "U")
    .split(/\s+/)
    .map(p => p[0]?.toUpperCase() ?? "")
    .join("")
    .slice(0, 2);

  return (
    <div>
      <StreakBar streak={streak} onLibrary={onLibrary} showProfileButton={false} />
      <div style={{ padding: "12px 14px 24px" }}>
        <button
          onClick={onBack}
          style={{ background: "none", border: "none", cursor: "pointer", color: c.indigoSoft, fontSize: "11px", fontWeight: 600, padding: 0, marginBottom: "12px", display: "block" }}
        >
          ← Back to home
        </button>

        {/* Identity card */}
        <div
          style={{
            display: "flex",
            alignItems: "center",
            gap: "12px",
            padding: "14px",
            borderRadius: "8px",
            border: `1px solid color-mix(in srgb, ${c.indigo} 35%, ${c.border})`,
            background: `linear-gradient(135deg, color-mix(in srgb, ${c.indigo} 14%, var(--vscode-editor-background)), color-mix(in srgb, ${c.amber} 7%, var(--vscode-editor-background)))`,
            marginBottom: "12px",
          }}
        >
          <div
            style={{
              width: "42px",
              height: "42px",
              borderRadius: "50%",
              background: `linear-gradient(135deg, ${c.indigo}, ${c.amber})`,
              color: "#ffffff",
              fontWeight: 700,
              fontSize: "15px",
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
              flexShrink: 0,
            }}
          >
            {initials}
          </div>
          <div style={{ minWidth: 0 }}>
            <div style={{ fontWeight: 700, fontSize: "14px", overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>
              {displayName || username}
            </div>
            <div style={{ fontSize: "11px", color: c.muted }}>@{username}</div>
          </div>
        </div>

        {/* Stats 2x2 grid */}
        <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "8px", marginBottom: "12px" }}>
          {[
            { label: "Current streak", value: `🔥 ${streak.currentStreak}d`, color: c.amber },
            { label: "Longest streak", value: `🏆 ${streak.longestStreak}d`, color: c.violet },
            { label: "Lives left", value: `❤️ ${streak.livesRemaining}/3`, color: c.failed },
            { label: "Lessons done", value: `${doneLessons}/${totalLessons}`, color: c.passed },
          ].map(stat => (
            <div
              key={stat.label}
              style={{
                padding: "10px",
                borderRadius: "6px",
                background: c.surface,
                border: `1px solid color-mix(in srgb, ${stat.color} 30%, ${c.border})`,
              }}
            >
              <div style={{ fontSize: "15px", fontWeight: 700, color: stat.color, marginBottom: "2px" }}>
                {stat.value}
              </div>
              <div style={{ fontSize: "10px", color: c.muted }}>{stat.label}</div>
            </div>
          ))}
        </div>

        {/* Course progress */}
        <div
          style={{
            padding: "12px",
            borderRadius: "6px",
            background: c.surface,
            border: `1px solid ${c.border}`,
            marginBottom: "14px",
          }}
        >
          <div style={{ display: "flex", justifyContent: "space-between", fontSize: "11px", marginBottom: "6px" }}>
            <span style={{ fontWeight: 600 }}>{timeline.curriculumTitle}</span>
            <span style={{ color: c.passed, fontWeight: 700 }}>{pct}%</span>
          </div>
          <div style={{ height: "6px", background: c.border, borderRadius: "999px", overflow: "hidden" }}>
            <div style={{ height: "100%", width: `${pct}%`, background: `linear-gradient(90deg, ${c.indigo}, ${c.passed})`, borderRadius: "999px", transition: "width 0.4s ease" }} />
          </div>
        </div>

        {/* Actions */}
        <div style={{ display: "flex", flexDirection: "column", gap: "8px" }}>
          <Btn variant="secondary" onClick={onLibrary} style={{ width: "100%" }}>
            📚 Open Knowledge Library
          </Btn>
          <Btn variant="secondary" onClick={() => vscode.postMessage({ command: "refresh" })} style={{ width: "100%" }}>
            ↻ Refresh progress
          </Btn>
          <Btn
            variant="ghost"
            onClick={() => vscode.postMessage({ command: "signOut" })}
            style={{ width: "100%", color: c.failed, border: `1px solid color-mix(in srgb, ${c.failed} 30%, transparent)` }}
          >
            Sign out
          </Btn>
        </div>
      </div>
    </div>
  );
}

function ModuleListScreen({ username, streak, timeline, onSelectLesson, onLibrary, onProfile }: {
  username: string;
  streak: StreakDto;
  timeline: TimelineResult;
  onSelectLesson: (mi: number, li: number, si: number) => void;
  onLibrary: () => void;
  onProfile: () => void;
}) {
  const [expanded, setExpanded] = useState<number>(() => {
    const [mi] = findActiveStep(timeline);
    return mi;
  });

  const [activeMi, activeLi, activeSi] = findActiveStep(timeline);
  const activeMod = timeline.modules[activeMi];
  const activeLesson = activeMod?.days[activeLi];
  const totalLessons = timeline.modules.reduce((sum, m) => sum + m.days.length, 0);
  const doneLessons = timeline.modules.reduce((sum, m) => sum + completedLessons(m), 0);
  const overallPct = totalLessons > 0 ? Math.round((doneLessons / totalLessons) * 100) : 0;

  return (
    <div>
      <StreakBar streak={streak} onLibrary={onLibrary} onProfile={onProfile} />
      <div style={{ padding: "12px 12px 6px" }}>
        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "8px" }}>
          <div style={{ fontSize: "13px", fontWeight: 700 }}>{timeline.curriculumTitle}</div>
          <span style={{ fontSize: "10px", fontWeight: 700, color: c.passed }}>{overallPct}%</span>
        </div>

        {/* Continue card */}
        {activeMod && activeLesson && (
          <div
            style={{
              padding: "10px 12px",
              borderRadius: "8px",
              border: `1px solid color-mix(in srgb, ${c.indigo} 38%, ${c.border})`,
              background: `linear-gradient(135deg, color-mix(in srgb, ${c.indigo} 14%, var(--vscode-editor-background)), color-mix(in srgb, ${c.passed} 8%, var(--vscode-editor-background)))`,
              marginBottom: "6px",
            }}
          >
            <div style={{ fontSize: "10px", color: c.muted, marginBottom: "2px" }}>
              Module {activeMod.order} · {activeMod.title}
            </div>
            <div style={{ fontSize: "12px", fontWeight: 600, marginBottom: "8px" }}>
              {activeLesson.title}
            </div>
            <Btn
              onClick={() => onSelectLesson(activeMi, activeLi, activeSi)}
              style={{ width: "100%", background: c.indigo, color: "#ffffff", fontWeight: 600 }}
            >
              {doneLessons === totalLessons && totalLessons > 0 ? "Review course →" : "Continue learning →"}
            </Btn>
          </div>
        )}
      </div>

      {timeline.modules.map((mod, mi) => {
        const done = completedLessons(mod);
        const total = mod.days.length;
        const pct = total > 0 ? done / total : 0;
        const isExp = expanded === mi;

        return (
          <div key={mod.id} style={{ borderBottom: `1px solid ${c.border}` }}>
            <button
              onClick={() => setExpanded(isExp ? -1 : mi)}
              style={{ width: "100%", display: "flex", alignItems: "center", gap: "8px", padding: "9px 12px", background: "none", border: "none", cursor: "pointer", color: c.fg, textAlign: "left" }}
            >
              <span style={{ width: "22px", height: "22px", borderRadius: "50%", background: pct === 1 ? c.passed : `color-mix(in srgb, ${moduleColors[mi % moduleColors.length]} 22%, var(--vscode-editor-background))`, border: `1px solid ${pct === 1 ? c.passed : moduleColors[mi % moduleColors.length]}`, display: "flex", alignItems: "center", justifyContent: "center", fontSize: "10px", fontWeight: 700, flexShrink: 0, color: pct === 1 ? "#ffffff" : moduleColors[mi % moduleColors.length] }}>
                {pct === 1 ? "✓" : mod.order}
              </span>
              <div style={{ flex: 1, minWidth: 0 }}>
                <div style={{ fontSize: "12px", fontWeight: 600, marginBottom: "3px" }}>{mod.title}</div>
                <div style={{ height: "4px", background: c.border, borderRadius: "999px", overflow: "hidden" }}>
                  <div style={{ height: "100%", width: `${pct * 100}%`, background: pct === 1 ? c.passed : moduleColors[mi % moduleColors.length], borderRadius: "999px", transition: "width 0.3s ease" }} />
                </div>
              </div>
              <span style={{ fontSize: "10px", color: c.muted }}>{done}/{total}</span>
              <span style={{ fontSize: "10px", color: c.muted }}>{isExp ? "▲" : "▼"}</span>
            </button>

            {isExp && (
              <div style={{ padding: "0 12px 8px 42px" }}>
                {mod.days.map((lesson, li) => {
                  const stepIdx = Math.max(0, (lesson.currentStepOrder ?? 1) - 1);
                  return (
                    <button
                      key={lesson.id}
                      onClick={() => onSelectLesson(mi, li, Math.min(stepIdx, Math.max(0, lesson.steps.length - 1)))}
                      style={{ display: "flex", alignItems: "center", gap: "8px", width: "100%", padding: "5px 8px", background: "none", border: "none", cursor: "pointer", color: c.fg, textAlign: "left", borderRadius: "4px" }}
                      onMouseEnter={e => (e.currentTarget.style.background = c.listHover)}
                      onMouseLeave={e => (e.currentTarget.style.background = "none")}
                    >
                      <span style={{ fontSize: "11px", color: lesson.isComplete && lesson.quizComplete ? c.passed : c.border }}>
                        {lesson.isComplete && lesson.quizComplete ? "✓" : "○"}
                      </span>
                      <span style={{ fontSize: "12px", opacity: lesson.isComplete && lesson.quizComplete ? 0.5 : 1 }}>
                        {lesson.title}
                      </span>
                      {lesson.isComplete && !lesson.quizComplete && lesson.hasQuiz !== false && (
                        <span style={{ fontSize: "10px", color: c.link, marginLeft: "auto" }}>quiz →</span>
                      )}
                    </button>
                  );
                })}
              </div>
            )}
          </div>
        );
      })}
    </div>
  );
}

type StepScreenProps = {
  username: string;
  streak: StreakDto;
  timeline: TimelineResult;
  moduleIdx: number;
  lessonIdx: number;
  stepIdx: number;
  onModules: () => void;
  onModuleClick: (mi: number) => void;
  onLibrary: () => void;
  onProfile: () => void;
  onQuiz: () => void;
  onNextLesson: () => void;
};

// Guard wrapper: validates indices before rendering the hook-based body so
// hooks are never called conditionally (Rules of Hooks).
function StepScreen(props: StepScreenProps) {
  const mod = props.timeline.modules[props.moduleIdx];
  const lesson = mod?.days[props.lessonIdx];
  const step = lesson?.steps[props.stepIdx];
  if (!mod || !lesson || !step) {
    return (
      <div style={{ padding: "16px" }}>
        <div style={{ fontSize: "12px", color: c.muted, marginBottom: "10px" }}>No step available here.</div>
        <Btn onClick={props.onModules}>Back to modules</Btn>
      </div>
    );
  }
  return <StepScreenBody {...props} mod={mod} lesson={lesson} step={step} />;
}

function StepScreenBody({ streak, timeline, moduleIdx, lessonIdx, stepIdx, onModules, onModuleClick, onLibrary, onProfile, onQuiz, onNextLesson, mod, lesson, step }: StepScreenProps & {
  mod: ModuleDto;
  lesson: LessonDto;
  step: StepDto;
}) {
  const [checking, setChecking] = useState(false);
  const [checkResult, setCheckResult] = useState<{ passed: boolean; message: string | null; commitMsg: string | null; commitExpl: string | null } | null>(null);
  const [copied, setCopied] = useState(false);
  const bodyRef = useRef<HTMLDivElement>(null);
  const copyTimerRef = useRef<ReturnType<typeof setTimeout> | null>(null);

  // Reset when step changes and notify extension host of active step
  useEffect(() => {
    setCheckResult(null);
    setCopied(false);
    setChecking(false);
    if (copyTimerRef.current) {
      clearTimeout(copyTimerRef.current);
      copyTimerRef.current = null;
    }
    bodyRef.current?.scrollTo(0, 0);
    vscode.postMessage({ command: "activeStep", stepId: step.id });
    return () => {
      if (copyTimerRef.current) {
        clearTimeout(copyTimerRef.current);
        copyTimerRef.current = null;
      }
    };
  }, [step.id]);

  // Listen for check results from extension host (filtered by taskId)
  useEffect(() => {
    const handler = (e: MessageEvent) => {
      const msg = e.data;
      if (msg.taskId && msg.taskId !== step.id) return;
      if (msg.type === "taskComplete") {
        setCheckResult({ passed: true, message: null, commitMsg: msg.suggestedCommitMessage, commitExpl: msg.commitMessageExplanation });
        setChecking(false);
      } else if (msg.type === "checkFailed") {
        setCheckResult({ passed: false, message: msg.message, commitMsg: null, commitExpl: null });
        setChecking(false);
      } else if (msg.type === "stepAlreadyComplete") {
        setCheckResult({ passed: true, message: null, commitMsg: step.suggestedCommitMessage, commitExpl: step.commitMessageExplanation });
        setChecking(false);
      }
    };
    window.addEventListener("message", handler);
    return () => window.removeEventListener("message", handler);
  }, [step.id, step.suggestedCommitMessage, step.commitMessageExplanation]);

  const doneSteps = lesson.steps.filter(s => s.isComplete).length;
  const totalSteps = lesson.steps.length;
  const firstIncompleteIdx = lesson.steps.findIndex(s => s.requiresVerification && !s.isComplete);
  const allStepsComplete = lesson.isComplete;
  const isLastStep = stepIdx === lesson.steps.length - 1;
  const hasQuiz = lesson.hasQuiz !== false;
  const hasNextLesson = findNextLesson(timeline, moduleIdx, lessonIdx) !== null;

  function handleCheck() {
    if (step.isComplete) {
      setCheckResult({ passed: true, message: null, commitMsg: step.suggestedCommitMessage, commitExpl: step.commitMessageExplanation });
      return;
    }
    setChecking(true);
    setCheckResult(null);
    vscode.postMessage({ command: "submitTask", taskId: step.id });
  }

  function handleCopy(text: string) {
    vscode.postMessage({ command: "copyToClipboard", text });
    setCopied(true);
    if (copyTimerRef.current) clearTimeout(copyTimerRef.current);
    copyTimerRef.current = setTimeout(() => setCopied(false), 2000);
  }

  function goNext() {
    if (isLastStep && allStepsComplete) {
      if (hasQuiz) {
        onQuiz();
      } else {
        onNextLesson();
      }
    } else if (!isLastStep) {
      vscode.postMessage({ command: "navigateStep", moduleIdx, lessonIdx, stepIdx: stepIdx + 1 });
    }
  }

  return (
    <div style={{ display: "flex", flexDirection: "column", height: "100vh" }}>
      <StreakBar streak={streak} onLibrary={onLibrary} onProfile={onProfile} />
      <ModuleStrip timeline={timeline} activeModuleIdx={moduleIdx} onModuleClick={onModuleClick} />

      {/* Breadcrumb */}
      <div style={{ display: "flex", alignItems: "center", gap: "5px", padding: "6px 12px", borderBottom: `1px solid ${c.border}`, fontSize: "11px", color: c.muted }}>
        <button onClick={onModules} style={{ background: "none", border: "none", cursor: "pointer", color: c.indigoSoft, fontWeight: 600, fontSize: "11px", padding: 0 }}>Modules</button>
        <span>/</span>
        <span style={{ padding: "1px 6px", borderRadius: "4px", fontSize: "10px", fontWeight: 700, background: `color-mix(in srgb, ${moduleColors[moduleIdx % moduleColors.length]} 18%, transparent)`, color: moduleColors[moduleIdx % moduleColors.length] }}>M{mod.order}</span>
        <span>/</span>
        <span style={{ color: c.fg, fontWeight: 600, overflow: "hidden", textOverflow: "ellipsis", whiteSpace: "nowrap" }}>{lesson.title}</span>
      </div>

      {/* Step progress bar */}
      <div style={{ padding: "8px 12px 0", display: "flex", alignItems: "center", gap: "8px" }}>
        <div style={{ flex: 1, height: "4px", background: c.border, borderRadius: "999px", overflow: "hidden" }}>
          <div style={{ height: "100%", width: `${totalSteps > 0 ? (doneSteps / totalSteps) * 100 : 0}%`, background: `linear-gradient(90deg, ${c.indigo}, ${c.passed})`, borderRadius: "999px", transition: "width 0.4s ease" }} />
        </div>
        <span style={{ fontSize: "10px", color: c.muted, whiteSpace: "nowrap", fontWeight: 600 }}>
          {stepIdx + 1}/{totalSteps}
        </span>
      </div>

      {/* Step dots */}
      <div style={{ display: "flex", gap: "5px", padding: "6px 12px 8px", borderBottom: `1px solid ${c.border}` }}>
        {lesson.steps.map((s, i) => (
          <button
            key={s.id}
            onClick={() => vscode.postMessage({ command: "navigateStep", moduleIdx, lessonIdx, stepIdx: i })}
            title={s.title}
            style={{
              width: i === stepIdx ? "16px" : "8px",
              height: "8px",
              borderRadius: "999px",
              border: "none",
              cursor: "pointer",
              padding: 0,
              transition: "width 0.2s ease",
              background: s.isComplete ? c.passed : i === stepIdx ? c.indigo : c.border,
              flexShrink: 0,
            }}
          />
        ))}
      </div>

      {/* Scrollable content */}
      <div ref={bodyRef} style={{ flex: 1, overflowY: "auto", padding: "12px 14px 24px" }}>
        {/* Step title */}
        <div style={{ fontWeight: 700, fontSize: "13.5px", marginBottom: "10px", color: c.fg }}>{step.title}</div>

        {/* Body markdown */}
        <div className="step-body" dangerouslySetInnerHTML={md(step.body)} />

        {/* Tip */}
        {step.tip && (
          <div style={{ margin: "10px 0", padding: "8px 10px", background: `color-mix(in srgb, ${c.amber} 10%, var(--vscode-editor-background))`, border: `1px solid color-mix(in srgb, ${c.amber} 30%, ${c.border})`, borderLeft: `3px solid ${c.amber}`, borderRadius: "5px", fontSize: "11px", color: c.fg, lineHeight: 1.5 }}>
            💡 {step.tip}
          </div>
        )}

        {/* Check result */}
        {checkResult && (
          <div style={{ margin: "10px 0", padding: "10px 12px", borderRadius: "6px", fontSize: "12px", lineHeight: 1.5, border: `1px solid ${checkResult.passed ? c.passed : c.failed}`, background: checkResult.passed ? `color-mix(in srgb, ${c.passed} 12%, transparent)` : `color-mix(in srgb, ${c.failed} 12%, transparent)` }}>
            {checkResult.passed ? (
              <>
                <div style={{ color: c.passed, fontWeight: 600, marginBottom: "4px" }}>✓ All checks passed!</div>
                {checkResult.commitMsg && (
                  <div style={{ marginTop: "8px" }}>
                    <div style={{ color: c.fg, fontWeight: 600, marginBottom: "4px" }}>Now commit your work:</div>
                    {checkResult.commitExpl && (
                      <div style={{ color: c.muted, marginBottom: "8px", fontSize: "11px" }}>{checkResult.commitExpl}</div>
                    )}
                    <div style={{ display: "flex", alignItems: "center", gap: "8px", background: c.surface, border: `1px solid ${c.border}`, borderRadius: "4px", padding: "6px 10px" }}>
                      <code style={{ flex: 1, fontSize: "11px", fontFamily: "var(--vscode-editor-font-family, monospace)", wordBreak: "break-all", color: c.fg }}>
                        git commit -m "{escapeShellDoubleQuotes(checkResult.commitMsg)}"
                      </code>
                      <Btn variant="ghost" onClick={() => handleCopy(`git commit -m "${escapeShellDoubleQuotes(checkResult.commitMsg!)}"`)}>
                        {copied ? "✓" : "Copy"}
                      </Btn>
                    </div>
                  </div>
                )}
              </>
            ) : (
              <div style={{ color: c.failed }}>✗ {checkResult.message || "Check failed."}</div>
            )}
          </div>
        )}

        {/* Actions */}
        <div style={{ display: "flex", gap: "8px", marginTop: "12px", flexWrap: "wrap" }}>
          {step.requiresVerification && !step.isComplete ? (
            <Btn onClick={handleCheck} disabled={checking}>
              {checking ? (
                <>
                  <Spinner size={12} />
                  <span>Checking...</span>
                </>
              ) : (
                "Check my work"
              )}
            </Btn>
          ) : null}

          {/* Next step / go to quiz / jump to incomplete step */}
          {(step.isComplete || !step.requiresVerification) && (
            isLastStep && !allStepsComplete && firstIncompleteIdx !== -1 ? (
              <Btn
                variant="secondary"
                onClick={() => vscode.postMessage({ command: "navigateStep", moduleIdx, lessonIdx, stepIdx: firstIncompleteIdx })}
              >
                Go to incomplete step {firstIncompleteIdx + 1} →
              </Btn>
            ) : (
              <Btn
                variant={isLastStep && allStepsComplete ? "primary" : "secondary"}
                onClick={goNext}
                disabled={isLastStep && !allStepsComplete}
              >
                {isLastStep && allStepsComplete
                  ? hasQuiz
                    ? "Take the quiz →"
                    : hasNextLesson
                    ? "Next lesson →"
                    : "Back to modules"
                  : isLastStep
                  ? "Complete all steps first"
                  : "Next step →"}
              </Btn>
            )
          )}
        </div>
      </div>
    </div>
  );
}

function QuizScreen({ lesson, enrollmentId, hasNextLesson, onResult, onNoQuizContinue, onBack }: {
  lesson: LessonDto;
  enrollmentId: string;
  hasNextLesson: boolean;
  onResult: (result: SubmitQuizResult) => void;
  onNoQuizContinue: () => void;
  onBack: () => void;
}) {
  const [quiz, setQuiz] = useState<GetQuizResult | null>(null);
  const [answers, setAnswers] = useState<Record<number, number>>({});
  const [submitting, setSubmitting] = useState(false);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);

  const onResultRef = useRef(onResult);
  onResultRef.current = onResult;

  useEffect(() => {
    setLoading(true);
    setLoadError(null);
    setSubmitError(null);
    vscode.postMessage({ command: "getQuiz", enrollmentId, lessonId: lesson.id });

    const handler = (e: MessageEvent) => {
      const msg = e.data;
      if (msg.lessonId && msg.lessonId !== lesson.id) return;
      if (msg.type === "quizLoaded") {
        setQuiz(msg.quiz);
        setLoading(false);
      } else if (msg.type === "quizLoadError") {
        setLoadError(msg.message || "Failed to load quiz.");
        setLoading(false);
      } else if (msg.type === "quizResult") {
        onResultRef.current(msg.result);
        setSubmitting(false);
      } else if (msg.type === "quizError") {
        setSubmitError(msg.message || "Failed to submit quiz.");
        setSubmitting(false);
      }
    };
    window.addEventListener("message", handler);
    return () => window.removeEventListener("message", handler);
  }, [lesson.id, enrollmentId]);

  if (loading) return <LoadingScreen label="Loading quiz..." />;
  if (loadError) {
    return (
      <div style={{ padding: "16px" }}>
        <button onClick={onBack} style={{ background: "none", border: "none", cursor: "pointer", color: c.link, fontSize: "11px", padding: 0, marginBottom: "10px", display: "block" }}>← Back</button>
        <div style={{ color: c.failed, fontSize: "12px", marginBottom: "10px" }}>✗ {loadError}</div>
        <Btn onClick={() => { setLoading(true); setLoadError(null); vscode.postMessage({ command: "getQuiz", enrollmentId, lessonId: lesson.id }); }}>Retry</Btn>
      </div>
    );
  }
  if (!quiz) return null;

  if (quiz.alreadyPassed) {
    return (
      <div style={{ padding: "16px" }}>
        <div style={{ color: c.passed, fontWeight: 700, marginBottom: "10px" }}>✓ Already passed this quiz</div>
        <div style={{ display: "flex", gap: "8px" }}>
          <Btn onClick={onNoQuizContinue}>{hasNextLesson ? "Next lesson →" : "Back to modules"}</Btn>
          <Btn variant="secondary" onClick={onBack}>Back to step</Btn>
        </div>
      </div>
    );
  }

  if (quiz.questions.length === 0) {
    return (
      <div style={{ padding: "16px 14px 24px" }}>
        <div style={{ display: "flex", alignItems: "center", gap: "8px", marginBottom: "14px" }}>
          <button onClick={onBack} style={{ background: "none", border: "none", cursor: "pointer", color: c.link, fontSize: "11px", padding: 0 }}>← Back</button>
        </div>
        <div style={{ padding: "16px", background: c.surface, border: `1px solid ${c.border}`, borderRadius: "6px", marginBottom: "12px" }}>
          <div style={{ color: c.passed, fontWeight: 700, fontSize: "13px", marginBottom: "6px" }}>✓ Lesson complete!</div>
          <div style={{ fontSize: "12px", color: c.muted, lineHeight: 1.5 }}>
            No quiz for this lesson — you can move right on.
          </div>
        </div>
        <Btn onClick={onNoQuizContinue}>
          {hasNextLesson ? "Next lesson →" : "Back to modules"}
        </Btn>
      </div>
    );
  }

  const allAnswered = quiz.questions.length > 0 && quiz.questions.every((_, i) => answers[i] !== undefined);

  function handleSubmit() {
    if (!quiz) return;
    setSubmitting(true);
    setSubmitError(null);
    const ans = quiz.questions.map((_, i) => answers[i] ?? 0);
    vscode.postMessage({ command: "submitQuiz", enrollmentId, lessonId: lesson.id, answers: ans });
  }

  return (
    <div style={{ padding: "12px 14px 24px" }}>
      <div style={{ display: "flex", alignItems: "center", gap: "8px", marginBottom: "12px" }}>
        <button onClick={onBack} style={{ background: "none", border: "none", cursor: "pointer", color: c.link, fontSize: "11px", padding: 0 }}>← Back</button>
        <div style={{ fontWeight: 700, fontSize: "13px" }}>
          Quick check — {quiz.questions.length} {quiz.questions.length === 1 ? "question" : "questions"}
        </div>
      </div>

      {quiz.questions.map((q, qi) => (
        <div key={q.id} style={{ marginBottom: "16px", padding: "12px", background: c.surface, border: `1px solid ${c.border}`, borderRadius: "6px" }}>
          <div style={{ fontSize: "12px", fontWeight: 600, marginBottom: "10px", lineHeight: 1.5 }}>{q.question}</div>
          <div style={{ display: "flex", flexDirection: "column", gap: "6px" }}>
            {q.options.map((opt, oi) => {
              const selected = answers[qi] === oi;
              return (
                <button
                  key={oi}
                  onClick={() => setAnswers(prev => ({ ...prev, [qi]: oi }))}
                  style={{ display: "flex", alignItems: "flex-start", gap: "8px", padding: "8px 10px", background: selected ? "color-mix(in srgb, var(--vscode-focusBorder) 15%, transparent)" : "none", border: `1px solid ${selected ? c.focus : c.border}`, borderRadius: "4px", cursor: "pointer", textAlign: "left", color: c.fg, fontSize: "12px", lineHeight: 1.5 }}
                >
                  <span style={{ width: "16px", height: "16px", borderRadius: "50%", border: `2px solid ${selected ? c.focus : c.border}`, flexShrink: 0, marginTop: "1px", display: "flex", alignItems: "center", justifyContent: "center" }}>
                    {selected && <span style={{ width: "8px", height: "8px", borderRadius: "50%", background: c.focus, display: "block" }} />}
                  </span>
                  {opt}
                </button>
              );
            })}
          </div>
        </div>
      ))}

      {submitError && (
        <div style={{ marginBottom: "10px", padding: "8px 10px", borderRadius: "4px", border: `1px solid ${c.failed}`, color: c.failed, fontSize: "11px" }}>
          ✗ {submitError}
        </div>
      )}

      <Btn onClick={handleSubmit} disabled={!allAnswered || submitting}>
        {submitting ? (
          <>
            <Spinner size={12} />
            <span>Submitting...</span>
          </>
        ) : (
          "Submit answers"
        )}
      </Btn>
    </div>
  );
}

function QuizResultScreen({ result, lessonTitle, onContinue, onRetry }: {
  result: SubmitQuizResult;
  lessonTitle: string;
  onContinue: () => void;
  onRetry: () => void;
}) {
  return (
    <div style={{ padding: "16px 14px 24px" }}>
      <div style={{ textAlign: "center", padding: "16px 0 12px" }}>
        <div style={{ fontSize: "28px", marginBottom: "6px" }}>{result.passed ? "🎉" : "🤔"}</div>
        <div style={{ fontWeight: 700, fontSize: "14px", color: result.passed ? c.passed : c.failed, marginBottom: "4px" }}>
          {result.passed ? "Lesson complete!" : `${result.score}/${result.total} correct`}
        </div>
        <div style={{ fontSize: "12px", color: c.muted }}>
          {result.passed ? `${lessonTitle} added to your library` : "Review the feedback and try again"}
        </div>
      </div>

      <div style={{ display: "flex", flexDirection: "column", gap: "8px", margin: "12px 0" }}>
        {result.feedback.map((f, i) => (
          <div key={f.questionId} style={{ padding: "10px 12px", background: c.surface, border: `1px solid ${f.correct ? c.passed : c.failed}`, borderRadius: "5px", fontSize: "12px" }}>
            <div style={{ display: "flex", gap: "6px", marginBottom: "4px" }}>
              <span style={{ color: f.correct ? c.passed : c.failed }}>{f.correct ? "✓" : "✗"}</span>
              <span style={{ fontWeight: 600, lineHeight: 1.4 }}>{f.question}</span>
            </div>
            {!f.correct && (
              <div style={{ color: c.muted, fontSize: "11px", marginLeft: "18px", marginBottom: "4px" }}>
                Your answer: <span style={{ color: c.failed }}>{f.chosenIndex + 1}</span> · Correct: <span style={{ color: c.passed }}>{f.correctIndex + 1}</span>
              </div>
            )}
            <div style={{ color: c.muted, fontSize: "11px", marginLeft: "18px", lineHeight: 1.5 }}>{f.explanation}</div>
          </div>
        ))}
      </div>

      <div style={{ display: "flex", gap: "8px" }}>
        {result.passed ? (
          <Btn onClick={onContinue}>Continue →</Btn>
        ) : (
          <>
            <Btn onClick={onRetry} variant="secondary">Try again</Btn>
            <Btn onClick={onContinue}>Continue anyway</Btn>
          </>
        )}
      </div>
    </div>
  );
}

function LibraryScreen({ library, onBack }: {
  library: LibraryResult;
  onBack: () => void;
}) {
  const [expanded, setExpanded] = useState<string | null>(null);

  if (library.modules.length === 0) {
    return (
      <div style={{ padding: "16px" }}>
        <button onClick={onBack} style={{ background: "none", border: "none", cursor: "pointer", color: c.link, fontSize: "11px", padding: 0, marginBottom: "12px", display: "block" }}>← Back</button>
        <div style={{ fontWeight: 700, fontSize: "13px", marginBottom: "8px" }}>📚 Knowledge Library</div>
        <div style={{ fontSize: "12px", color: c.muted, lineHeight: 1.6 }}>
          Complete lessons and pass quizzes to unlock concepts here.
        </div>
      </div>
    );
  }

  return (
    <div>
      <div style={{ display: "flex", alignItems: "center", gap: "8px", padding: "10px 12px", borderBottom: `1px solid ${c.border}` }}>
        <button onClick={onBack} style={{ background: "none", border: "none", cursor: "pointer", color: c.link, fontSize: "11px", padding: 0 }}>←</button>
        <div style={{ fontWeight: 700, fontSize: "13px" }}>📚 Knowledge Library</div>
        <span style={{ fontSize: "11px", color: c.muted, marginLeft: "auto" }}>
          {library.modules.reduce((n, m) => n + m.entries.length, 0)} concepts unlocked
        </span>
      </div>

      {library.modules.map(mod => (
        <div key={mod.id} style={{ borderBottom: `1px solid ${c.border}` }}>
          <div style={{ padding: "8px 12px", fontSize: "11px", fontWeight: 700, color: c.muted, textTransform: "uppercase", letterSpacing: "0.05em" }}>
            {mod.title}
          </div>
          {mod.entries.map(entry => (
            <div key={entry.lessonId} style={{ borderTop: `1px solid ${c.border}` }}>
              <button
                onClick={() => setExpanded(expanded === entry.lessonId ? null : entry.lessonId)}
                style={{ width: "100%", display: "flex", alignItems: "center", gap: "8px", padding: "8px 12px 8px 20px", background: "none", border: "none", cursor: "pointer", color: c.fg, textAlign: "left" }}
              >
                <span style={{ color: c.passed, fontSize: "11px" }}>✓</span>
                <span style={{ fontSize: "12px", flex: 1 }}>{entry.lessonTitle}</span>
                <span style={{ fontSize: "10px", color: c.muted }}>{expanded === entry.lessonId ? "▲" : "▼"}</span>
              </button>
              {expanded === entry.lessonId && (
                <div
                  className="step-body"
                  style={{ padding: "0 12px 12px 20px", fontSize: "11px" }}
                  dangerouslySetInnerHTML={md(entry.concept)}
                />
              )}
            </div>
          ))}
        </div>
      ))}
    </div>
  );
}

// ── Root App ──────────────────────────────────────────────────────────────────

export function App() {
  const [screen, setScreen] = useState<Screen>({ name: "loading" });
  const [library, setLibrary] = useState<LibraryResult | null>(null);
  const [libraryError, setLibraryError] = useState<string | null>(null);
  const [showLibrary, setShowLibrary] = useState(false);

  useEffect(() => {
    const handler = (e: MessageEvent) => {
      const msg = e.data;
      switch (msg.type) {
        case "signedOut":
          setLibrary(null);
          setLibraryError(null);
          setShowLibrary(false);
          setScreen({ name: "signed_out" });
          break;
        case "loadError":
          setScreen({ name: "load_error", message: msg.message || "Unknown error." });
          break;
        case "enroll":
          setScreen({ name: "enroll", username: msg.username, displayName: msg.displayName || msg.username, streak: msg.streak });
          break;
        case "timeline": {
          setScreen(prev => {
            const displayName = msg.displayName || msg.username;
            if (prev.name === "modules" || prev.name === "profile") {
              return { ...prev, username: msg.username, displayName, streak: msg.streak, timeline: msg.timeline };
            }
            if (prev.name === "step" || prev.name === "quiz" || prev.name === "quiz_result") {
              const mod = msg.timeline.modules[prev.moduleIdx];
              const lesson = mod?.days[prev.lessonIdx];
              if (mod && lesson) {
                return { ...prev, username: msg.username, displayName, streak: msg.streak, timeline: msg.timeline };
              }
            }
            return { name: "modules", username: msg.username, displayName, streak: msg.streak, timeline: msg.timeline };
          });
          break;
        }
        case "navigateStep":
          setScreen(prev => prev.name === "step" ? { ...prev, moduleIdx: msg.moduleIdx, lessonIdx: msg.lessonIdx, stepIdx: msg.stepIdx } : prev);
          break;
        case "streakUpdate":
          setScreen(prev => "streak" in prev ? { ...prev, streak: msg.streak } : prev);
          break;
        case "taskComplete":
          setScreen(prev => {
            if (!("timeline" in prev)) return prev;
            const modules = prev.timeline.modules.map(m => ({
              ...m,
              days: m.days.map(d => {
                if (!d.steps.some(s => s.id === msg.taskId)) return d;
                const steps = d.steps.map(s =>
                  s.id === msg.taskId ? { ...s, isComplete: true } : s
                );
                const verifiable = steps.filter(s => s.requiresVerification);
                const isComplete = verifiable.every(s => s.isComplete);
                return { ...d, steps, isComplete };
              }),
            }));
            return { ...prev, timeline: { ...prev.timeline, modules } };
          });
          break;
        case "libraryLoaded":
          setLibraryError(null);
          setLibrary(msg.library);
          break;
        case "libraryError":
          setLibraryError(msg.message || "Failed to load library.");
          break;
      }
    };
    window.addEventListener("message", handler);
    vscode.postMessage({ command: "ready" });
    return () => window.removeEventListener("message", handler);
  }, []);

  // Show library overlay
  if (showLibrary && screen.name !== "loading" && screen.name !== "signed_out" && screen.name !== "load_error") {
    if (libraryError) {
      return (
        <div style={{ padding: "16px" }}>
          <button onClick={() => setShowLibrary(false)} style={{ background: "none", border: "none", cursor: "pointer", color: c.link, fontSize: "11px", padding: 0, marginBottom: "10px", display: "block" }}>← Back</button>
          <div style={{ color: c.failed, fontSize: "12px", marginBottom: "10px" }}>✗ {libraryError}</div>
          <Btn onClick={() => { setLibraryError(null); vscode.postMessage({ command: "loadLibrary" }); }}>Retry</Btn>
        </div>
      );
    }
    if (!library) {
      return (
        <div>
          <div style={{ padding: "12px 16px 0" }}>
            <button onClick={() => setShowLibrary(false)} style={{ background: "none", border: "none", cursor: "pointer", color: c.link, fontSize: "11px", padding: 0 }}>← Back</button>
          </div>
          <LoadingScreen label="Loading library..." />
        </div>
      );
    }
    return <LibraryScreen library={library} onBack={() => setShowLibrary(false)} />;
  }

  if (screen.name === "loading") return <LoadingScreen />;
  if (screen.name === "load_error") return <LoadErrorScreen message={screen.message} />;
  if (screen.name === "signed_out") return <SignedOutScreen />;
  if (screen.name === "enroll") return <EnrollScreen username={screen.username} streak={screen.streak} />;

  const { username, displayName, streak, timeline } = screen as Extract<Screen, { timeline: TimelineResult }>;

  function openLibrary() {
    setLibrary(null);
    setLibraryError(null);
    vscode.postMessage({ command: "loadLibrary" });
    setShowLibrary(true);
  }

  function openProfile() {
    setScreen({ name: "profile", username, displayName, streak, timeline });
  }

  function goModules() {
    setScreen({ name: "modules", username, displayName, streak, timeline });
  }

  function advanceFromLesson(moduleIdx: number, lessonIdx: number) {
    const completedLessonId = timeline.modules[moduleIdx].days[lessonIdx].id;
    const updatedTimeline: TimelineResult = {
      ...timeline,
      modules: timeline.modules.map(m => ({
        ...m,
        days: m.days.map(d =>
          d.id === completedLessonId ? { ...d, quizComplete: true, hasQuiz: false } : d
        ),
      })),
    };
    const next = findNextLesson(updatedTimeline, moduleIdx, lessonIdx);
    if (next) {
      const [nextMi, nextLi] = next;
      const nextLesson = updatedTimeline.modules[nextMi].days[nextLi];
      const nextSi = Math.max(0, (nextLesson.currentStepOrder ?? 1) - 1);
      setScreen({
        name: "step",
        username,
        displayName,
        streak,
        timeline: updatedTimeline,
        moduleIdx: nextMi,
        lessonIdx: nextLi,
        stepIdx: Math.min(nextSi, Math.max(0, nextLesson.steps.length - 1)),
      });
    } else {
      setScreen({ name: "modules", username, displayName, streak, timeline: updatedTimeline });
    }
  }

  if (screen.name === "profile") {
    return (
      <>
        <ProfileScreen
          username={username}
          displayName={displayName}
          streak={streak}
          timeline={timeline}
          onBack={goModules}
          onLibrary={openLibrary}
        />
        <PixelPet />
      </>
    );
  }

  if (screen.name === "modules") {
    return (
      <>
        <ModuleListScreen
          username={username}
          streak={streak}
          timeline={timeline}
          onSelectLesson={(mi, li, si) => setScreen({ ...screen, name: "step", moduleIdx: mi, lessonIdx: li, stepIdx: si })}
          onLibrary={openLibrary}
          onProfile={openProfile}
        />
        <PixelPet />
      </>
    );
  }

  if (screen.name === "step") {
    const { moduleIdx, lessonIdx, stepIdx } = screen;
    const currentTip = timeline.modules[moduleIdx]?.days[lessonIdx]?.steps[stepIdx]?.tip;
    return (
      <>
        <StepScreen
          username={username}
          streak={streak}
          timeline={timeline}
          moduleIdx={moduleIdx}
          lessonIdx={lessonIdx}
          stepIdx={stepIdx}
          onModules={goModules}
          onModuleClick={mi => {
            const mod = timeline.modules[mi];
            if (!mod || mod.days.length === 0) return;
            const li = Math.max(0, mod.days.findIndex(d => !d.isComplete || !d.quizComplete));
            const safeLi = li === -1 ? 0 : li;
            const lesson = mod.days[safeLi];
            const si = Math.max(0, (lesson.currentStepOrder ?? 1) - 1);
            setScreen({ ...screen, moduleIdx: mi, lessonIdx: safeLi, stepIdx: Math.min(si, Math.max(0, lesson.steps.length - 1)) });
          }}
          onLibrary={openLibrary}
          onProfile={openProfile}
          onQuiz={() => setScreen({ ...screen, name: "quiz" })}
          onNextLesson={() => advanceFromLesson(moduleIdx, lessonIdx)}
        />
        <PixelPet contextTip={currentTip} />
      </>
    );
  }

  if (screen.name === "quiz") {
    const { moduleIdx, lessonIdx } = screen;
    const lesson = timeline.modules[moduleIdx]?.days[lessonIdx];
    if (!lesson) {
      return <ModuleListScreen username={username} streak={streak} timeline={timeline} onSelectLesson={(mi, li, si) => setScreen({ ...screen, name: "step", moduleIdx: mi, lessonIdx: li, stepIdx: si })} onLibrary={openLibrary} onProfile={openProfile} />;
    }
    const hasNextLesson = findNextLesson(timeline, moduleIdx, lessonIdx) !== null;
    return (
      <QuizScreen
        lesson={lesson}
        enrollmentId={timeline.enrollmentId}
        hasNextLesson={hasNextLesson}
        onResult={result => setScreen({ ...screen, name: "quiz_result", result })}
        onNoQuizContinue={() => advanceFromLesson(moduleIdx, lessonIdx)}
        onBack={() => setScreen({ ...screen, name: "step", stepIdx: Math.max(0, lesson.steps.length - 1) })}
      />
    );
  }

  if (screen.name === "quiz_result") {
    const { moduleIdx, lessonIdx, result } = screen;
    const lesson = timeline.modules[moduleIdx]?.days[lessonIdx];
    if (!lesson) {
      return <ModuleListScreen username={username} streak={streak} timeline={timeline} onSelectLesson={(mi, li, si) => setScreen({ ...screen, name: "step", moduleIdx: mi, lessonIdx: li, stepIdx: si })} onLibrary={openLibrary} onProfile={openProfile} />;
    }
    return (
      <QuizResultScreen
        result={result}
        lessonTitle={lesson.title}
        onContinue={() => {
          if (result.passed) {
            vscode.postMessage({ command: "refresh" });
          } else {
            advanceFromLesson(moduleIdx, lessonIdx);
          }
        }}
        onRetry={() => setScreen({ ...screen, name: "quiz" })}
      />
    );
  }

  return null;
}

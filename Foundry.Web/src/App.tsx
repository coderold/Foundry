import { useState } from "react";

const MODULES = [
  { order: 1, title: "Before You Write Code", sub: "Tooling & Git setup", color: "#6366f1" },
  { order: 2, title: "C# Fundamentals", sub: "Types, OOP & LINQ", color: "#8b5cf6" },
  { order: 3, title: "Git Workflow", sub: "Commits, remotes & history", color: "#0ea5e9" },
  { order: 4, title: "ASP.NET Core Basics", sub: "Minimal APIs & HTTP", color: "#10b981" },
  { order: 5, title: "Clean Architecture", sub: "Domain layer & invariants", color: "#f59e0b" },
  { order: 6, title: "EF Core + PostgreSQL", sub: "DbContext & migrations", color: "#ec4899" },
  { order: 7, title: "Application & CQRS", sub: "MediatR & FluentValidation", color: "#14b8a6" },
  { order: 8, title: "Authentication (JWT)", sub: "Login & protected routes", color: "#f97316" },
  { order: 9, title: "Docker", sub: "Containerize your API", color: "#3b82f6" },
  { order: 10, title: "React Frontend", sub: "Connect UI to your API", color: "#a855f7" },
];

const FAQS = [
  {
    q: "Do I need to install PostgreSQL or set up any servers first?",
    a: "No. You only need VS Code, .NET 10 SDK, Git, and a GitHub account to start. When you reach Module 6 (EF Core + PostgreSQL), the lessons guide you through running Postgres locally with Docker.",
  },
  {
    q: 'How does "Check my work" verify my code?',
    a: "The extension runs verification checks locally in your workspace folder (file existence, content/pattern checks, and build commands) and submits the result to record your step completion and streak.",
  },
  {
    q: "How do streaks and the 3 lives work?",
    a: "Complete at least one verified step each day to extend your streak. You start with 3 lives — missing a day spends one life instead of wiping your streak. If all lives run out, your streak resets and your lives refill so you can restart anytime.",
  },
  {
    q: "Why do some early lessons skip the quiz?",
    a: "Setup lessons in Module 1 (like checking your machine tooling and configuring Git) intentionally have no quiz so you can get coding immediately. They still mark complete and unlock in your Knowledge Library.",
  },
  {
    q: "Does it work on Windows, macOS, and Linux?",
    a: "Yes — anywhere VS Code, .NET 10, and Git run.",
  },
  {
    q: "What happens when I sign in with GitHub?",
    a: "GitHub OAuth is used solely to identify your account and save your progress, streak, and unlocked Knowledge Library across sessions. Your session uses a signed CSRF-protected loopback callback.",
  },
];

function CopyButton({ text }: { text: string }) {
  const [copied, setCopied] = useState(false);

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(text);
      setCopied(true);
      setTimeout(() => setCopied(false), 1800);
    } catch {
      setCopied(false);
    }
  }

  return (
    <button className="copy-btn" type="button" onClick={handleCopy}>
      {copied ? "✓ Copied" : "Copy"}
    </button>
  );
}

export function App() {
  const vsixCmd = "code --install-extension dotnet-foundry-0.3.2.vsix";
  const commitCmd = 'git commit -m "feat(domain): add Event entity"';

  return (
    <>
      <header className="nav">
        <div className="container nav-inner">
          <a className="brand" href="#top">
            <img src="/logo.png" alt=".NET Foundry logo" width={32} height={32} />
            <span>.NET Foundry</span>
          </a>
          <nav className="nav-links" aria-label="Primary">
            <a href="#how-it-works">How it works</a>
            <a href="#curriculum">Curriculum</a>
            <a href="#install">Install</a>
            <a href="#screenshots">Screenshots</a>
            <a href="#faq">FAQ</a>
            <a
              className="nav-gh"
              href="https://github.com/coderold/Foundry"
              target="_blank"
              rel="noopener noreferrer"
            >
              GitHub ↗
            </a>
          </nav>
        </div>
      </header>

      <main id="top">
        <section className="hero">
          <div className="container hero-grid">
            <div className="hero-copy">
              <div className="pill pill-amber">⚡ VS Code Extension · .NET 10</div>
              <h1>
                Learn full-stack <span className="gradient-text">.NET</span> by building a real project.
              </h1>
              <p className="lead">
                No endless videos. No copy-paste tutorials. Write real C# code right inside VS Code,
                verify each step locally, commit with Conventional Commits, and keep your streak alive.
              </p>
              <div className="cta-row">
                <a className="btn btn-primary" href="#install">
                  Install Extension →
                </a>
                <a
                  className="btn btn-secondary"
                  href="https://github.com/coderold/Foundry/releases/latest"
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  Download .vsix
                </a>
              </div>
              <div className="hero-badges">
                <span className="pill pill-indigo">10 Modules</span>
                <span className="pill pill-emerald">Local Verification</span>
                <span className="pill pill-amber">Streaks &amp; 3 Lives</span>
              </div>
            </div>

            <div className="preview-card" aria-label=".NET Foundry sidebar preview">
              <div className="preview-streak">
                <span className="streak-chip">🔥 7d</span>
                <span className="muted">streak</span>
                <span className="lives">❤️❤️❤️</span>
                <span className="lib-chip">📚</span>
              </div>
              <div className="preview-strip">
                {MODULES.map((m, i) => (
                  <span
                    key={m.order}
                    className={`seg${i < 4 ? " done" : i === 4 ? " active" : ""}`}
                  />
                ))}
              </div>
              <div className="preview-body">
                <div className="preview-crumb">
                  <span className="crumb-link">Modules</span> / <span className="crumb-badge">M5</span> / Clean Architecture
                </div>
                <div className="preview-progress">
                  <span style={{ width: "66%" }} />
                </div>
                <h3>Create the Event domain entity</h3>
                <p>
                  Add an encapsulated <code>Event.Create(...)</code> factory method that validates
                  capacity and start date before constructing the entity.
                </p>
                <div className="preview-tip">
                  💡 Domain entities protect their own invariants — never expose public setters.
                </div>
                <div className="preview-pass">
                  <div className="pass-title">✓ All checks passed!</div>
                  <div className="pass-sub">Now commit your work:</div>
                  <div className="commit-box">
                    <code>{commitCmd}</code>
                    <CopyButton text={commitCmd} />
                  </div>
                </div>
              </div>
            </div>
          </div>
        </section>

        <section id="how-it-works" className="section">
          <div className="container">
            <h2>How it works</h2>
            <p className="section-lead">
              Every lesson breaks down into small, hands-on steps inside your VS Code sidebar.
            </p>
            <div className="grid-3">
              <article className="card">
                <div className="step-num c-indigo">1</div>
                <h3>Open &amp; Sign In</h3>
                <p>
                  Install the extension, open the .NET Foundry icon in the Activity Bar, sign in
                  with GitHub, and enroll in <strong>Evently</strong>.
                </p>
              </article>
              <article className="card">
                <div className="step-num c-emerald">2</div>
                <h3>Build &amp; Check</h3>
                <p>
                  Write the code in your own workspace. Click <strong>Check my work</strong> to run
                  local build, file, and pattern verification checks.
                </p>
              </article>
              <article className="card">
                <div className="step-num c-amber">3</div>
                <h3>Commit &amp; Level Up</h3>
                <p>
                  Commit with the suggested Conventional Commit, pass the quick-check quiz, unlock
                  the concept in your Library, and grow your streak.
                </p>
              </article>
            </div>
          </div>
        </section>

        <section id="curriculum" className="section section-alt">
          <div className="container">
            <h2>The Evently Curriculum</h2>
            <p className="section-lead">
              10 progressive modules taking you from a fresh machine to a real full-stack .NET application.
            </p>
            <div className="curriculum-grid">
              {MODULES.map((m) => (
                <div className="mod-card" key={m.order}>
                  <span
                    className="mod-badge"
                    style={{ "--accent": m.color } as React.CSSProperties}
                  >
                    {m.order}
                  </span>
                  <div>
                    <strong>{m.title}</strong>
                    <small>{m.sub}</small>
                  </div>
                </div>
              ))}
            </div>
          </div>
        </section>

        <section id="screenshots" className="section">
          <div className="container">
            <h2>Screenshots</h2>
            <p className="section-lead">
              Drop real VS Code screenshots into <code>Foundry.Web/public/</code> to showcase each screen.
            </p>
            <div className="grid-3">
              <div className="shot-slot">
                <div className="shot-label">Step Narrator &amp; Checks</div>
                <p className="muted">Suggested: <code>/shot-step.png</code></p>
              </div>
              <div className="shot-slot">
                <div className="shot-label">Module Roadmap &amp; Streak Bar</div>
                <p className="muted">Suggested: <code>/shot-modules.png</code></p>
              </div>
              <div className="shot-slot">
                <div className="shot-label">Quick-Check Quiz &amp; Library</div>
                <p className="muted">Suggested: <code>/shot-quiz.png</code></p>
              </div>
            </div>
          </div>
        </section>

        <section id="install" className="section section-alt">
          <div className="container">
            <h2>Download &amp; Setup</h2>
            <p className="section-lead">Up and running in under 2 minutes.</p>

            <div className="install-grid">
              <article className="card">
                <h3>Prerequisites</h3>
                <ul className="check-list">
                  <li>
                    <a href="https://code.visualstudio.com/" target="_blank" rel="noopener noreferrer">
                      VS Code
                    </a>{" "}
                    (v1.90 or later)
                  </li>
                  <li>
                    <a href="https://dotnet.microsoft.com/download" target="_blank" rel="noopener noreferrer">
                      .NET 10 SDK
                    </a>
                  </li>
                  <li>
                    <a href="https://git-scm.com/" target="_blank" rel="noopener noreferrer">
                      Git
                    </a>
                  </li>
                  <li>A free GitHub account</li>
                </ul>
              </article>

              <article className="card">
                <h3>Option A — VS Code Marketplace</h3>
                <ol className="num-list">
                  <li>Open Extensions in VS Code (<code>Ctrl+Shift+X</code> / <code>Cmd+Shift+X</code>)</li>
                  <li>Search for <strong>.NET Foundry</strong></li>
                  <li>Click <strong>Install</strong></li>
                  <li>Open the anvil icon in the Activity Bar and click <strong>Sign in with GitHub</strong></li>
                </ol>
              </article>

              <article className="card">
                <h3>Option B — Manual .vsix Install</h3>
                <ol className="num-list">
                  <li>
                    Download <code>dotnet-foundry-0.3.2.vsix</code> from{" "}
                    <a
                      href="https://github.com/coderold/Foundry/releases/latest"
                      target="_blank"
                      rel="noopener noreferrer"
                    >
                      GitHub Releases
                    </a>
                  </li>
                  <li>Run this command in your terminal:</li>
                </ol>
                <div className="commit-box">
                  <code>{vsixCmd}</code>
                  <CopyButton text={vsixCmd} />
                </div>
              </article>
            </div>
          </div>
        </section>

        <section id="faq" className="section">
          <div className="container faq-wrap">
            <h2>Frequently Asked Questions</h2>
            {FAQS.map((item) => (
              <details className="faq-item" key={item.q}>
                <summary>{item.q}</summary>
                <p>{item.a}</p>
              </details>
            ))}
          </div>
        </section>
      </main>

      <footer className="footer">
        <div className="container footer-inner">
          <div className="brand">
            <img src="/logo.png" alt=".NET Foundry" width={24} height={24} />
            <span>.NET Foundry</span>
          </div>
          <div className="footer-links">
            <a href="https://github.com/coderold/Foundry" target="_blank" rel="noopener noreferrer">
              GitHub
            </a>
            <a href="https://github.com/coderold/Foundry/releases" target="_blank" rel="noopener noreferrer">
              Releases
            </a>
            <a href="https://github.com/coderold/Foundry/issues" target="_blank" rel="noopener noreferrer">
              Report an issue
            </a>
            <span className="muted">MIT License</span>
          </div>
        </div>
      </footer>
    </>
  );
}

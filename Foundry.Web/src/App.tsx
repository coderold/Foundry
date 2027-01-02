import { useEffect, useState } from "react";
import { AnimatePresence, MotionConfig, motion } from "framer-motion";
import {
  BookOpen,
  Check,
  CheckCircle2,
  ChevronDown,
  Code2,
  Container,
  Copy,
  Database,
  Download,
  ExternalLink,
  Flame,
  GitCommitHorizontal,
  Heart,
  Layers,
  Layout,
  Maximize2,
  Menu,
  MessageCircle,
  ShieldCheck,
  Sparkles,
  Terminal,
  User,
  Workflow,
  Wrench,
  X,
  Zap,
} from "lucide-react";

const MODULES = [
  { order: 1, title: "Before You Write Code", sub: "Tooling & Git setup", color: "#6366f1", icon: Wrench },
  { order: 2, title: "C# Fundamentals", sub: "Types, OOP & LINQ", color: "#8b5cf6", icon: Code2 },
  { order: 3, title: "Git Workflow", sub: "Commits, branches, PRs & GitHub", color: "#0ea5e9", icon: GitCommitHorizontal },
  { order: 4, title: "ASP.NET Core Basics", sub: "Minimal APIs & HTTP", color: "#10b981", icon: Terminal },
  { order: 5, title: "Clean Architecture", sub: "Domain layer & xUnit tests", color: "#f59e0b", icon: Layers },
  { order: 6, title: "EF Core + PostgreSQL", sub: "DbContext, configs & queries", color: "#ec4899", icon: Database },
  { order: 7, title: "Application & CQRS", sub: "MediatR, DTOs & ProblemDetails", color: "#14b8a6", icon: Workflow },
  { order: 8, title: "Authentication (JWT)", sub: "Login, roles & policies", color: "#f97316", icon: ShieldCheck },
  { order: 9, title: "Docker & CI", sub: "Containers & GitHub Actions", color: "#3b82f6", icon: Container },
  { order: 10, title: "React Frontend", sub: "Connect UI to your API", color: "#a855f7", icon: Layout },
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

const SCREENSHOTS = [
  {
    src: "/shot-step.png",
    title: "Step Narrator & Local Checks",
    caption: "Follow clear, beginner-friendly instructions and run local checks right inside VS Code.",
    alt: "VS Code showing the .NET Foundry step narrator guiding the user to create their Evently folder",
  },
  {
    src: "/shot-modules.png",
    title: "Module Roadmap & Streak Bar",
    caption: "Track all 10 modules, your daily streak, 3 lives, and Ember right from Home.",
    alt: "VS Code showing the .NET Foundry Home dashboard with 10 modules, streak bar, and Ember in the corner",
  },
  {
    src: "/shot-quiz.png",
    title: "Quick-Check Quiz",
    caption: "Reinforce every concept with bite-sized quizzes before advancing to the next lesson.",
    alt: "VS Code showing a .NET Foundry quick-check quiz with multiple-choice Git questions",
  },
];

const PET_TIPS = [
  "Hi, I'm Ember! Welcome to .NET Foundry, where you learn full-stack .NET inside VS Code.",
  "You'll build Evently, a real event booking app, one small guided step at a time.",
  "Foundry checks your code locally, so you know it works before you move on.",
  "Every lesson explains new concepts in plain English with zero copy-paste filler.",
  "Along the way, you'll practice real Git workflows, testing, Docker, and React.",
  "Complete one step a day to build your streak and unlock your Knowledge Library.",
];

function EmberSprite({ size = 40 }: { size?: number }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 12 12"
      shapeRendering="crispEdges"
      aria-hidden="true"
      className="pet-sprite"
    >
      <rect x="5" y="0" width="2" height="2" fill="#f59e0b" />
      <rect x="4" y="2" width="4" height="1" fill="#fcd34d" />
      <rect x="3" y="3" width="6" height="1" fill="#818cf8" />
      <rect x="2" y="4" width="8" height="4" fill="#6366f1" />
      <rect x="3" y="4" width="6" height="1" fill="#818cf8" />
      <rect x="1" y="5" width="1" height="2" fill="#4f46e5" />
      <rect x="10" y="5" width="1" height="2" fill="#4f46e5" />
      <rect className="pet-eye" x="4" y="5" width="1" height="2" fill="#fef3c7" />
      <rect className="pet-eye" x="7" y="5" width="1" height="2" fill="#fef3c7" />
      <rect x="5" y="7" width="2" height="1" fill="#312e81" />
      <rect x="2" y="8" width="8" height="1" fill="#4f46e5" />
      <rect x="3" y="9" width="2" height="2" fill="#312e81" />
      <rect x="7" y="9" width="2" height="2" fill="#312e81" />
    </svg>
  );
}

function IntroOverlay() {
  const [visible, setVisible] = useState(() => {
    if (typeof window === "undefined") return false;
    return !window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  });

  useEffect(() => {
    if (!visible) return;
    const timer = window.setTimeout(() => setVisible(false), 1150);
    return () => window.clearTimeout(timer);
  }, [visible]);

  return (
    <AnimatePresence>
      {visible && (
        <motion.div
          className="intro-overlay"
          aria-hidden="true"
          initial={{ y: 0, opacity: 1 }}
          exit={{ y: "-100%", opacity: 0.98 }}
          transition={{ duration: 0.75, ease: [0.22, 1, 0.36, 1] }}
        >
          <motion.div
            className="intro-ember"
            initial={{ scale: 0.85, opacity: 0 }}
            animate={{ scale: 1, opacity: 1 }}
            transition={{ duration: 0.45, ease: "easeOut" }}
          >
            <EmberSprite size={96} />
          </motion.div>
        </motion.div>
      )}
    </AnimatePresence>
  );
}

function WebEmberPet() {
  const [tipIdx, setTipIdx] = useState(0);
  const [bubbleOpen, setBubbleOpen] = useState(false);
  const [hasFinished, setHasFinished] = useState(false);

  useEffect(() => {
    const curriculum = document.getElementById("curriculum");
    if (!curriculum || typeof IntersectionObserver === "undefined") return;

    let hasOpened = false;
    const observer = new IntersectionObserver(
      (entries) => {
        if (!hasOpened && entries.some((entry) => entry.isIntersecting)) {
          hasOpened = true;
          setBubbleOpen(true);
          observer.disconnect();
        }
      },
      { threshold: 0.25 },
    );

    observer.observe(curriculum);
    return () => observer.disconnect();
  }, []);

  function handlePetClick() {
    if (!bubbleOpen) {
      if (hasFinished) setTipIdx(0);
      setBubbleOpen(true);
      return;
    }

    if (tipIdx >= PET_TIPS.length - 1) {
      setHasFinished(true);
      setBubbleOpen(false);
      return;
    }

    setTipIdx((i) => i + 1);
  }

  return (
    <div className="floating-pet" aria-label="Ember companion">
      <AnimatePresence mode="wait">
        {bubbleOpen && (
          <motion.div
            key={tipIdx}
            className="floating-pet-bubble"
            initial={{ opacity: 0, y: 6, scale: 0.94 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: 4, scale: 0.95 }}
            transition={{ duration: 0.18 }}
          >
            <button
              type="button"
              className="floating-pet-close"
              aria-label="Hide Ember message"
              onClick={() => {
                if (tipIdx >= PET_TIPS.length - 1) setHasFinished(true);
                setBubbleOpen(false);
              }}
            >
              <X size={12} />
            </button>
            <span className="floating-pet-name">
              <Sparkles size={11} /> Ember
            </span>
            <p>{PET_TIPS[tipIdx]}</p>
            <span className="floating-pet-hint">
              {tipIdx >= PET_TIPS.length - 1
                ? `Click me to close (${tipIdx + 1}/${PET_TIPS.length})`
                : `Click me for more (${tipIdx + 1}/${PET_TIPS.length})`}
            </span>
          </motion.div>
        )}
      </AnimatePresence>

      <motion.button
        type="button"
        className="floating-pet-btn"
        onClick={handlePetClick}
        whileHover={{ scale: 1.08, y: -2 }}
        whileTap={{ scale: 0.94 }}
        aria-label={bubbleOpen ? "Next Ember message" : "Open Ember introduction"}
        title="Click Ember"
      >
        {!hasFinished && <span className="floating-pet-pulse" aria-hidden="true" />}
        <EmberSprite size={38} />
      </motion.button>
    </div>
  );
}

const fadeUp = {
  hidden: { opacity: 0, y: 20 },
  show: { opacity: 1, y: 0, transition: { duration: 0.45, ease: "easeOut" as const } },
};

const stagger = {
  hidden: {},
  show: { transition: { staggerChildren: 0.06 } },
};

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
    <motion.button
      whileTap={{ scale: 0.94 }}
      className="copy-btn"
      type="button"
      onClick={handleCopy}
    >
      {copied ? <Check size={13} /> : <Copy size={13} />}
      <span>{copied ? "Copied" : "Copy"}</span>
    </motion.button>
  );
}

function FaqAccordion() {
  const [openIdx, setOpenIdx] = useState<number | null>(0);

  return (
    <div className="faq-list">
      {FAQS.map((item, idx) => {
        const isOpen = openIdx === idx;
        return (
          <motion.div
            key={item.q}
            className="faq-item"
            initial={{ opacity: 0, y: 12 }}
            whileInView={{ opacity: 1, y: 0 }}
            viewport={{ once: true, amount: 0.2 }}
            transition={{ duration: 0.35, delay: idx * 0.04 }}
          >
            <button
              type="button"
              className="faq-trigger"
              aria-expanded={isOpen}
              onClick={() => setOpenIdx(isOpen ? null : idx)}
            >
              <span>{item.q}</span>
              <motion.span
                className="faq-chevron"
                animate={{ rotate: isOpen ? 180 : 0 }}
                transition={{ duration: 0.2 }}
              >
                <ChevronDown size={18} />
              </motion.span>
            </button>
            <AnimatePresence initial={false}>
              {isOpen && (
                <motion.div
                  initial={{ height: 0, opacity: 0 }}
                  animate={{ height: "auto", opacity: 1 }}
                  exit={{ height: 0, opacity: 0 }}
                  transition={{ duration: 0.22, ease: "easeInOut" }}
                  style={{ overflow: "hidden" }}
                >
                  <p className="faq-answer">{item.a}</p>
                </motion.div>
              )}
            </AnimatePresence>
          </motion.div>
        );
      })}
    </div>
  );
}

export function App() {
  const [menuOpen, setMenuOpen] = useState(false);
  const [activeShot, setActiveShot] = useState<(typeof SCREENSHOTS)[number] | null>(null);
  const [spotlightTip, setSpotlightTip] = useState(0);
  const vsixCmd = "code --install-extension dotnet-foundry-0.3.4.vsix";
  const commitCmd = 'git commit -m "feat(domain): add Event entity"';

  useEffect(() => {
    if (!activeShot) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === "Escape") setActiveShot(null);
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [activeShot]);

  function handleMobileNavClick(e: React.MouseEvent<HTMLAnchorElement>, targetId: string) {
    e.preventDefault();
    setMenuOpen(false);
    window.setTimeout(() => {
      const target = document.querySelector(targetId);
      if (target) {
        target.scrollIntoView({ behavior: "smooth", block: "start" });
        window.history.replaceState(null, "", targetId);
      }
    }, 60);
  }

  return (
    <MotionConfig reducedMotion="user">
      <IntroOverlay />
      <header className="nav">
        <div className="container nav-inner">
          <a className="brand" href="#top" onClick={() => setMenuOpen(false)}>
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
              GitHub <ExternalLink size={13} />
            </a>
          </nav>
          <button
            type="button"
            className="nav-toggle"
            aria-label={menuOpen ? "Close menu" : "Open menu"}
            aria-expanded={menuOpen}
            onClick={() => setMenuOpen((o) => !o)}
          >
            {menuOpen ? <X size={20} /> : <Menu size={20} />}
          </button>
        </div>

        <AnimatePresence initial={false}>
          {menuOpen && (
            <motion.nav
              className="nav-mobile"
              aria-label="Mobile"
              initial={{ height: 0, opacity: 0 }}
              animate={{ height: "auto", opacity: 1 }}
              exit={{ height: 0, opacity: 0 }}
              transition={{ duration: 0.2, ease: "easeInOut" }}
              style={{ overflow: "hidden" }}
            >
              <div className="container nav-mobile-inner">
                <a href="#how-it-works" onClick={(e) => handleMobileNavClick(e, "#how-it-works")}>
                  How it works
                </a>
                <a href="#curriculum" onClick={(e) => handleMobileNavClick(e, "#curriculum")}>
                  Curriculum
                </a>
                <a href="#install" onClick={(e) => handleMobileNavClick(e, "#install")}>
                  Install
                </a>
                <a href="#screenshots" onClick={(e) => handleMobileNavClick(e, "#screenshots")}>
                  Screenshots
                </a>
                <a href="#faq" onClick={(e) => handleMobileNavClick(e, "#faq")}>
                  FAQ
                </a>
                <a
                  className="nav-gh"
                  href="https://github.com/coderold/Foundry"
                  target="_blank"
                  rel="noopener noreferrer"
                  onClick={() => setMenuOpen(false)}
                >
                  GitHub <ExternalLink size={13} />
                </a>
              </div>
            </motion.nav>
          )}
        </AnimatePresence>
      </header>

      <main id="top">
        <section className="hero">
          <div className="hero-orb orb-indigo" aria-hidden="true" />
          <div className="hero-orb orb-amber" aria-hidden="true" />

          <div className="container hero-grid">
            <motion.div
              className="hero-copy"
              initial="hidden"
              animate="show"
              variants={stagger}
            >
              <motion.div variants={fadeUp} className="pill pill-amber">
                <Zap size={13} /> VS Code Extension · v0.3.4 · .NET 10
              </motion.div>
              <motion.h1 variants={fadeUp}>
                Learn full-stack <span className="gradient-text">.NET</span> by building a real project.
              </motion.h1>
              <motion.p variants={fadeUp} className="lead">
                No endless videos. No copy-paste tutorials. Write real C# code right inside VS Code,
                verify each step locally, commit with Conventional Commits, and keep your streak alive.
              </motion.p>
              <motion.div variants={fadeUp} className="cta-row">
                <motion.a
                  whileHover={{ y: -2 }}
                  whileTap={{ scale: 0.97 }}
                  className="btn btn-primary"
                  href="#install"
                >
                  <Download size={16} /> Install Extension
                </motion.a>
                <motion.a
                  whileHover={{ y: -2 }}
                  whileTap={{ scale: 0.97 }}
                  className="btn btn-secondary"
                  href="https://github.com/coderold/Foundry/releases/latest"
                  target="_blank"
                  rel="noopener noreferrer"
                >
                  Download .vsix
                </motion.a>
              </motion.div>
              <motion.div variants={fadeUp} className="hero-badges">
                <span className="pill pill-indigo">
                  <Layers size={12} /> 10 Modules · 22 Lessons
                </span>
                <span className="pill pill-emerald">
                  <CheckCircle2 size={12} /> 121 Local Checks
                </span>
                <span className="pill pill-amber">
                  <Flame size={12} /> Streaks &amp; 3 Lives
                </span>
                <span className="pill pill-indigo">
                  <Sparkles size={12} /> Ember Companion
                </span>
              </motion.div>
            </motion.div>

            <motion.div
              className="preview-card"
              aria-label=".NET Foundry sidebar preview"
              initial={{ opacity: 0, y: 24, scale: 0.97 }}
              animate={{ opacity: 1, y: [0, -6, 0], scale: 1 }}
              transition={{
                opacity: { duration: 0.5, ease: "easeOut" },
                scale: { duration: 0.5, ease: "easeOut" },
                y: { duration: 6, repeat: Infinity, ease: "easeInOut", delay: 0.5 },
              }}
            >
              <div className="preview-streak">
                <span className="streak-chip">
                  <Flame size={12} /> 7d
                </span>
                <span className="muted">streak</span>
                <span className="lives" aria-label="3 lives remaining">
                  <Heart size={13} fill="#f43f5e" color="#f43f5e" />
                  <Heart size={13} fill="#f43f5e" color="#f43f5e" />
                  <Heart size={13} fill="#f43f5e" color="#f43f5e" />
                </span>
                <span className="lib-chip" aria-hidden="true">
                  <BookOpen size={13} />
                </span>
                <span className="prof-chip" aria-hidden="true">
                  <User size={13} />
                </span>
              </div>
              <div className="preview-strip">
                {MODULES.map((m, i) => (
                  <motion.span
                    key={m.order}
                    className={`seg${i < 4 ? " done" : i === 4 ? " active" : ""}`}
                    initial={{ scaleX: 0 }}
                    animate={{ scaleX: 1 }}
                    transition={{ duration: 0.3, delay: 0.25 + i * 0.04 }}
                  />
                ))}
              </div>
              <div className="preview-body">
                <div className="preview-crumb">
                  <span className="crumb-link">Modules</span> /{" "}
                  <span className="crumb-badge">M5</span> / Clean Architecture
                </div>
                <div className="preview-progress">
                  <motion.span
                    initial={{ width: "0%" }}
                    animate={{ width: "66%" }}
                    transition={{ duration: 0.9, delay: 0.5, ease: "easeOut" }}
                  />
                </div>
                <h3>Create the Event domain entity</h3>
                <p>
                  Add an encapsulated <code>Event.Create(...)</code> factory method that validates
                  capacity and start date before constructing the entity.
                </p>
                <div className="preview-tip">
                  💡 Domain entities protect their own invariants — never expose public setters.
                </div>
                <motion.div
                  className="preview-pass"
                  initial={{ opacity: 0, y: 8 }}
                  animate={{ opacity: 1, y: 0 }}
                  transition={{ duration: 0.4, delay: 0.8 }}
                >
                  <div className="pass-title">
                    <CheckCircle2 size={14} /> All checks passed!
                  </div>
                  <div className="pass-sub">Now commit your work:</div>
                  <div className="commit-box">
                    <code>{commitCmd}</code>
                    <CopyButton text={commitCmd} />
                  </div>
                </motion.div>
                <div className="preview-pet-row" aria-label="Ember companion preview">
                  <span className="preview-pet-bubble">Nice work! Time to commit.</span>
                  <span className="preview-pet-badge">
                    <EmberSprite size={32} />
                  </span>
                </div>
              </div>
            </motion.div>
          </div>
        </section>

        <section id="how-it-works" className="section">
          <div className="container">
            <motion.div
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.3 }}
              variants={fadeUp}
            >
              <h2>How it works</h2>
              <p className="section-lead">
                Every lesson breaks down into small, hands-on steps inside your VS Code sidebar.
              </p>
            </motion.div>
            <motion.div
              className="grid-3"
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.2 }}
              variants={stagger}
            >
              <motion.article variants={fadeUp} whileHover={{ y: -4 }} className="card">
                <div className="step-num c-indigo">
                  <Terminal size={16} />
                </div>
                <h3>Open &amp; Sign In</h3>
                <p>
                  Install the extension, open the .NET Foundry icon in the Activity Bar, sign in
                  with GitHub, and enroll in <strong>Evently</strong>.
                </p>
              </motion.article>
              <motion.article variants={fadeUp} whileHover={{ y: -4 }} className="card">
                <div className="step-num c-emerald">
                  <CheckCircle2 size={16} />
                </div>
                <h3>Build &amp; Check</h3>
                <p>
                  Write the code in your own workspace. Click <strong>Check my work</strong> to run
                  local build, file, and pattern verification checks.
                </p>
              </motion.article>
              <motion.article variants={fadeUp} whileHover={{ y: -4 }} className="card">
                <div className="step-num c-amber">
                  <Flame size={16} />
                </div>
                <h3>Commit &amp; Level Up</h3>
                <p>
                  Build the <code>add → commit → push</code> habit, pass the quick-check quiz,
                  unlock concepts in your Library, and track your progress on your Profile.
                </p>
              </motion.article>
            </motion.div>

            <motion.div
              className="grid-3 whats-new-grid"
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.2 }}
              variants={stagger}
            >
              <motion.article variants={fadeUp} whileHover={{ y: -4 }} className="card card-accent">
                <div className="pill pill-indigo" style={{ marginBottom: 10 }}>
                  <User size={12} /> Home &amp; Profile
                </div>
                <h3>Everything at a glance</h3>
                <p>
                  Log in to a clean Home dashboard with all 10 modules, a one-click{" "}
                  <strong>Continue learning</strong> card, and a dedicated Profile with streaks and stats.
                </p>
              </motion.article>
              <motion.article variants={fadeUp} whileHover={{ y: -4 }} className="card card-accent">
                <div className="pill pill-amber" style={{ marginBottom: 10 }}>
                  <Sparkles size={12} /> Ember
                </div>
                <h3>Your pixel companion</h3>
                <p>
                  A calm, non-distracting pixel sprite lives in the bottom corner of your sidebar.
                  Click Ember anytime for a quick intro or tip in a speech balloon.
                </p>
              </motion.article>
              <motion.article variants={fadeUp} whileHover={{ y: -4 }} className="card card-accent">
                <div className="pill pill-emerald" style={{ marginBottom: 10 }}>
                  <BookOpen size={12} /> Beginner-First
                </div>
                <h3>Every concept explained</h3>
                <p>
                  Starts by creating your <code>Evently</code> folder, explains every new keyword in
                  plain English, and teaches real GitHub repository workflows.
                </p>
              </motion.article>
            </motion.div>

            <motion.div
              className="pet-spotlight"
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.25 }}
              variants={fadeUp}
            >
              <div className="pet-spotlight-avatar" aria-hidden="true">
                <EmberSprite size={64} />
              </div>
              <div className="pet-spotlight-copy">
                <span className="pill pill-amber">
                  <Sparkles size={12} /> Meet Ember
                </span>
                <h3>Your built-in VS Code pixel companion</h3>
                <p>
                  Ember lives quietly at the bottom of your sidebar with gentle animations, never
                  distracting and always ready to welcome you into .NET Foundry.
                </p>
                <div className="pet-spotlight-quote">
                  <MessageCircle size={14} />
                  <span>&ldquo;{PET_TIPS[spotlightTip]}&rdquo;</span>
                </div>
              </div>
              <motion.button
                type="button"
                whileHover={{ y: -2 }}
                whileTap={{ scale: 0.96 }}
                className="btn btn-secondary pet-spotlight-btn"
                onClick={() => setSpotlightTip((i) => (i + 1) % PET_TIPS.length)}
              >
                <Sparkles size={15} /> Next tip
              </motion.button>
            </motion.div>
          </div>
        </section>

        <section id="curriculum" className="section section-alt">
          <div className="container">
            <motion.div
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.3 }}
              variants={fadeUp}
            >
              <h2>The Evently Curriculum</h2>
              <p className="section-lead">
                10 progressive modules · 22 lessons · 58 hands-on steps · 20 quizzes — taking you
                from a fresh machine to a tested, containerized full-stack .NET app with CI.
              </p>
            </motion.div>
            <motion.div
              className="curriculum-grid"
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.15 }}
              variants={stagger}
            >
              {MODULES.map((m) => {
                const Icon = m.icon;
                return (
                  <motion.div
                    className="mod-card"
                    key={m.order}
                    variants={fadeUp}
                    whileHover={{ y: -3, borderColor: m.color }}
                    transition={{ type: "spring", stiffness: 320, damping: 24 }}
                  >
                    <span
                      className="mod-badge"
                      style={{ "--accent": m.color } as React.CSSProperties}
                    >
                      <Icon size={15} />
                    </span>
                    <div>
                      <strong>
                        {m.order}. {m.title}
                      </strong>
                      <small>{m.sub}</small>
                    </div>
                  </motion.div>
                );
              })}
            </motion.div>
          </div>
        </section>

        <section id="screenshots" className="section">
          <div className="container">
            <motion.div
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.3 }}
              variants={fadeUp}
            >
              <h2>Screenshots</h2>
              <p className="section-lead">
                Real captures of .NET Foundry running inside VS Code — click any screenshot to
                inspect it up close.
              </p>
            </motion.div>
            <motion.div
              className="grid-3 shots-grid"
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.2 }}
              variants={stagger}
            >
              {SCREENSHOTS.map((shot) => (
                <motion.button
                  key={shot.src}
                  type="button"
                  variants={fadeUp}
                  whileHover={{ y: -4 }}
                  className="shot-card"
                  onClick={() => setActiveShot(shot)}
                  aria-label={`Zoom screenshot: ${shot.title}`}
                >
                  <div className="shot-frame">
                    <img src={shot.src} alt={shot.alt} loading="lazy" />
                    <span className="shot-zoom" aria-hidden="true">
                      <Maximize2 size={14} />
                    </span>
                  </div>
                  <div className="shot-meta">
                    <div className="shot-label">{shot.title}</div>
                    <p className="muted">{shot.caption}</p>
                  </div>
                </motion.button>
              ))}
            </motion.div>
          </div>
        </section>

        <section id="install" className="section section-alt">
          <div className="container">
            <motion.div
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.3 }}
              variants={fadeUp}
            >
              <h2>Download &amp; Setup</h2>
              <p className="section-lead">Up and running in under 2 minutes.</p>
            </motion.div>

            <motion.div
              className="install-grid"
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.2 }}
              variants={stagger}
            >
              <motion.article variants={fadeUp} className="card">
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
              </motion.article>

              <motion.article variants={fadeUp} className="card">
                <h3>Option A — VS Code Marketplace</h3>
                <ol className="num-list">
                  <li>
                    Open Extensions in VS Code (<code>Ctrl+Shift+X</code> / <code>Cmd+Shift+X</code>)
                  </li>
                  <li>
                    Search for <strong>.NET Foundry</strong>
                  </li>
                  <li>
                    Click <strong>Install</strong>
                  </li>
                  <li>
                    Open the anvil icon in the Activity Bar and click <strong>Sign in with GitHub</strong>
                  </li>
                </ol>
              </motion.article>

              <motion.article variants={fadeUp} className="card">
                <h3>Option B — Manual .vsix Install</h3>
                <ol className="num-list">
                  <li>
                    Download <code>dotnet-foundry-0.3.4.vsix</code> from{" "}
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
              </motion.article>
            </motion.div>
          </div>
        </section>

        <section id="faq" className="section">
          <div className="container faq-wrap">
            <motion.h2
              initial="hidden"
              whileInView="show"
              viewport={{ once: true, amount: 0.3 }}
              variants={fadeUp}
            >
              Frequently Asked Questions
            </motion.h2>
            <FaqAccordion />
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

      <WebEmberPet />

      <AnimatePresence>
        {activeShot && (
          <motion.div
            className="lightbox"
            role="dialog"
            aria-modal="true"
            aria-label={activeShot.title}
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            onClick={() => setActiveShot(null)}
          >
            <motion.div
              className="lightbox-inner"
              initial={{ opacity: 0, scale: 0.94, y: 12 }}
              animate={{ opacity: 1, scale: 1, y: 0 }}
              exit={{ opacity: 0, scale: 0.95, y: 8 }}
              transition={{ duration: 0.2 }}
              onClick={(e) => e.stopPropagation()}
            >
              <button
                type="button"
                className="lightbox-close"
                aria-label="Close screenshot preview"
                onClick={() => setActiveShot(null)}
              >
                <X size={18} />
              </button>
              <img src={activeShot.src} alt={activeShot.alt} />
              <div className="lightbox-caption">
                <strong>{activeShot.title}</strong>
                <span>{activeShot.caption}</span>
              </div>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </MotionConfig>
  );
}

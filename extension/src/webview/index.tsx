import { Component, type ReactNode } from "react";
import { createRoot } from "react-dom/client";
import { App } from "./App";

class ErrorBoundary extends Component<
  { children: ReactNode },
  { error: Error | null }
> {
  state: { error: Error | null } = { error: null };

  static getDerivedStateFromError(error: Error) {
    return { error };
  }

  render() {
    if (this.state.error) {
      return (
        <div style={{ padding: "16px", fontSize: "12px", color: "var(--vscode-errorForeground)" }}>
          <div style={{ fontWeight: 700, marginBottom: "6px" }}>Something went wrong</div>
          <div style={{ opacity: 0.8, marginBottom: "10px" }}>{this.state.error.message}</div>
          <button
            onClick={() => this.setState({ error: null })}
            style={{ padding: "6px 12px", cursor: "pointer" }}
          >
            Reload view
          </button>
        </div>
      );
    }
    return this.props.children;
  }
}

const root = document.getElementById("root");
if (root) {
  createRoot(root).render(
    <ErrorBoundary>
      <App />
    </ErrorBoundary>
  );
}

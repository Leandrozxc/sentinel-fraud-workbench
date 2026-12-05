# Sentinel — FinTech Fraud Investigation Workbench

**Sentinel** is a real-time FinTech fraud detection, 2-hop entity-link graph analysis, and LLM-assisted case investigation platform built with **.NET 10 Blazor Interactive Server**, **Tailwind CSS**, and **Google Gemini**.

It pairs a deterministic, sub-10ms C# risk-scoring engine with an interactive SVG fraud-ring visualizer, streaming Gemini AI case briefs & Suspicious Activity Reports (SARs), live policy tuning, and an immutable compliance audit trail.

---

## System Architecture

```mermaid
flowchart LR
    Sim["Live Traffic Simulator / Custom TX"] --> WB["FraudWorkbenchService (Singleton + SignalR)"]
    WB --> Engine["RiskScoringEngine (7 Deterministic Rules)"]
    Engine --> WB
    WB --> Graph["EntityGraphBuilder (2-Hop BFS)"]
    WB --> UI["Blazor Interactive Server UI (Tailwind CSS)"]
    Graph --> UI
    UI --> Copilot["GeminiCopilotService (SSE Streaming)"]
    Copilot --> Gemini["Google Gemini API (w/ Deterministic Fallback)"]
    UI --> Audit["Immutable Audit Trail & Rules Tuner"]
    Audit --> WB
```

---

## Key Features
- **Deterministic Risk Engine (`<10ms`):** Scores every transaction across 7 rules — *Velocity Burst*, *Haversine Impossible Travel*, *High-Amount Anomaly*, *Shared Device Ring*, *Shared IP Cluster*, *High-Risk Merchant*, and *Unverified/VPN Device High-Value*.
- **Real-Time Command Center:** Live SignalR-synced transaction stream, KPI strip, search & risk-level filters, 1-click attack injectors (*Fraud Ring*, *Impossible Travel*), and a *Custom Transaction Tester*.
- **Interactive 2-Hop Entity-Link Graph:** Native SVG network visualization connecting `Merchants ← Focal Account → Shared Devices/IPs → Linked Ring Accounts` with zoom controls, node inspection, and 1-click account pivoting.
- **Streaming Gemini Investigation Copilot & SAR Generator:** Streams grounded Case Investigation Briefs and compliance-ready Suspicious Activity Reports (SARs) via Gemini SSE (`gemini-3.1-flash-lite-preview`), with automatic fallback if offline.
- **Human-in-the-Loop Disposition & Bulk Ring Freeze:** One-click `Approve`, `Challenge 2FA`, `Freeze`, and `Freeze Entire Ring` actions logged to an immutable `/audit` ledger.
- **Live Risk Rules Tuner (`/rules`):** Adjust thresholds and point weights in real time to re-score all transactions without redeploying.

---

## Tech Stack
- **Backend / UI:** .NET 10, ASP.NET Core Blazor Web App (Interactive Server / SignalR)
- **Styling:** Tailwind CSS v3.4
- **AI / LLM:** Google Gemini REST SSE Streaming API (`System.Text.Json`, `IHttpClientFactory`, `IAsyncEnumerable<T>`)
- **Visualization:** Interactive custom SVG Bezier node-graph engine

---

## Quick Start

1. **Clone & configure environment**
   ```bash
   cp .env.example .env
   # Add your GEMINI_API_KEY to .env
   ```
2. **Install & build Tailwind CSS**
   ```bash
   npm install
   npm run build:css
   ```
3. **Run the application**
   ```bash
   dotnet run
   ```
   Open `http://localhost:5178`.

---

## Documentation
- [Client Brief, Feedback Log & 5-Minute Defense Script](docs/CLIENT_BRIEF_AND_FEEDBACK.md)

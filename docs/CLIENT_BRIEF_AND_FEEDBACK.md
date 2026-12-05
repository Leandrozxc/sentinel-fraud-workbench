# Sentinel — Client Brief, Feedback Log & Live Defense Script

## 1. Client Profile & Problem Statement
- **Client Stakeholder:** Risk & Trust Operations Lead (*PayFlow Digital Payments* — role-played by classmate client).
- **Business Pain Points:**
  1. Fraud analysts review flagged transactions in flat spreadsheets and cannot see when multiple accounts share the same compromised device or IP (fraud rings).
  2. High-velocity attacks and impossible-travel checkouts slip through before manual review.
  3. Writing case summaries and Suspicious Activity Reports (SARs) takes 20–30 minutes per incident.
  4. Adjusting risk thresholds currently requires an engineering redeployment.

## 2. Iterative Client Feedback & Change-Request Log

| Sprint / Version | Client Review Feedback | Engineering Action Implemented |
| :--- | :--- | :--- |
| **v0.1 (Phase 1)** | *"Scoring works, but we need to watch transactions arrive in real time and test custom edge cases during training."* | Built SignalR-backed `TransactionSimulatorService` with Start/Pause feed, 1-click attack presets, and a Custom TX modal (`v0.2`). |
| **v0.2 (Phase 2)** | *"Looking at a single transaction row hides whether other accounts are using the same emulator device or IP."* | Built 2-hop `EntityGraphBuilder` + interactive SVG `EntityLinkGraph` highlighting shared devices/IPs and linked ring accounts (`v0.3`). |
| **v0.3 (Phase 3)** | *"Analysts still spend too long writing case summaries and compliance SAR drafts manually."* | Integrated Google Gemini SSE streaming (`GeminiCopilotService`) with grounded evidence citations, 1-click SAR drafting, and offline fallback (`v0.4`). |
| **v0.4 (Phase 4)** | *"When a 3-account fraud ring is found, freezing accounts one-by-one is too slow, and we need an audit trail + live threshold tuning."* | Added Human-in-the-Loop disposition buttons, 1-click **Freeze Entire Ring**, immutable `/audit` ledger, and live `/rules` threshold tuner (`v0.5`). |

---

## 3. 5-Minute Live Defense Playbook (Step-by-Step)

1. **Open the Workbench (`/`):** Briefly point out the live KPI strip, pre-seeded risk signals, and dark mission-control UI.
2. **Prove Real-Time Streaming:** Click **Start Live Feed** — transactions stream in live over SignalR and KPIs update automatically.
3. **Trigger a Live Attack:** Click **Inject Fraud Ring** — immediately watch 3 accounts hit `Vortex Crypto Exchange` through `DEV-RING` / `45.133.172.90`, lighting up the **Entity-Link Network Graph** with a red `Fraud Ring Detected` badge. Click a linked ring node and hit **Pivot to Account**.
4. **Live Gemini AI Investigation:** Click **Analyze with Gemini** in the right drawer — watch the grounded Case Brief stream token-by-token citing exact IDs. Switch to **SAR Report** and click **Generate SAR** + **Copy**.
5. **Human-in-the-Loop Action & Audit:** Enter a short note and click **Freeze Entire Ring** → jump to **Audit Trail (`/audit`)** to show the immutable UTC compliance log and updated `Frozen` account statuses.
6. **Professor Curveball Test:** Go back to **Workbench**, click **+ Test Custom TX** (let the professor pick any city/amount/merchant), OR visit **Rules Tuner (`/rules`)**, drag the `Critical Risk Threshold` slider, and click **Apply & Re-score Live** to watch the entire dataset re-evaluate instantly.

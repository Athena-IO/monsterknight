# MonsterKnight — Game Jam Project Guide

This workspace uses a modular suite of game-jam skills located in `.agents/skills/*/SKILL.md` (indexed in `GAME_JAM_SKILLS.md`).

## Workflow Defaults

- Activate the relevant workspace skill before executing ideation, planning, coding, asset creation, stat balancing, game feel polish, level/UI design, critical review, playtesting/QA, or jam submission tasks.
- Prioritize a complete, playable vertical slice (Title -> Core Loop -> Win/Lose -> Instant Restart) over premature complexity or feature creep.
- Keep gameplay stats data-driven rather than hardcoded in logic scripts.
- Run a critical review (`game-critical-review`) at major milestones to produce explicit **Keep / Fix / Cut** decisions.
- Reserve final time for Feature Freeze, blind playtesting (`game-qa-playtest`), external build verification, and early upload (`game-jam-submission`).
- Track third-party asset sources and licenses in `CREDITS.md`.
- **Prefer Ready-Made Quality Assets Over Rebuilding:** Whenever a free/accessible external asset (3D model, character, animation, VFX, SFX, environment, UI pack) will noticeably improve quality or save time over building from scratch, recommend verified real options with **direct links**, **why it fits**, **license info (to log in `CREDITS.md`)**, and **step-by-step Unity 6 import/setup instructions** — instead of reinventing everything procedurally.

## Linear Micro-Task Gantt Protocol (Mandatory)

All feature planning and implementation MUST follow `docs/GDD.md`, the sequential micro-task template in `docs/TASK_TEMPLATE.md`, and the dual-track master tracker in `docs/PLAN_GANTT.md` (`CURRENT_TASK_AMIRMAHDI` and `CURRENT_TASK_KAMRAN`).

1. **One Task at a Time per Owner (Strict Lock):** Never present full implementations or write code for multiple tasks in a single turn. Only the requested owner's active task (`CURRENT_TASK_AMIRMAHDI` or `CURRENT_TASK_KAMRAN`) in `docs/PLAN_GANTT.md` may be active. Respect each owner's folder/scene boundaries to avoid Unity merge conflicts.
2. **Dependency Gate:** Never start a task unless its `Prev` and `Depends On` tasks are marked `✅ Done` (or explicitly marked `⏭️ Skipped` by the user).
3. **Mandatory 5-Step Loop per Task:**
   - **Step 1 — Present Task Card:** Show only the current task using `docs/TASK_TEMPLATE.md` (`ID`, `Phase`, `SoD`, `DoD`, `Prev`, `Depends On`, `Unlocks`, implementation plan, in-editor/in-game setup steps, and target files).
   - **Step 2 — Pre-Approval Gate:** Ask the user for explicit approval before implementing code or editing game files for this task.
   - **Step 3 — Implement & Explain:** After approval, implement ONLY this task, explain the code and logic thoroughly, and provide exact editor setup + quick verification steps.
   - **Step 4 — Post-Approval (DoD Sign-off):** Wait for the user to confirm DoD is met; then update `docs/PLAN_GANTT.md` (`✅ Done` + advance `CURRENT_TASK`).
   - **Step 5 — Advance:** Present ONLY the next sequential task (`N+1`) and repeat from Step 1.
4. **Keep Tasks Truly Atomic (No Bundling or Guessing):** Each task must produce exactly ONE small, verifiable deliverable (typically 1 decision, 1 package, 1 script, 1 prefab, or 1 scene edit — ~3–10 minutes). Never bundle multiple scripts/packages/decisions or silently invent unapproved values inside a task; if a task grows, split it into sub-tasks (e.g., `AM-P1-T11a`, `AM-P1-T11b`) inside `docs/PLAN_GANTT.md` before coding.
5. **Phase Expansion Gate:** Expand each next phase (Phases 2–6) into micro-tasks only after the previous phase's Critical Review Gate (`Keep / Fix / Cut`) is completed, unless the user explicitly asks otherwise.

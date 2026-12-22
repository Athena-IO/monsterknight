# MonsterKnight — Game Jam Project Guide

This workspace uses a modular suite of game-jam skills located in `.agents/skills/*/SKILL.md` (indexed in `GAME_JAM_SKILLS.md`).

## Workflow Defaults

- Activate the relevant workspace skill before executing ideation, planning, coding, asset creation, stat balancing, game feel polish, level/UI design, critical review, playtesting/QA, or jam submission tasks.
- Prioritize a complete, playable vertical slice (Title -> Core Loop -> Win/Lose -> Instant Restart) over premature complexity or feature creep.
- Keep gameplay stats data-driven rather than hardcoded in logic scripts.
- Run a critical review (`game-critical-review`) at major milestones to produce explicit **Keep / Fix / Cut** decisions.
- Reserve final time for Feature Freeze, blind playtesting (`game-qa-playtest`), external build verification, and early upload (`game-jam-submission`).
- Track third-party asset sources and licenses in `CREDITS.md`.

## Linear Micro-Task Gantt Protocol (Mandatory)

All feature planning and implementation MUST follow the sequential micro-task template in `docs/TASK_TEMPLATE.md` and the master tracker in `docs/PLAN_GANTT.md`.

1. **One Task at a Time (Strict Lock):** Never present full implementations or write code for multiple tasks in a single turn. Only `CURRENT_TASK` in `docs/PLAN_GANTT.md` may be active.
2. **Dependency Gate:** Never start a task unless its `Prev` and `Depends On` tasks are marked `✅ Done` (or explicitly marked `⏭️ Skipped` by the user).
3. **Mandatory 5-Step Loop per Task:**
   - **Step 1 — Present Task Card:** Show only the current task using `docs/TASK_TEMPLATE.md` (`ID`, `Phase`, `SoD`, `DoD`, `Prev`, `Depends On`, `Unlocks`, implementation plan, in-editor/in-game setup steps, and target files).
   - **Step 2 — Pre-Approval Gate:** Ask the user for explicit approval before implementing code or editing game files for this task.
   - **Step 3 — Implement & Explain:** After approval, implement ONLY this task, explain the code and logic thoroughly, and provide exact editor setup + quick verification steps.
   - **Step 4 — Post-Approval (DoD Sign-off):** Wait for the user to confirm DoD is met; then update `docs/PLAN_GANTT.md` (`✅ Done` + advance `CURRENT_TASK`).
   - **Step 5 — Advance:** Present ONLY the next sequential task (`N+1`) and repeat from Step 1.
4. **Keep Tasks Atomic:** If any task grows beyond one focused deliverable or ~15–20 minutes, split it into sub-tasks (e.g., `P1-T11a`, `P1-T11b`) inside `docs/PLAN_GANTT.md` before coding.
5. **Phase Expansion Gate:** Expand each next phase (Phases 2–6) into micro-tasks only after the previous phase's Critical Review Gate (`Keep / Fix / Cut`) is completed, unless the user explicitly asks otherwise.

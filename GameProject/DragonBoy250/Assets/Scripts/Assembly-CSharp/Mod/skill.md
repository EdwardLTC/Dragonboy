---
name: game-hook-reinitializer
description: Reconcile and restore this project's GameEvents hooks when upstream Dragonboy game source files are updated or replaced. Use when asked to reapply, reinitialize, migrate, or audit game-event hook calls after a game update.
---

# Reinitialize Dragonboy GameEvents Hooks

Use this skill when upstream game source has changed and the mod's hook calls need to be restored or reconciled. The
goal is to preserve the new upstream game implementation while reattaching the existing mod behavior at the correct
semantic points.

## Project-specific sources of truth

- `Assets/Scripts/Assembly-CSharp/Mod/GameEvents.md` is the hook inventory: it maps event handlers to original game
  files and methods, and lists source files known to contain direct calls.
- `Assets/Scripts/Assembly-CSharp/Mod/GameEvents.cs` defines the actual handler names, signatures, return values, and
  mod behavior. Read the relevant handler before changing a call site.
- `Assets/Scripts/Assembly-CSharp/Mod/GameEventHook.cs` is a commented reference for IL weaving. Do not assume it is
  active or edit it as part of direct-call restoration. Only work on weaving if the user explicitly requests it and an
  active build/runtime integration is verified.
- `Assembly-CSharp.csproj` is the project build target. The repository's documented validation command is
  `dotnet build Assembly-CSharp.csproj`.

## Workflow

1. **Identify the updated source and baseline.** Determine which game files were replaced or changed and where the new
   upstream source came from. If the new source or the intended update scope is unavailable or ambiguous, ask for it
   rather than reconstructing code from guesses. Use version-control or user-provided diffs when available; do not
   assume line numbers from an older revision remain valid.
2. **Build a hook checklist.** For every relevant entry in `GameEvents.md`, record its original file/method, handler and
   signature, and current status: already present, missing, method renamed/removed, signature changed, or not
   applicable. Search actual source call sites and compare them with the inventory. Account for entries that refer to a
   code location rather than a normal method, and do not silently omit them.
3. **Inspect upstream method behavior.** Read the complete relevant method and nearby call flow in the updated source.
   Locate the semantic point where the event occurs, not just the old line or method boundary. Check whether the handler
   should run before, during, or after the original operation and whether it receives instance state, `ref`, `out`, or
   other arguments.
4. **Restore only supported hooks.** Add a direct `GameEvents.OnXxx(...)` call where the current upstream method still
   has a matching semantic event. Preserve the upstream body and make the smallest necessary change. Preserve
   conditional behavior, execution order, and return handling. For example, a boolean handler may intentionally guard
   the original body (`if (GameEvents.OnXxx(...)) return;`); a post-hook belongs after the relevant operation. Do not
   convert a replacement/guard hook into an unconditional notification or duplicate an existing hook.
5. **Handle API drift explicitly.** If the upstream method was renamed, removed, split, or has incompatible parameters,
   trace the equivalent behavior before moving a hook. Reuse an existing `GameEvents` handler only when its contract
   still fits. Do not change handler semantics, add a new handler, or silently drop a documented hook to make the patch
   compile; explain the mismatch and ask the user when a safe mapping cannot be established.
6. **Keep the inventory consistent.** Update `GameEvents.md` only when the hook-to-method mapping or the set of direct
   hook call sites has actually changed. Keep descriptions and signatures aligned with `GameEvents.cs` and the resulting
   source. Do not rewrite `GameEvents.cs` merely to make the checklist easier to satisfy.
7. **Validate the result.** Review the diff for upstream logic accidentally removed or altered, duplicate calls, missing
   documented calls, wrong argument order, and broken control flow. Then run `dotnet build Assembly-CSharp.csproj` when
   the environment supports it. Report the exact validation result; do not claim a build or runtime check passed unless
   it was run. If a method cannot be compiled or safely mapped, report it as unresolved rather than guessing.

## Guardrails

- Make changes only to the updated game source files and the hook documentation that must change; do not perform
  unrelated refactors.
- Never overwrite a new upstream method with an older modded method just to recover a hook.
- Do not infer a hook's purpose from its name alone. Confirm the implementation in `GameEvents.cs` and preserve its side
  effects and control-flow contract.
- Prefer direct call sites already described in `GameEvents.md`. Treat the commented `GameEventHook.cs` as
  historical/reference material unless active integration is independently verified.
- If a hook's old behavior has no safe equivalent in the new source, leave it unresolved and state what information or
  design decision is needed.

## Completion report

Summarize the source files changed, which documented hooks were restored or found already present, any hooks left
unresolved with the reason, and the build result (or why it was not run).

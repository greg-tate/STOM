# Dev Request Skill — Minimal Spec

## Purpose

Define a repeatable workflow for reviewing, proposing, approving, and applying code changes.

- Keep changes minimal and scoped.
- Leave approved edits uncommitted unless the user explicitly requests otherwise.
- Never perform git operations unless the user explicitly requests them.

## Triggers

- `Outline proposed changes for <feature or path>` requests a preview-only proposal.
- `Refine proposal: <clarification or constraints>` updates an existing proposal.
- `Create uncommitted edits for the last-approved proposal` applies an approved proposal as workspace changes.

## Flags

- `--preview-only`: produce a human-readable proposal or diff-like description without modifying files.
- `--create-uncommitted`: after explicit approval, create uncommitted workspace edits.

## Agent Behavior

1. For investigative requests such as "investigate", "explain", or "report", provide the findings in the conversation without changing files.
2. Do not propose or apply edits after an investigative request unless the user explicitly approves implementation.
3. For implementation requests, start with a proposal unless the user explicitly requests direct edits.
4. Apply the proposal only after explicit approval or a matching uncommitted-edit instruction.
5. Keep proposals focused on the files and behavior that need to change.
6. Leave approved workspace edits unstaged and uncommitted.

## Proposal Format

For each proposed change, include:

- Files to create or modify.
- Exact hunks or concise pseudo-diffs.
- Rationale.
- Risk notes.
- Required local validation or follow-up actions.

End the proposal with:

`Refine or approve? (refine/approve)`

## Editing

- Make only the changes covered by the approved proposal.
- Do not stage or commit changes unless explicitly requested.
- Do not branch, merge, rebase, push, or open pull requests unless explicitly requested.
- Preserve unrelated uncommitted workspace changes.
- Report the modified file paths and summarize the resulting diff.

## Validation

- Do not build, test, or compile unless the user's instructions authorize it.
- If validation is required, describe the exact command or action for the user to run.
- Warn about migrations, generated files, dependency changes, or test impact when applicable.

## Maintenance

Keep this file minimal and generic. Expand it only when a new workflow flag or behavior is required.

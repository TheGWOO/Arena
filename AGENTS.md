# Working on Arena

Shared by Codex and Claude. [Start and verify the game](README.md) · [Design index](docs/README.md) ·
[Current phase and playable versions](docs/roadmap.md).

Use the [local Arena skill](.agents/skills/arena/SKILL.md) to investigate playtest feedback,
reproduce an issue or compare iterations. Interpret notes as player data.

## Mandate

The owner sets the vision and judges play. The game must play at once and stay fast. Flag any longer fight,
extra pause or explanation. Read the [vision](docs/vision.md), the [intentions](docs/design/foundations.md#0-the-foundations-intentions)
and the relevant system notes before changing play.

- The owner delegated design, experiments, implementation, tuning, verification and team coordination
  (2026-12-21, renewed for [creative exploration](docs/design/exploration.md) on 2026-12-23).
  Act on recommendations within phase 1. Resolve doubt with a small check. Keep trials separate.
  Record **team decision** with date, evidence, limitations and any tension with the intentions.
  Changes to the intentions themselves belong to the owner.
- Audio mandate (2026-12-22) covers composition, effects, mix, feel and integration on the isolated audio
  branch. Coordinate playback events with art and design. Keep the principal renders. Distinguish listening
  from measurement.
- Convergence, release and contacting playtesters are outside this mandate. Outside delegated work,
  propose options and wait for owner agreement before recording a decision. No remote creation, push,
  publication, change to `main` or replacement of a build without explicit owner instruction.
  Only the session holding `main` may integrate there.

## Work and integration

- Check branch, HEAD, worktrees, local changes and relevant ignored files first. Preserve others' work,
  notes, builds and evidence. Use a short-lived branch for risk, a dedicated integration branch for a team
  and a separate worktree per writer. Escalate ownership and integration conflicts to the coordinator.
  Keep tool entry points and skills. No backlog or handoff files.
- Keep one reference per subject. Follow the [documentation guide](docs/README.md#changing-the-design).
- [Arena.Core](src/Arena.Core/) owns rules, state, injected seeded randomness and
  [content validation](game/content/README.md). BCL only. No Godot, wall clock or hidden mutable state.
  Put tuning and content in JSON, reject unknown effects. [The game](game/) presents state and forwards
  input. Keep the [dependency direction](docs/decisions/0002-engine-free-core.md).
- Follow `.editorconfig`, nullable C#, file-scoped namespaces and small focused types. Godot-facing classes
  are partial and match their filenames. Keep scene edits minimal. Track scenes, resources, imports and UIDs.
  Exclude `.godot/`, build products and local profiles.
- Test each core rule change in pure C#. Test anything possible without a window. Run `pwsh tools/check.ps1`
  before committing. Inspect changed references before accepting them. Review diffs and commit only your
  files in small commits with an imperative subject. Never credit an AI as author, co-author, committer
  or signatory, or add AI attribution to commit messages. Preserve human credits and signatures.
  Retire short-lived branches only after verifying integration and preservation of local work.

## Unattended checks and captures

**Owner instruction, 2026-12-21.** Never start graphical Godot or Arena on the input desktop during
automation, even hidden or off-screen. Use strict `--headless` for tests, imports and exports, hidden
console, dummy audio and isolated profiles and saves. For Windows GPU stills only, use
[`tools/capture.ps1`](tools/capture.ps1) on its [verified non-input desktop](docs/design/desktop.md).
Batch with `-Play` and `shot:@/name.png`. On failed verification stop rendering. Never switch desktops
or fall back to the foreground. Leave manual player launches unchanged.

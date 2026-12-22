# Project agent notes (BetterRimworlds.ZPM)

Prefer these over generic RimWorld mod tutorials.

## Working agreement

- **Always commit your changes when you finish a task.** Do not leave
  unrelated work uncommitted in the tree once the task is complete.
- **Rebase when appropriate.** If the branch has drifted from its target
  (or history would be cleaner linear), rebase onto the latest target
  before considering the work done. Prefer rebasing over merge commits.
- **Write commit messages as full, past-tense sentences.** For example,
  `Added test scripts for the distroless image builds.` Match this repo’s
  subject style: short, past tense. Use a concise subject line and, when
  it helps, a body explaining the *why*.
- **Wrap commit message lines around 100 characters (±5).** Never leave long
  unwrapped lines in commit message bodies or bullet items; wrap continuation
  lines cleanly (with hanging indentation for lists).
- **Use pinentry for the GPG passphrase.** Commits are signed; enter the
  key passphrase in the pinentry prompt when asked, and never disable
  signing. If gpg fails with `cannot open '/dev/tty'`, re-run the commit
  with `git -c gpg.program=/tmp/opencode/gpg-ask commit ...`, which adds
  `--pinentry-mode ask` so pinentry can prompt.

Do **not** invent a different layout. Agents routinely break bootstrapping by:

- Putting the `.csproj` at the repo root instead of `Source/`
- Using `netcoreapp` / `net6.0` / `net8.0` instead of `net472` (for 1.2–1.6)
  and `net10.0` (for 1.7)
- Dropping the `Release v1.2` … `Release v1.7` configurations
- Introducing an unnecessary Harmony dependency where vanilla subclasses and
  XML patches suffice
- Writing assemblies into `Assemblies/` at the mod root instead of `1.2/Assemblies`, …
- Committing `obj/`, `bin/`, `*.dll`, or `*.zip`

## Layout (do not flatten)

```
ZPM/
  Source/                  C# project and .sln (not the repo root)
  ZPM/                     RimWorld mod pack (About, Defs, Languages, …)
    About/About.xml
    Defs/
    Languages/English/Keyed/
    Patches/
    Textures/
  docs/                    Design and mechanics docs
  build.sh                 builds all RimWorld versions, then syncs into /rimworld/*/Mods
  release.sh               zips the 1.2 Mods copy
```

`build.sh` uses `basename $PWD` as the mod name. Run it from the **mod repo root**,
not from `Source/`.

Assemblies are compiled into `/rimworld/1.2/Mods/<identity>/<version>/Assemblies`,
then `build.sh` copies that whole mod folder to the other RimWorld installs. XML and
textures live unversioned under the inner pack folder in git (shared across versions).

## C# conventions

- Namespace: `BetterRimworlds.ZPM`
- packageId: `HopeSeekr.BetterRimworlds.ZPM`
- No Harmony dependency: use RimWorld subclasses and XML patches (e.g.,
  `CompZPMBattery : CompPowerBattery`, `IncidentWorker_ZPMShortCircuit : IncidentWorker_ShortCircuit`)
- Target frameworks: `net472` (`Release v1.2` … `Release v1.6`) and `net10.0` (`Release v1.7`)
- Version symbols: `RIMWORLD12` … `RIMWORLD17` (see `Source/ZPM.csproj`)
- Guard version-sensitive RimWorld API differences with `#if RIMWORLD12` … `#endif`
  (1.2 method signatures often differ from 1.3+).

## Rewriting history (squash and rebase)

- **Back up first.** `git branch <branch>-backup <branch>` before any history
  rewrite, so the original graph is always recoverable.
- **A squash must not change content.** Prove it after rewriting:
  `git diff --stat <branch>-backup <branch>` must be empty. Only the graph
  changes; the final tree is identical.
- **Reuse existing timestamps; never invent dates.** Give each folded commit the
  earliest `%ai` of the group it absorbed so the series stays chronological.
- **Don't push.** Rewrites stay local until the maintainer asks; leave
  `origin/*` alone.
- **Squash interim implementation.** If a commit only adds code that a later
  commit in the same series deletes or replaces (e.g. an interim job driver that
  the next commit swaps out), fold both into the feature commit rather than
  leaving a transient step in history.
- **Overlapping files are not automatically order-locked.** Commits editing the
  same file often reorder cleanly when their hunks don't overlap; test the
  intended order by replaying it before committing to it.
- **Rebuild deterministically with `git commit-tree`** when you need exact
  messages *and* dates, instead of fighting the interactive-rebase editor:
  1. On a scratch worktree at the merge base, `git cherry-pick` the commits in
     their intended order and record each tree with `git rev-parse HEAD^{tree}`.
     Use `git -c commit.gpgsign=false cherry-pick …` — these are throwaway
     objects, so don't burn pinentry prompts on them.
  2. Recreate the commits and move the branch:
     `GIT_AUTHOR_DATE="2026-09-20 21:37:14 +0300" GIT_COMMITTER_DATE="…" \
        git commit-tree <tree> -p <parent> -F <msgfile>`
     then `git reset --hard` the branch to the new tip.
- **`commit-tree` does not honor `commit.gpgsign`.** Pass `-S` explicitly and
  use the pinentry wrapper when needed:
  `git -c gpg.program=/tmp/opencode/gpg-ask commit-tree -S …`. Verify with
  `git log --format='%h %G?'` (must show `G` for every rewritten commit).
- **Preserve authorship.** The repo's `user.name`/`user.email` already match the
  original author; a rewrite must not change who authored the work.
- **Keep scratch work off the branch.** Use a worktree under `/tmp/opencode` and
  `git worktree remove --force` it when finished.

## Language

Never use “latch” as a verb (or latches / latched / latching). Prefer records,
remembers, keeps, sets once, marks, stores, remains set, one-time flag.

## Changelog

- `CHANGELOG.md` is updated by an external tool. Do not edit, stage, or commit it
  unless the maintainer asks.

# Agent rules and verification

Markdown supplies context. Automated checks reject the violations they can detect. Neither
can guarantee that every agent follows every architectural or behavioural rule.

## Shared instructions

Keep the workflow in [AGENTS.md](../AGENTS.md), engineering rules in [CLAUDE.md](../CLAUDE.md)
and contribution policy in [CONTRIBUTING.md](../CONTRIBUTING.md). Read applicable nested
instructions and linked feature docs before editing. Arbitrary Markdown files are not all
instructions: read the relevant ones, rather than loading every design document into context.

| Agent | Repository entry point |
| --- | --- |
| Codex and tools supporting AGENTS.md | `AGENTS.md` |
| Claude Code | `CLAUDE.md`, importing the shared workflow and contribution rules |
| GitHub Copilot | `.github/copilot-instructions.md` |
| Gemini CLI | `GEMINI.md`, importing the shared documents |
| Cursor | `.cursor/rules/zetori.mdc`, always applied |
| Windsurf / Devin Local | Root `AGENTS.md`, always on |

The adapter files point to the shared documents instead of maintaining separate rule sets.
Check the tool's loaded instructions when starting a session; disabled custom instructions,
untrusted workspaces and older clients can affect discovery. Restart or reload instructions
after changing them. For another tool, configure its repository instruction entry point to read
these same documents.

Entry point formats are documented by [Claude Code](https://code.claude.com/docs/en/memory),
[GitHub Copilot](https://docs.github.com/en/copilot/reference/custom-instructions-support),
[Gemini CLI](https://geminicli.com/docs/cli/gemini-md/),
[Cursor](https://cursor.com/docs/context/rules) and
[Windsurf / Devin Local](https://docs.devin.ai/desktop/devin-local/customizations).

## Local enforcement

Prerequisites: Git, Python 3, .NET 10 SDK, .NET Framework 4.8 build support and the game/BepInEx
assemblies at the configured paths. The game cannot be launched by agents here.

From the repository root:

```powershell
python Tools/install-hooks.py
python Tools/verify.py
```

Use the path to a working Python executable if `python` resolves to a Windows Store alias.
The installer records that interpreter locally so the hook can use it. It refuses to replace
an existing custom hook setup. Installation is local to each clone; Git does not activate hooks
just because their files were cloned.

The verification command runs the Release build, xUnit, checker regression tests, agent entry
point checks, C# source checks, unused-import checks and Git whitespace checks. A failed step
returns a nonzero exit code. A successful build copies the plugin to the configured game folder,
including when verification runs from the commit snapshot.

The pre-commit hook runs the checks against an isolated snapshot of the Git index. Stage every
file the commit needs. Working-tree changes and untracked files are checked by normal
`Tools/verify.py`, but are excluded from the commit snapshot. The hook never stages your files.

To remove this clone's hook configuration:

```powershell
git config --local --unset core.hooksPath
git config --local --unset zetori.python
```

## Enforcement limits

Git hooks can be skipped or changed by anyone with local write access. CI runs source checks
and xUnit independently, but the plugin build and unused-import check need local game assemblies.
For server enforcement, a repository administrator can require the `code-standard` and `tests`
status checks in a GitHub ruleset, including direct pushes to `master`. This setup does not change
remote repository policy.

Review remains necessary for feature ownership, saved-setting compatibility, per-frame allocations,
Unity resource cleanup and behaviour. Agents must report failed or unavailable checks and remaining
Unity testing explicitly. A green automated gate is evidence for the rules it checks, not proof
that every sentence in the documentation was followed.

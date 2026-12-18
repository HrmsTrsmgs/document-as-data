# Model selection

## Current common policy (2026-12-19.4 / TDD 2026-12-19.2)

Apply this section before older instructions on the same topics. Preserve project-specific requirements.

Codex coordinator default is `gpt-6.1-terra` at `medium`. Explicit role-specific user/project overrides prevail. Fixed phase assignments do not follow coordinator or conversation settings. Set `model`, `reasoning_effort` and `fork_turns: "none"` explicitly at launch. Compare arguments and actual settings, including replacements and reassignments. On mismatch, stop reuse and dependent phases, report, then stop the worker and descendants and hand off at the correct settings; retain changes and approvals. Preserve assessment floors.


Bundled TDD reference from `codex-workflows/skills/tdd-workflow/references/models.md`.

The coordinator reads this policy before starting stages. Delegate only from a coordinator with functioning delegation tools to models those tools can actually launch. Check supported IDs, reasoning settings and permissions in the available tools. A model family or name alone does not establish support.

## Launch and assign workers

In Codex, use the user or project selection for the TDD coordinator model. If initially unspecified, use the conversation agent’s model. Always set coordinator effort to `medium` on launch, resumption and model changes, independently of the conversation agent. Verify actual settings at launch. If unavailable, report why and do not proceed with a different effort. Use environment defaults for Claude Code.

Base stage assignments on the actual model ID and effort of the TDD coordinator, including project tables that refer to the lead. Keep fixed assignments and assessment minimums. Changing conversation settings alone leaves the coordinator and workers unchanged.

If the coordinator cannot launch, explain why and let the conversation agent coordinate. If the coordinator cannot launch workers, follow the fallback rules below. State the isolation achieved.

## Switch coordinators

When asked to change the TDD coordinator (for example, 「TDD担当をAstraに変更」), keep the conversation agent unchanged. Switch models and follow the environment effort rule above. Unless a duration was specified, keep this selection in this conversation until changed. For a settings-only request, apply it at the next delegation without starting work. If unavailable, report why and do not silently substitute.

During work, stop new stages and confirm the old coordinator and workers have stopped. Hand off decisions, revision and changes, stage and verification results, open questions, stopping point and authorization. The replacement checks actual settings and work state and selects workers based on its own settings. Preserve stopping points and approvals.

## Select the environment

Use a project-specified model policy when present. Otherwise choose exactly one profile for the coordinator's actual environment:

- [Codex](model-profiles/codex.md)
- [Claude Code](model-profiles/claude-code.md)

The workflow defines shared stages and responsibilities. Other installations can reuse it by specifying a different model policy.

Choose settings for isolated workers using the coordinator's actual settings and the environment profile. If leaving settings unspecified, verify that the intended model and reasoning level take effect at launch. If that combination cannot launch, report the limitation and use the coordinator fallback below.

If delegation is unavailable, the coordinator performs each stage sequentially at its current model and reasoning level. Include assessments and checks. Read only what the current stage requires. Preserve test-first order, allowed scope, user stopping points, human reviews and commit approvals. Delegation-specific isolation, dedicated-worker and single-role rules allow this fallback. Report that stages shared a context. Do not stop or switch models just because delegation failed.

Honor explicit user selections. Report unavailable settings or an unknown coordinator configuration. Keep within approved scope and avoid unsupported claims on costs or quotas. Obtain missing material. Keep model selection discussions away from stage workers and avoid churn during a stage.

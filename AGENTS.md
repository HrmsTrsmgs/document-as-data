# DocumentAsData contributor instructions

Use the installed common instructions 2026-12-19.4 and TDD 2026-12-19.2 (codex-workflows b0b230f98b56f206126951a94d7c29e0eded407c) by component when available. Preserve project-specific rules and wait settings. For Codex, use Luna medium for routine general work and Terra medium for diagnosis and document/settings changes, subject to role-specific overrides. Specify the model and reasoning effort explicitly when launching or replacing a worker and verify the actual settings. Stop affected reuse or subsequent work on mismatch, preserve pending changes and approvals, and hand off at the correct settings. The TDD coordinator assigns phase workers using the applicable profile. The conversation owner keeps dialogue, decisions and approvals.


For common guidance and tdd-workflow, prefer the respective installed versions 2026-12-19.4 and 2026-12-19.2 (codex-workflows b0b230f98b56f206126951a94d7c29e0eded407c) over older versions below. Preserve project constraints, stage boundaries and existing fallbacks.

For issue origins and searches including unclassified issues, apply the relevant rules from common guidance `2026-12-16.1` (`codex-workflows` commit `c0468083fb1aa416a41f91fe6d98e0233b987372`). If absent from the installed guidance, see [the bundled rules](docs/ai-instructions/common.md).

## Active common guidance

Use the [shared version selection](#select-the-shared-version) below.

## Which instructions to use

- Start with the [version selection](#active-common-guidance) and the [project rules](docs/ai-instructions/document-as-data.md). Workers read only the sections needed for their assignments.
- Use the [TDD entry point](docs/ai-instructions/tdd.md) for new or changed behavior, bug fixes and behavior-preserving refactors. Operational documentation and measurement-only tasks do not start product TDD. Use the [model policy](docs/ai-instructions/tdd-context/models.md) for delegation, coordinator fallback, RGR model and effort. It supersedes older installed assignments or prohibitions on fallback.
- For C#/.NET use `csharp-conventions` and the [project supplement](docs/ai-instructions/csharp.md#project-supplement). Read the bundled C# fallback only when needed.
- For TypeScript/React development, use `typescript-react-conventions`. If it is not installed, use the [bundled skill](docs/ai-instructions/typescript-react-conventions/SKILL.md).
- The lead follows [Project tracking](docs/ai-instructions/common.md#github-projects) for registration, progress, completion and PR links. Use [public contract design](docs/ai-instructions/common.md#design-and-dependencies), the [Green reuse check](docs/ai-instructions/tdd-context/green.md#reusing-code) and the [pre-completion Refactor rules](docs/ai-instructions/tdd-context/refactor.md#before-completing-refactor) for their respective decisions.
- For documentation-only work, follow [Git and worktrees](docs/ai-instructions/common.md#git-and-worktrees). For uncertain direction or high-cost assumptions, use [choosing a direction](docs/ai-instructions/common.md#choosing-a-direction).
- For a new worktree-bound Codex chat follow [the common worktree procedure](docs/ai-instructions/common.md#git-and-worktrees).

## Select the shared version

Check the installed personal AGENTS (`2026-12-04.4`) and `tdd-workflow` (`2026-12-16.3`) separately. Use each installed source when its declared version matches. For an absent, unknown or different version, complete that responsibility using the [bundled common rules](docs/ai-instructions/common.md) or [bundled TDD workflow](docs/ai-instructions/tdd-context/run.md). Public contributors need no access to the private upstream repository. TDD source: `codex-workflows` commit `5888d239df2b9ceaf36bd1bc8a2906e116f4baca`.

The previous published baseline, common AGENTS `2026-12-04.3` and TDD `2026-12-04.1`, came from `codex-workflows` commit `fa5afdf059d2ac74f0d17b7295334ab9f32dd745`. This bilingual revision incorporates subsequent uncommitted upstream changes. The fixed-filename rule was synchronized from `2026-12-03.4` (`ebfa4f1ce4a90e863210f459b7fd599325672eb4`), and test design/setup from `2026-12-03.3` (`43b33d6d32ef1a2f02487a0cbd8176b891809608`). Apply the bundled [fixed-filename rule](docs/ai-instructions/common.md#interpreting-requests) and [test design and setup](docs/ai-instructions/common.md#test-design-and-setup) even with installed common AGENTS.

The coordinator takes its workflow and model policy from the same source. Give a worker only that source's shared stage rules and its own phase guide. Do not rerun its entry point on resumption. Project requirements govern model selection, technology, product constraints, IDE and work tracking.

## Specifications and records

On start/resume the lead checks portfolio Project #1 items whose `対象リポジトリ` is `document-as-data`, and the [development index](ai-notes/README.md), against Git. Follow the [recording rules](docs/ai-instructions/common.md#decisions-and-handoffs) for progress, handoffs and AI work files.

- Current behavior and usage: [feature reference](docs/reference.md) and corresponding tests, listed in [the specification-to-code index](ai-notes/README.md#仕様とコードの対応).
- Agreed requirements and implementation plans: existing Project Issue or draft. Record purpose and scope now, then agreed behavior and completion criteria on the same item as work approaches.
- Technical decisions, reasons and rejected alternatives: [design decisions](docs/design-decisions.md).
- Tentative specifications: use the investigation linked from the [development index](ai-notes/README.md), referencing it from the Project decision item where applicable. Use Skip tests for concrete deferrals.
- Progress, verification, review waits and next actions: the corresponding Project item. Reusable investigations and reproduction conditions: the development index.

Distinguish developer-agreed outcomes, current observations and open questions in Issues and Project items. Before deduplicating a local plan, confirm its destination content, status and reference. Publish only suitable summaries and evidence.

## Publishing the library and adopting a release

- Version product-specific guides and skills in this repository. Track library changes and releases here. Link published user guides and skills from the matching product revision. Follow the [release procedure](docs/build-and-release.md) and check the published version against its [changelog entry](CHANGELOG.md).
- Consumers record the adopted version in their dependency configuration and use any usage guides or skills published for that release. Each consumer owns its settings, local instructions and adoption or upgrade work. When vendoring guidance, record the upstream release, preserve local changes on update and verify a representative use case.
- When adoption needs a library change, link the library Issue or Project item to the consumer item. Use only public references in public items. Verify release and adoption against their respective completion criteria before closing each item.

## Maintaining instructions

Keep policy in the corresponding `*.ja.md` source and check matching English instructions and links when it changes. Translation-only fixes may update English while preserving the Japanese policy. Use only the English set during ordinary tasks.

Keep cross-project policies in the common AGENTS, technology skills and TDD guides in `codex-workflows`. Synchronize the public fallbacks. Keep product specifications, adopted packages, verification targets and record locations here. Do not promote temporary logs or unagreed proposals, or copy another project’s data, release procedure or implementation indiscriminately.

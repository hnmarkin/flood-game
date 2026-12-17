# PR #24 bounded review handoffs

Use this file with [review-plan.md](review-plan.md) and [inventory.csv](inventory.csv). This is a prompt kit, not a request to start every batch at once. Start with P0/W1/Z1. Keep new test implementation out of scope. A packet is a worker assignment, not a required separate user chat. The orchestrated-wave prompt below is the recommended way to manage multiple packets.

All saved artifacts follow the [Markdown link conventions](review-plan.md#markdown-links-for-review-artifacts) for VS Code's Markdown preview. The copyable prompts below include this requirement.

## Orchestrator prompt

Replace `<WAVE>` with a wave number from the review plan. Model selection can be added explicitly; workers otherwise inherit the coordinator's model and effort.

```text
Orchestrate wave <WAVE> of the PR #24 review in
Assets/Dev/AgentRef/Reviews/PR24/review-plan.md, using inventory.csv and
existing prerequisite reports. Explicitly delegate packet reviews to
sub-agents; do not perform a single whole-wave diff review.

Use the pinned base/head and the repository's read-only review constraints.
Follow each packet's handoff below and the code-review skill's independent
Standards and Spec axes. Schedule directly from this coordinator, within
the available agent slots, with no intermediate supervisor layers.
Respect prerequisites; parallelize only independent work. Do not give every
worker the full conversation, PR, inventory contents or historical records.
Supply only necessary standards, claimed requirements and contract summaries.

Workers may read directly relevant external callers but must name any scope
expansion and its owner. They must not modify gameplay files or write tests.
Save reports and checkpoints using the review plan's "Markdown links for
review artifacts" conventions, including relative source and report links.
Save one compact report per packet/axis under this review directory. Only
the coordinator updates inventory statuses after checking actual coverage.

Validate findings against source, distinguish documented rule breaches from
smell judgements and uncertain claims, and inspect critical cross-system
paths directly. Check some no-finding packets as well as reported defects.
Preserve separate Standards and Spec findings. Advisory unit-test ideas are
not merge requirements; report actual runtime verification separately.

At the wave checkpoint, return reviewed/pending packets, confirmed findings,
unresolved edges and a small contract handoff for the next wave. Preserve
any required follow-up as Pending. Stop at this checkpoint; do not start
the next wave or fix code automatically.

For all of your reporting, conciseness is important. However, even more important is ensuring that it is human readable.
Make sure to include the full references for everything. Take this, for example: "P2 · Stale active classes. Delayed binding skips the initial state refresh. A listener that closes Preparation during an externally initiated open can also deliver nested false before Actions receives the outer true. Refresh on bind and read live visibility on notification."

Here is some critical analysis of what is missing: "P2 · Stale active classes [in these scripts/this component]. Delayed binding [of such-and-such function or component] skips [component/script's] initial state refresh. A listener [in such-and-such script] that closes Preparation [screen?] during an externally initiated open [of the same screen?] can also deliver nested false [returns for what?] before Actions receives the outer true [with the upshot of...]. Refresh on bind and read live visibility on notification [what the heck does this last sentence mean? Needs to be completely re-written].

An excellent rewrite: "P2 · Stale active classes in the Actions panel. When ActionsPanelController binds its buttons after startup, it subscribes to panel visibility changes but does not check whether Preparation is already open. The Preparation button can therefore keep the wrong active style until another visibility change occurs. There is also a re-entrant case: when another listener closes Preparation in response to an externally initiated open, Actions can receive the nested “closed” notification first and then the original “open” notification, leaving the button styled as active while the screen is closed. Initialize the button style from the current visibility when binding, and have each notification handler use the manager’s current visibility so an older notification cannot overwrite newer state."

The goal is to be concise in choosing the points of detail to cover; for each point, however, be very thorough and crystal clear. Also, one more principle: use the technical terminology, rather than vernacular synonyms. Don't say "Tool X owns functionality Y", say "Tool X contains functionality Y". Don't say "X reacts to Y" when what you mean is "X is subscribed to Y", etc. Be crystal clear, avoiding pithy turns of phrase and using the most appropriate terminology.

```

## Standard batch prompt

Replace `<BATCH>` with one ID from the plan. Use one packet per worker context, or per conversation when reviewing manually; use short contract summaries from completed prerequisites.

```text
$code-review Review PR #24, batch <BATCH>, using
Assets/Dev/AgentRef/Reviews/PR24/review-plan.md and inventory.csv.

Compare d2956f773a717cbafa03419472bd094e6c617ea3...
b4cebc30f4bae389a7086cbe8161d0a0ced05e9b (join those SHAs around the
three dots). Verify the checkout matches the planned head and the comparison
is non-empty. Do not silently rebase the review onto a newer main/head.

Read AGENTS.md and routed standards. Select only CSV rows owned by <BATCH>.
Read its module entry guide/latest relevant record and scoped diff, followed
by directly relevant public callers. Use the final diff first. Keep old paths
and deleted-file behavior in scope; use git show for deleted source.
Do not load the whole PR, all logs, serialized scenes or unrelated helpers.

Use the code-review skill's independent Standards and Spec sub-agents for
this bounded packet. Pass the full scoped diff command, seven-commit list,
standards/spec sources and complete smell baseline as required by the skill.
Do not let either axis silently expand to all 919 paths.

Prioritize controller-only external access, state ownership, calculation/UI
separation, getter purity, validation/commit/event ordering, lifecycle cleanup
and PR #27's testable separation pattern. A controller's useful delegation
is explicitly required and is not automatically a Middle Man smell.

The PR description is sparse. Treat module guides/logs as documented claims,
not independent requirements or proof of implementation. Cite a requirement
for Spec findings; label unknown acceptance criteria rather than inventing
scope creep. Do not add tests or require new tests before merging.

Read-only review. Never write Assets/Game. Propose fixes rather than applying
them. If reporting to disk, use only Assets/Dev/AgentRef/Reviews/PR24 and keep
the original plan/inventory evidence intact until coverage is established.

Save artifacts using the review plan's "Markdown links for review artifacts"
conventions, including relative source and report links.
Return separate Standards and Spec reports, each under 400 words, with exact
file/line evidence, rule/claim citations and uncertainty. Keep smell judgement
calls distinct from hard rule conflicts. Then provide:
- Files read and any remaining direct dependency edges.
- A small public-contract summary for the next batch.
- Advisory unit/integration test cases and any seam that obstructs testing.
- Executed verification versus suggested/unverified checks.
Do not claim whole-PR approval. Stop after this batch and one focused
verification pass; justify any further context expansion before proceeding.
```

## P0 prompt

```text
Prepare the P0 baseline/serialization report in the PR #24 review plan.
Follow that plan's "Markdown links for review artifacts" conventions.
Read-only inspection; no code fixes, GUID repairs, Game writes, or new tests.
Pin main d2956f773a717cbafa03419472bd094e6c617ea3 and PR head
b4cebc30f4bae389a7086cbe8161d0a0ced05e9b. Inspect changed asset/script
bindings and scene composition using targeted searches and GUID/fileID maps.
Resolve installed package metadata and Unity built-ins before calling a
reference missing, and compare every candidate regression against main.
The latest Evacuation record's seven unresolved bindings are historical
claims, not a current verified defect count. Determine active modern/legacy
water consumers and whether the documented UI navigation scene exists.
Report available Unity/import/compile evidence and the exact remaining
native checks. If Unity must be run, preserve Game assets and use a selected
Dev validation scene; do not silently alter scenes to make them pass.
Keep the report focused and supply the agreed initialization/coordinate/
water-owner contract to W1/Z1 and later feature reviews.
```

## X1 prompt

```text
Follow the review plan's "Markdown links for review artifacts" conventions
when saving the report.
Execute only the agreed X1 trace(s) from the PR #24 review plan using the
completed batch contract summaries and an existing approved Dev scene.
Read AGENTS.md and the applicable Unity orchestration skill if using MCP.
Do not create tests, refactor systems, repair scene bindings, or write Game.
Start with one small repeatable scenario, then scale that same trace only
after its baseline is interpretable. Record settings/data, steps, public
snapshots/events, CPU/allocations/object counts where relevant, and actual
observations. Compare shared operations with main where practical; report
new-feature scaling separately. Use the Editor/Test Runner rather than
equating dotnet success or historical replay logs with Unity coverage.
If the environment or a seam is unavailable, report that exact limit and
the next manual check. Keep proposed unit tests advisory and distinct from
executed stress evidence. Stop after the focused verification pass.
```

## Compact reusable batch report

When filling this template, turn source/standard citations and file lists into links following the [Markdown link conventions](review-plan.md#markdown-links-for-review-artifacts), and add the required navigation row after the report title.

```text
Batch / base / head:
Owned paths reviewed:
Secondary files read:
Standards: [findings with rule + current code citations, or no finding]
Spec: [findings with requirement/claim citations, or acceptance unknown]
Public contract / authoritative state owner:
Concern and lifecycle boundaries:
Suggested tests (advisory; deterministic vs Unity integration):
Verification actually executed / result / environment:
Open questions / unverified runtime behavior:
Next owner(s) for external edges:
```

The full smell baseline remains in the invoked code-review skill. A new Standards sub-agent must receive all twelve heuristics, not just their names: Mysterious Name, Duplicated Code, Feature Envy, Data Clumps, Primitive Obsession, Repeated Switches, Shotgun Surgery, Divergent Change, Speculative Generality, Message Chains, Middle Man and Refused Bequest. Repository rules override them, and all baseline smells remain judgement calls. This does not require twelve findings or a separate scan of the entire repository.

## Clarifying/Scribe Agent Setup
```
I am reviewing the code review for wave {waveNum}. The high-level info is in Assets\Dev\AgentRef\Reviews\PR24\review-plan.md, while the detailed info is in wave{waveNum}-checkpoint.md and all of the ID'ed markdowns. I am reviewing the individual reviews. My responses below will be clarification questions, 1st-round changes with details (implement these before we merge the PR; write these to a Dev_Wave{WaveNum}FixPlan.md), or deferred changes (which should be recorded in Dev_DeferredReviewWork.md, with relevant context for fixing much later when I've forgotten the immediate context). 
```
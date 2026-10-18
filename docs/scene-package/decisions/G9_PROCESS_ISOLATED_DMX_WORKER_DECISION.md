# Scene Package G9 — Process-Isolated DMX Worker Architecture Decision

Date: 2026-10-18
Status: **Adopted bounded architecture-authority decision.** Owner-approved after Astra review and independent Claude Opus adversarial review. It became governing through the documentation checkpoint that publishes this file together with the updated `docs/governance/AUTHORITY_POINTER.md`. Sanitized for the public repository.

## Adoption record

Adoption followed the change control in `docs/governance/AUTHORITY_POINTER.md`.

| Step | Record | Outcome |
|---|---|---|
| Designer proposal | G9 bounded DMX worker decision, based on E6 Hosting Contract r3 | Proposed |
| Astra review | G9 and implementation-readiness review | **READY WITH CONDITIONS** |
| Independent Claude Opus adversarial review | Same review package, independent judgment | **READY WITH CONDITIONS** |
| Designer reconciliation | Five findings dispositioned (below) | **READY WITH CONDITIONS**, conditions incorporated here |
| Owner | Explicit approval of the G9 proposal and of this GitHub checkpoint | **Approved** |

**Designer reconciliation of the review findings:**

| Finding | Disposition |
|---|---|
| Loss of scene context across the worker boundary | Accepted (§3.1) |
| Host memory protection ending at protocol validation | Accepted (§3.2) |
| File-identity race between preflight and transfer | Accepted (§3.3) |
| Additional Blueprint clauses requiring reconciliation | Accepted (§2) |
| Moving production DMX decoding into Stage 1 | **Rejected.** It conflicts with Freeze Errata C13 (§4). |

The review texts, the Designer proposal and the Owner approval are retained privately under opaque evidence ID `EV-SP-G9-TRANSFER-001`. The approved private E6 Hosting Contract r3 is `EV-SP-E6-HC-003` (SHA-256 `894B9353A9AEF7CA54D7B19B08531AF725A0B3E839CD02F9510DC0216C26FDB7`). Its two final Owner corrections are incorporated in the public specification (§6).

## 1. Decision

Authorize **one disposable, invisible, process-isolated worker** for SFM session DMX decoding, traversal and semantic reference extraction.

The main application keeps:
- content resolution and provider precedence;
- dependency closure;
- policy and planning;
- package construction;
- verification.

The worker does not become a general-purpose analysis service.

The approved limits stay as they are:
- 256 MiB maximum input;
- 10 GiB worker committed-memory limit;
- 65-second complete analysis deadline.

The approved memory-error text applies to **both** memory-exhaustion outcomes.

## 2. Exact Blueprint exception

Line references are to `SCENE_PACKAGE_INTEGRATION_BLUEPRINT_REVISION_2.md` at commit `b3cd5d99aba7eb788746b7df8288d639c3f9dfb9`. These provisions are superseded **for this DMX worker only**, and only to the extent they conflict with this decision.

| Provision | Superseded content | What remains in force |
|---|---|---|
| §5.3 components table, `Parsing/` row (line 242) | Physical placement of the DMX reader, session reference extractor and session rules in the Scene assembly. They execute in the worker project. The Scene assembly holds the worker client and result reader. | `IKeyValuesReader` and the other component rows are unchanged. Scene application services own analysis and its results. |
| §5.4 paragraph 1 (line 264) | The in-process default for DMX analysis. Cancellation of the DMX phase is by host termination of the worker. | Background execution, no UI access, bounded readers and graph, one active scene scan per session, stale results discarded by revision, and no new host work scheduled after cancellation |
| §5.4 paragraph 3 (line 268) | The contingent status of "a second EXE/IPC/Job Object". This decision exercises that contingency for the DMX worker. | Recorded observed ranges, adversarial tests, headroom, checked-count bounds, explicit supported budgets, and incomplete-analysis reporting on limit hits |
| Stage 1 *Done* (line 435) | The prohibition on a worker EXE and IPC | Package assets and types stay behind Scene boundaries; no speculative history framework |
| §11 Q28 (line 560) | The *in-process* form of the cancellation requirement | Task faults, revision discard, measured budgets, and UI responsiveness under the largest representative sessions |
| §11 Q39 (line 571) | "No worker accidentally shipped". The approved worker ships intentionally; no other worker may. | Complete dependencies and notices, self-contained publish, offline restore policy, and offline launch of both workflows |
| §12 Removed Systems (line 596) | "Mandatory analysis host/IPC/Job Objects" is no longer a removed system, **for the DMX worker only** | Every other removed system stays removed |

**Clarifications.** These are readings of existing provisions, not supersessions.

- **§5.1 (lines 212–214) and §8.1 (line 355).**
  - The third-party DMX parser package (KeyValues2) and its generator belong **exclusively** to the worker project.
  - The Scene assembly and every main-process project hold no reference to them.
  - Scene adapters and semantic ownership stay distinct from the physical execution location.
  - Other Scene third-party packages (ValveKeyValue, ValvePak) are unaffected.
- **§5.4 paragraph 3, "Do not install arbitrary guessed limits from Revision 1 (256 MiB, …)".** The Owner-selected 256 MiB input maximum is an explicit supported budget, set against measured evidence. It is not a reinstatement of the obsolete guessed Revision 1 limit.
- **Freeze Errata C6** is **satisfied** by this approved exception, not superseded.
- **Freeze Errata C13** remains fully in force (§4).
- **Blueprint §7.** The Scene workflow keeps its **distinct Scene editor**. The private r3 phrase "inside the existing editor" does not supersede §7.

All unaffected Blueprint and Errata provisions remain authoritative.

## 3. Required worker safeguards

### 3.1 Semantic completeness

- Worker results must retain the context needed to evaluate:
  - shot and bin relevance;
  - reachability;
  - map binding;
  - resource identity;
  - unsupported conditions.
- Uncertain relevance must never be silently treated as optional.
- Classification rules must not conceal previously unknown resource-bearing slots.
- Conditions that affect completeness are reported as structured findings, not as truncatable diagnostic text.
- The representation must stay compact and bounded. Do not transfer the entire parser object graph or enumerate redundant context paths unnecessarily.

### 3.2 Host memory

- Memory protection extends beyond protocol validation, through handoff into Scene analysis.
- Use a compact accepted snapshot rather than expanding the result into millions of independently allocated objects.
- The private r3 staging formula (1.5 × result bytes + 4 MiB) is an **unverified design assertion**, not a measured guarantee.
- Account for long JSON strings, temporary decoding storage and segment overhead.
- Qualify the implemented end-to-end bound using the existing HC-T8 tests, without creating another test campaign.

### 3.3 Source identity

- Preflight, header validation and byte transfer must use **one protected source handle**, or an equivalently identity-preserving arrangement.
- The worker must decode exactly the admitted bytes.
- Failures discard partial results.
- Classification distinguishes source-file read failures from worker termination wherever the evidence permits.

## 4. Stage boundaries

**Stage 1** establishes:
- the Scene assembly;
- the worker project;
- hosting and protocol scaffolding;
- dependency isolation;
- real-solution deployment checks.

Bounded test fixtures may be used where needed. Freeze Errata C13 remains in force: **no production DMX decoder or semantic extraction bodies in Stage 1.**

**Stage 3** implements:
- actual DMX decoding, traversal and context-preserving extraction;
- the production worker's full resource and cancellation qualification.

This follows the applicable Stage 2 and semantic prerequisites. Qualification of unimplemented production code is not required before authorizing its implementation.

## 5. Unchanged architecture

These are retained:
- distinct Model and Scene editors;
- existing Model Package behavior and compatibility;
- Core/Scene ownership boundaries;
- ordered content resolution;
- dependency correctness and explicit unsupported findings;
- safe staging, ZIP verification and recipient verification;
- all applicable release and usefulness requirements;
- the Modern Prior-Art decision's evidence route and component decisions.

## 6. Implementing specification

`docs/scene-package/E6_DMX_WORKER_HOSTING_CONTRACT.md` is the public, implementation-authoritative hosting specification for this decision. It is derived from the approved private r3 with these changes:

- **The Owner's two final corrections:**
  1. one memory message for both exhaustion outcomes;
  2. the r3 approval reference reads r3.
- **The safeguards in §3.**

Where the specification and this decision differ, this decision governs.

## 7. Implementation authorization

This decision settles the worker architecture only. It does **not** authorize coding.

Before Stage 1 coding:
1. Separately record the restricted first-slice E1/E2/E4/E5 profile and its usefulness/acceptance scope.
2. Reconcile the canonical working checkout.
3. Issue an explicit, bounded coding assignment.

No broad new corpus investigation or parser research is required by G9 adoption. Later governing-document changes remain subject to the established authority procedure and explicit Owner authorization.

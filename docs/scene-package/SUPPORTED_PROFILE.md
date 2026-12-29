# Scene Package Supported Profile — First Slice

Status: **Adopted, subordinate implementation profile.** Public, sanitized.

This is the only authoritative public location of the first-slice supported profile.

**Source:** the Owner-adopted private profile r3 (`EV-SP-FSP-003`, SHA-256 `D5E4AF5A2E603E99A27F5FA1F7D748C6E749F29E350CD63DB91D31A39EAE382B`). Sections 1–9 reproduce its adopted text, with:
- one approved nonsemantic clarification, on unclassified slots (§3);
- revision-history tags and one private corpus annotation removed.

**Authority:** this profile applies, and does not amend:
- Blueprint Revision 2;
- the Freeze Errata (notably C4, C5, C7, C13 and §4.1–§4.3);
- the Modern Prior-Art decision;
- the G9 decision and its E6 hosting specification.

Where it appears to differ from them, they govern. A substantive conflict with private r3 requires STOP and explicit reconciliation.

**This profile describes required behavior of software that does not yet exist.** It does not authorize coding.

**Provenance labels:**

| Label | Meaning |
|---|---|
| **[OWNER]** | Owner-approved value or definition |
| **[AUTH]** | Restated from adopted governing text |
| **[EVID]** | Grounded in retained evidence or recorded Designer dispositions |
| **[DERIVED]** | An application of governing or Owner-adopted provisions (see below) |

**`[DERIVED]` provisions.** `[DERIVED]` identifies an application of governing or Owner-adopted provisions. The six such applications in adopted profile r3 are operative and require no further confirmation. This label does not independently authorize extensions or changes to the adopted profile.

The six are:
1. §2.1: `$envmapmask` resolves as a material-texture dependency under the ordinary relative-path rules.
2. §2.2: any `$envmap` value other than `env_cubemap` is handled by §2.3.
3. §2.3: no pattern rule may treat all `$*` parameters as non-resource, or all strings as dependencies.
4. §2.4: the typed list is closed.
5. §3: treatment of unclassified string-bearing slots.
6. §6.3: Stage 3 evaluates the same eight sessions at model/material-subgraph scope.

## 1. Scope

- **[AUTH]** The first slice covers saved SFM sessions in the G9/E6 supported profile:
  - binary-5 / `sfm_session` 20;
  - ≤ 256 MiB;
  - one isolated DMX worker;
  - model/material closure of the session's in-slice resource slots at Stage 3, extended to the supported whole-scene scope at Stage 6.
- **[EVID]** In-slice slots (Step 5B frozen rules, Step A–D): `DmeGameModel.modelName` (map inline-brush `*N` values are map-internal, not files) and `DmeMaterial.mtlName`.
- **[EVID]** Map: an **exact-identity recipient prerequisite** for the Stage 3 subgraph. This does not waive the Blueprint Stage 5 inspected-map or dependency-free-fixture requirement, or map closure and supported map behavior at Stage 6 (§6, §7).
- **[EVID]** `DmePresetGroupInfo.filenameBase`: authoring metadata when `presetGroups` is empty; **unsupported** when it is non-empty (Step 5A).

## 2. Narrow typed material overrides **[OWNER]**

**2.1 Typed texture parameter.**
- **[EVID]** `DmeMaterial.$envmapmask` holding a relative texture path (held-out H1) is an **in-slice, typed texture reference**.
- **[DERIVED]** It resolves as a material-texture dependency under the ordinary relative-path rules (§4).

**2.2 Engine token.**
- **[EVID]** A `$envmap` value equal to the engine token `env_cubemap` is **not a file reference**. It is recorded as an engine-token occurrence, with no dependency edge.
- **[DERIVED]** Any other `$envmap` value is handled by §2.3.

**2.3 Everything else, narrowly.** **[AUTH]** Errata §4.2 (C5) governs every other `DmeMaterial` `$` parameter, using its exact conditions:
- **Non-blocking warning only when every one of these holds:**
  - the string is an unmatched unknown string;
  - it is on a **qualified shader** (a shader whose relevant parameter and loading behavior is covered by evidence);
  - there is **no evidence of external loading** by that parameter;
  - **no unqualified proxy** is attached.

  The warning is "unrecognized parameter; dependency meaning not established". No missing-file node is created.
- **Blocking error:**
  - the same string in a context with evidence of resource loading, dynamic naming, or an otherwise unqualified active shader or proxy;
  - `UnsupportedMaterialSyntax`;
  - a probable candidate whose required descendants are unresolved, or that cannot itself be analyzed.
- **Information-level probable edge:** an unknown string that resolves through constrained lookup to an existing VTF or VMT. It is included conservatively, under the normal rights, collision and budget rules.
- **[DERIVED]** No pattern rule may treat all `$*` parameters as non-resource, or all strings as dependencies (G9 §3.1; E6 §6.2).

**2.4 Closed list.** **[DERIVED]** The typed list is closed at §2.1–§2.2. Adding a parameter requires an evidence-backed profile amendment.

## 3. Context-sensitive unsupported findings **[OWNER]**

- **[AUTH]** Findings carry the context from G9 §3.1 / E6 §6.2:
  - clip or container identity;
  - lane (active-timeline shot, active clip outside a shot, bin, other root-reachable content, unreachable);
  - map binding.

  Uncertain relevance is never treated as optional.
- **[AUTH]** Severity follows Blueprint **§4.2** (reachability and edge downgrade) and the **G9 §3.1 / E6 §6.2** context rules.
  - An unsupported or missing required **timeline or load-time** edge blocks.
  - An edge may be downgraded only when it is **proven reachable from editable-only content**, and then only with an explicit omission decision and report entry naming the specific bin or clip.
  - A **shared edge used by the timeline still blocks**.
  - Unknown or uncertain context is never treated as editable-only or optional.
- **[EVID]** `DmeGameTempEnt.model` (held-out H1) is a **deferred model-bearing slot**:
  - unsupported in the first slice when it is relevant in its context;
  - never silently omitted.
- **[DERIVED]** Unclassified string-bearing slots are reported as unclassified findings with their context. Their effect on completeness follows Blueprint Revision 2 §4.2, G9 §3.1 and E6 §6.2. For material-parameter cases within profile §2.3, apply Freeze Errata §4.2 (C5).
- **[EVID]** The Step 5B deferred material/texture slots (light, overlay, sprite, decal) and E3-gated slots (sound, game-sound, particle, embedded particle definition, temp-entity effects) are **unsupported findings when relevant in context**, until a later profile amendment qualifies them. The Stage 6 map/audio stratum (§6.3) requires **actual supported** map/audio behavior for its success, so Stage 6 cannot pass that stratum on unsupported findings alone.

## 4. Restricted E1 / E4 / E5 scope and prerequisite/group handling

**E1 (absolute paths) [OWNER].**
- **[EVID]** Relative-path-only support (Step 5A; Designer ruling 1).
- Absolute candidates in **load** slots are **unsupported**. Leading-slash material names are unsupported until E1-classified.
- Qualified authoring/output absolutes (render output, preset import, `lastImportedFilename`) are provenance, not dependencies. They trigger the **source-DMX privacy warning** (Step 5B).
- **E1 viability is not fully qualified.** This is not a public portability promise.

**E4 (precedence and placement) [OWNER].**
- **[EVID]** No override promise.
- Installation goes only into an **explicitly reviewed existing content root**, with destination-collision rejection and recipient conflict checks (Step 5A).
- **[OWNER] Required verification:**
  - **Higher-priority-provider check:** before a package is reported usable, every packaged or prerequisite resource is checked for a higher-priority provider in the recipient profile that would shadow it. A shadowing copy is a conflict finding, never a silent pass.
  - **Actual-winner verification:** recipient verification confirms that the expected file is the **actual winning provider** for each required virtual path, in its map/context. A correct file in a shadowed lower root is a failure (Blueprint §5.5).
- **[AUTH]** The narrow E4 evidence for the implemented profile is required at Stage 2 acceptance. It applies to every Stage 6 success (§5.2).

**E5 (stock baseline) [OWNER].**
- **[EVID]** No automatic stock classification. Provider evidence is required; a folder name is not stock evidence.
- **[OWNER] Grouped include decisions:** include, prerequisite and rights choices are made per **decision group** (Errata §4.3: logical root plus explicit permission/prerequisite scope), not per file. A packaged resource always has an explicit include decision, but that decision may be the group's.
- **[OWNER] Continued traversal through prerequisite parents:**
  - Marking a resource as a prerequisite **does not stop dependency traversal** through it.
  - Descendants are still discovered and resolved, so a custom (loose) descendant of a stock or prerequisite parent is found and needs its own disposition.
  - **No transitive pruning at stock or prerequisite parents** (Blueprint §12, "Retained").
  - "Prerequisite" never conceals unresolved closure.

**Map prerequisite.** **[EVID]** The map is an exact-identity prerequisite. A remap re-evaluates group membership, and permission is not inherited (Errata §4.3).

## 5. Session outcomes and success definitions **[OWNER]**

### 5.1 Four mutually exclusive outcomes

Every evaluated session receives **exactly one** of these outcomes:

| Outcome | Definition |
|---|---|
| **Verified success** | The tool's result meets the success definition for the stage (§5.2), **and** this is confirmed against the session's independently established expected outcome (§7). |
| **False block** | The tool blocks or reports incompleteness although the expected outcome shows the session is within supported scope and achievable. |
| **Correctly unsupported** | The tool reports the session (or a required part of it) as unsupported, and the expected outcome confirms it is outside the supported profile. |
| **Unresolved** | No verified outcome can be assigned. This covers analysis that cannot complete within the envelope, ambiguous or undetermined results, and results that cannot be checked against the expected outcome. |

Accounting rules:
- **[OWNER] Only verified success counts toward the 10/13 and 6/8 thresholds.** Correctly unsupported does **not** count as success.
- **[OWNER]** The four counts **sum to the fixed denominator** (13 or 8). No session is removed or relabelled after evaluation (Errata §4.1).
- **[OWNER] False Complete is a separate, zero-tolerance qualification failure.** A false Complete is a session the tool reports Complete when its expected outcome shows the closure is not established.
  - It can never count as a verified success, and it is **never categorized as a false block**.
  - **[OWNER]** For four-category accounting, a false Complete is assigned to **unresolved**. The separate **false-Complete flag is retained** in the evaluation record.
  - **[OWNER]** A single false Complete **fails qualification immediately**, whatever the threshold counts.

### 5.2 Stage-specific success

**Stage 3 success [OWNER].** Qualified completeness of the **model/material subgraph**:
- every relevant model/material occurrence, with its context;
- its transitive closure (MDL family, materials, textures, and the typed overrides of §2);
- resolved **provider identities** for every closure member;
- **no unresolved, potentially in-scope dependency**.

Every Stage 3 success is reported with the exact statement:

> **"Model/material subgraph complete; whole-scene completeness not established."**

**Stage 6 success [OWNER].** A **complete, usable package** at the supported **whole-scene** scope:
- all supported dependencies and prerequisites dispositioned;
- exact-byte archive verification;
- the applicable **recipient verification**, including E4 higher-priority-provider and actual-winner checks (§4).

## 6. Thresholds, strata and decision burden **[OWNER]**

### 6.1 Thresholds

| Gate | Cohort | Threshold (verified successes) |
|---|---|---|
| **Stage 3 regression** | The 13 Step 5B sessions: A0, D1–D8, H1–H4 | **≥ 10 / 13** |
| **Stage 3 prospective qualification** | The 8-session prospective cohort (§7) | **≥ 6 / 8** |
| **Stage 6 full profile** | The same 8-session prospective cohort | **≥ 6 / 8**, with **at least one verified success per stratum** (§6.3) |

### 6.2 Limits for every evaluation above

| Limit | Value |
|---|---|
| False blocks | ≤ **1** session |
| Unresolved | ≤ **1** session |
| False Complete | **0** |

### 6.3 Stage 6 primary strata

The prospective cohort holds **two prospectively reserved sessions per stratum**, eight in total:

| Stratum | Description |
|---|---|
| S1 | Simple models |
| S2 | Rigged / multi-shot |
| S3 | Map / audio |
| S4 | Stock-heavy / third-party |

- Stage 6 requires **at least one verified success in each stratum**.
- In S3 that success must include **actual supported map/audio behavior**, not merely correctly unsupported map or audio findings.
- **[DERIVED]** Stage 3 evaluates the same eight sessions at model/material-subgraph scope. Map/audio functionality that is not yet implemented is reported as not yet evaluated (Errata C4). It is not a false block.

### 6.4 Group-decision burden (Stage 6, completed sessions)

**Limit:** median ≤ **3**, maximum **6** decisions per completed session.

**Counting rule [OWNER]:**
- **What counts:** each **independent operator choice** about a provider/root group, a prerequisite, a rights scope, or an ambiguity/conflict.
- **Unit:** **decisions, not clicks or files.**
- **Distinct obligations count separately**, even when presented together on one screen or dialog.
- **First-use measurement:** the burden is measured on **first use**, with **no fixture-specific pre-accepted choices** (no saved decisions or tuned defaults for that session).
- **Separate reporting:** decisions made during **unsuccessful attempts** are reported separately. They are not merged into the completed-session median or maximum.

## 7. Corpus independence and evidence timing **[OWNER]**

1. **Regression set.**
   - **[OWNER/EVID]** The 13 Step 5B sessions are **regression** fixtures for Stage 3.
   - H1–H4 were held out during Step 5B rule freezing, but their findings (E2-3, E2-4) have since informed the profile. They are **not represented as blind validation** anywhere.
   - The E2-3 and E2-4 HOLDs stay on record.
2. **One prospective cohort.**
   - **[OWNER]** A single cohort of **eight** sessions, **two per stratum**, serves **both** Stage 3 prospective qualification and Stage 6 full-profile qualification.
3. **Freeze before qualification.**
   - **[OWNER]** Before the first qualification evaluation, the cohort's **identities** are frozen (SHA-256, staged read-only, Owner-approved), and so is each session's **independently established expected outcome**: expected dependencies, providers and supported/unsupported disposition.
   - Expected outcomes are not derived from the tool under test.
4. **Disclosure of prior exposure.**
   - **[OWNER]** Any prior exposure of a cohort session (to rule development, earlier inspection or tuning) is disclosed in the evaluation record.
5. **Replacement rule.**
   - **[OWNER]** A cohort session is replaced **only** when rule tuning has compromised its independence.
   - The replacement is reserved and frozen under the same rules before it is used.
   - The replacement and its reason are recorded. Sessions are never replaced because of an unfavorable outcome.
6. **Timing.**
   - **[AUTH]** Profile and thresholds are adopted before Stage 1 (Blueprint Stage 1 dependencies; G9 §7). They are applied at Stage 3 (subgraph) and at Stage 6 (full profile, before Stage 7 persistence/UI) (Errata C4).
   - They are not changed after results are seen (Errata §4.1).
7. **No new corpus round before coding.** **[EVID]** Both reviews recommended this. Reserving the prospective cohort is a qualification-preparation step, not a research round.

## 8. Worker envelope **[OWNER/AUTH]**

- **[AUTH]** The G9/E6 envelope is unchanged:
  - input ≤ 256 MiB;
  - worker committed memory 10 GiB;
  - 65-second deadline;
  - one invisible, disposable worker.
- **[OWNER]** The **65-second / 10-GiB envelope governs DMX worker analysis only:** from analysis start, through admission, transfer, decoding, traversal and extraction, to the **validated handoff** of the accepted snapshot into Scene analysis (E6 §3, §7.5).
- It does **not** cover downstream operations:
  - content resolution;
  - dependency closure;
  - planning;
  - staging;
  - archive creation and verification;
  - recipient verification.

  These remain under Revision 2's ordinary rules (§5.4 bounded readers/graph, cancellation, incomplete-analysis reporting).

## 9. Preserved records and boundaries

**[EVID]** These HOLDs are preserved and never relabelled:
- Step D historical R1 HOLD (editability unqualified; required before public release);
- Step D tooling HOLDs;
- D0 assessor HOLD (beside the Designer PASS);
- Step 5B E2-3 and E2-4 held-out HOLDs;
- Step 5B in-process cancellation HOLD (resolved architecturally by G9, not passed in-process).

**[AUTH]** Stage 1 is **scaffolding only**: Scene assembly, worker project, protocol and hosting scaffolding, dependency isolation, and real-solution deployment checks, with bounded fixtures. **No production DMX decoder or semantic-extraction bodies** (Errata C13; G9 §4). Production decoding, traversal and extraction are Stage 3.

**[AUTH]** This profile does not authorize coding. Stage 1 needs a separate explicit assignment.

## 10. Adoption

The Owner adopted profile r3 on 2026-10-18 (`EV-SP-STAGE1-AUTH-001`). Its public location and the two nonsemantic clarifications (unclassified slots and `[DERIVED]` status) were approved on 2026-12-29 (`EV-GOV-REV3-001`).

Adoption of this profile does not start or reauthorize Stage 1.

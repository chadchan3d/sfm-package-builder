# SFM Package Builder — Implementation Ledger

Last updated: `2026-12-30` (public sanitized checkpoint: E5-A r2 stock-provider amendment adopted by the Owner)

Maintainer: Claude Code

This is the public, sanitized Ledger revision. A fuller private Ledger and all raw evidence are retained outside the repository. They are referenced here only by opaque evidence ID.

## Repository / working state
- Repository: `chadchan3d/sfm-package-builder`, branch `main`.
- Parent of this checkpoint: `bd657f53b64c6dc2f339621d626e08bee8e3ef6a` ("Add Stage 1 Scene worker infrastructure").
- This checkpoint is documentation only. It adds `docs/scene-package/decisions/E5_A_R2_DISTRIBUTION_AWARE_STOCK_PROVIDER_AMENDMENT.md` and changes `docs/governance/AUTHORITY_POINTER.md`, `docs/scene-package/CURRENT_STATUS.md` and this Ledger. Its exact identity is bound privately under `EV-PUB-CHK-012`.
- **Accepted Stage 1 content:** tree `1a40715b7f91dd91e37da42c86c59c77c5d88e0e`, published as `bd657f53…` with two refreshed documents (`EV-PUB-CHK-009` to `-011`).
- The canonical working checkout was reconciled with GitHub `main` on 2026-10-18 (`EV-SP-CANON-RECON-001`). It was clean at the parent commit before Stage 1 began.

## Governing authority
- Accepted repository baseline: `main` @ `8503b0c3dc5e429424acb42f7b706809dd1de75f`.
- Committed governance baseline: `3953654b020ea2e5d5db579a083ccdc3b8f4fcb3`.
- Blueprint/errata/decision identities (Git objects):
  - `docs/scene-package/SCENE_PACKAGE_INTEGRATION_BLUEPRINT_REVISION_2.md` blob `3eb85679510c4e5ec333bbceb6eedccc3fc7a21b`, SHA-256 `64DD9981B0C4A8B59D3B11DEB0C708FF7B59B8E933D28517B96214E50976015C` (unchanged)
  - `docs/scene-package/REVISION_2_FREEZE_ERRATA_AND_AUTHORITY_RECORD.md` blob `085499b2c3e88e95d82023732ee8b5859ea095b1`, SHA-256 `4C43CC7DDE185B52C506F0CE6BDC7060113D22BEA582DD2FA93294CDE3BF0099` (unchanged)
  - `docs/scene-package/decisions/MODERN_PRIOR_ART_ARCHITECTURE_DECISION.md` blob `d0e6704e25a64d219dc7363be38ffbc180a7ff8c` (unchanged)
  - `docs/scene-package/decisions/G9_PROCESS_ISOLATED_DMX_WORKER_DECISION.md` blob `a62d6948fd7a64742a215d602cfdbd408866553f` (unchanged; adopted 2026-10-18)
  - `docs/scene-package/E6_DMX_WORKER_HOSTING_CONTRACT.md` blob `8c340b7af8339f256d85931184817f619fa89273`, SHA-256 `B13AC565FD167AB61BEFE5E3FB6E2F4F810ECA64B633FCD4A3B5CA521F99ADA2` (amended 2026-12-29; subordinate to G9; blob at original adoption `793a1f1beffb073c0f5b16b8f92909d74def099f`)
  - `docs/scene-package/decisions/E5_A_R2_DISTRIBUTION_AWARE_STOCK_PROVIDER_AMENDMENT.md` blob `d5b85619382be12995f549b706f31769ea47584c`, SHA-256 `60B793D09AE9F4C072F6414B43B3808E148D233B9D7D377DD60714D9B9A15B93` (**new; adopted by the Owner 2026-12-30**)
  - `docs/scene-package/SUPPORTED_PROFILE.md` blob `1e49bb59ec97f21a0f50b595110e558e9dace9cd`, SHA-256 `4986EE6CB86FEC93CF9F793BE9A080529293214AB5CFC67869FB8984C8F5A9A6` (subordinate implementation profile; source `EV-SP-FSP-003`, SHA-256 `D5E4AF5A2E603E99A27F5FA1F7D748C6E749F29E350CD63DB91D31A39EAE382B`)
- Precedence:
  - Later bounded decisions govern only the clauses they expressly supersede. The Modern Prior-Art decision covers evidence order and scope; G9 covers DMX worker hosting only; E5-A r2 covers stock-provider identity and the clauses it names. Then Freeze Errata, then Revision 2.
  - The E6 hosting specification is subordinate to G9. The supported profile is subordinate to all of these.
- Operating contracts: **Revision 3**, adopted by the Owner; published and operative since `73b2d975…`, and unchanged by this checkpoint. Manifest SHA-256 `28628699E1235B242173074DF83C1EA02383375BC41681B67258E3160CE13369`, blob `7b6d8418196031c55bb7008c8dd5e56b3215c3d0`. The previous revision was Revision 2 (manifest SHA-256 `65C7B029A181653268A1DF8C9EC1346D9FF1A41450099523C1C072F704A676AD`).
- **Amended contract identities:**
  - `CLAUDE.md`: SHA-256 `51C6D3A7D2097EF1D859EC78EB478498C0D246B710C943A528E29BED9B8D450B`, blob `977f202b6152bfb7c12a15240eb5865901b1a256`.
  - `docs/governance/AUTHORITY_AND_ROLES.md`: SHA-256 `0345366EB2519C47FE835191D6155855E409E71BA056DB8616253D620C660A85`, blob `8132c58cf92348f6c3c611ff44278effc0b6ea4e`.
  - `docs/governance/AUTHORITY_POINTER.md`: SHA-256 `29DF68ECBF665B39A740F4F488739DC39D578128C845303642787F7198428667`, blob `f304839736e3163efe5489045b212af6c6f4f5b3`. The G9-era identity was SHA-256 `285970A695E0F1036641ED4B8546A80BFDB7F705BE631751AA8D1C9374479281`, blob `713968418baa4d4b723f2febfe58e4a1569457ac`; the identity pinned by the Revision 2 manifest was `C199E6E62D503F4F6841879381F3A99459EB925AAA4150F7EE8407993BBC80C7`.
  - The other seven contracts are carried forward unchanged.
- **Pointer amended for E5-A r2.** `docs/governance/AUTHORITY_POINTER.md` is now SHA-256 `B90C36B82E3283AF6252208C157D9346559FA75422FC6A4219A1E00481FCAF40`, blob `406f186a1a52a073eacc5c3ffc3070e93afff1eb`. The Revision 3 manifest is unchanged and still pins the previous SHA-256 `29DF68EC…8667`; this entry is the explicit amended-identity record its rule allows.
- **Adoption record** (`EV-GOV-REV3-001`):
  - Revision 3: Astra authored; NEON reviewed independently (READY WITH EXACT CORRECTIONS); corrections accepted; Owner adopted.
  - Revision 2's independent Claude Opus review of this governance change was **not** performed. The Owner granted a one-time exception, limited to Revision 3 and its checkpoint. It is used up. Its scope is recorded in the Authority Pointer.
  - E6 controlled-failure amendment: Designer proposal, Astra review, independent Claude Opus review (READY) and Owner approval. No exception was needed.
- Approved design changes not yet incorporated: none. E5-A r2 is incorporated by this checkpoint. The Step 5A Designer dispositions remain scoped dispositions (below).

## Current milestone
- **Assignment:** Stage 2 prerequisites: E4/E5 evidence and the stock-baseline design correction.
- **Status: `HOLD`.** Stage 2 is not authorized and has no production code.
  - **Design contradiction, resolved by amendment.** The examined SFM distribution (app 1840, build 489744) contains no VPK archives, on disk or in its eight depot manifests. The Blueprint's VPK-only stock baseline could therefore never match (`EV-SP-S2-PREREQ-001`). Astra authored E5-A r2, NEON confirmed its findings resolved, and the Owner adopted it on 2026-12-30 (`EV-SP-E5-ARCH-ADJ-002`).
  - **E5:** prerequisites E5-P01 to E5-P08 are outstanding. A bounded assignment is prepared, not authorized. Existing size and SHA-1 comparisons are supporting evidence only.
  - **E4:** a runtime test is prepared and self-tested, `NOT RUN` (`EV-SP-S2-E4-KIT-001`). It is a separate requirement.

### Stage 1 (completed milestone)
- **Assignment:** Stage 1, Scene assembly, worker infrastructure and synthetic qualification (`EV-SP-S1-ASSIGN-001`; corrective milestone `EV-SP-S1-CORR-ASSIGN-002`).
- **Completion criterion:** implemented, qualified with synthetic data, independently reviewed, observed by the Owner, and formally accepted.
- **Status: `PASS`. Accepted by the Owner 2026-12-30 (UTC)** (`EV-SP-S1-ACCEPT-001`), for tree `1a40715b7f91dd91e37da42c86c59c77c5d88e0e`.
- **How it got there:**
  - The original candidate (tree `0fcc03a1bcb7cc22b73f74bea827741a9205930c`) was **not** accepted. NEON's independent review found blocking gaps; Astra ruled HOLD; a supplementary Claude Opus review added findings.
  - One corrective milestone addressed them. NEON's closure review: PASS subject to conditions. Astra closed both referred questions with no amendment. All conditions were checked and met (`EV-SP-S1-FINAL-REVIEWS-001`).
- **Not accepted by this:** production DMX decoding, any later stage, or a release.
- **Previous milestones:**
  - Operating Baseline Revision 3 checkpoint `73b2d975…`: `PASS`; published and verified (`EV-PUB-CHK-005` to `EV-PUB-CHK-008`).
  - Canonical checkout reconciliation: `PASS` (`EV-SP-CANON-RECON-001`).
  - First-slice profile r3: adopted 2026-10-18 (`EV-SP-FSP-003`).
  - G9 adoption checkpoint `86600772…`: `PASS`; published and verified (`EV-PUB-CHK-003`, `EV-PUB-CHK-004`).
  - Documentation checkpoint `b3cd5d99…`: `PASS`; published and verified (`EV-PUB-CHK-001`, `EV-PUB-CHK-002`).
- **Admission HOLD, resolved:** the first Revision 3 input package contained the wrong Astra record. Preparation stopped before any change. A corrected package was admitted (`EV-GOV-REV3-001`).

### Scene Package decision and qualification history (verified; scoped)
- **Step 5B — E2 corpus and E6 parser qualification** (`EV-SP-5B-01`; offline; 13 Owner-approved sessions; overall `PARTIAL`):
  - **Corpus.** A0 anchor, D1–D8 discovery and H1–H4 held-out, all binary-5 / sfm_session-20 (`EV-SP-5B-PROP-001`, `EV-SP-5B-STAGE-001`).
  - **E2 decoding and structure: `PASS` at corpus scope.** Zero errors; input bytes unchanged.
  - **E2 held-out completeness: `HOLD`.**
    - H1 revealed an in-slice texture path in `DmeMaterial.$envmapmask`, and an out-of-slice `DmeGameTempEnt.model` slot.
    - The frozen `DmeMaterial|$*` pattern rule had concealed the material case.
  - **Absolute paths:** authoring/output slots only, so a source-DMX privacy warning is required. Leading-slash material names remain an unresolved E1 case.
  - **E6 findings:**
    - packages identical to nuget.org;
    - MIT by expression, with no notice files;
    - generator DLL asset-exclusion recommendation;
    - disposable graph built with 0 warnings and published;
    - 52 malformed cases contained, 14 of them accepted silently;
    - about 2 KB of peak memory per element;
    - **no cancellation API.** In-process cancellation is a HOLD, which led to G9.
  - A probe enumeration defect was fixed by snapshot traversal; the first run is preserved.
- **Large-DMX qualification** (`EV-SP-LQ-01`; L1–L3 Owner production sessions; frozen Step 5B probe; 12 GiB / 70 s Job-Object envelope; one run each):

  | Session | Size | Total time | Peak commit | Result |
  |---|---|---|---|---|
  | L1 | 93.4 MB | 14.43 s | 1.687 GiB | PASS |
  | L2 | 131.3 MB | 21.80 s | 2.564 GiB | PASS |
  | L3 | 215.4 MB | 39.18 s | 4.746 GiB | PASS |

  - Containment demonstrated: OS job memory limit; managed-heap ceiling at 75% of the job limit; deadline termination confirmed in 43.4 ms.
  - Originals unchanged.
- **E6 Hosting Contract.**
  - r1 (`EV-SP-E6-HC-001`) and r2 (`EV-SP-E6-HC-002`) are superseded.
  - **r3 (`EV-SP-E6-HC-003`) is approved by the Owner, with two final corrections:**
    1. one memory-exhaustion message for both outcomes;
    2. the approval reference reads r3.
  - **Owner production limits:** input ≤ 256 MiB; worker commit 10 GiB; complete deadline 65 s from analysis start; no fixed minimum RAM; binary-5 / sfm_session-20; one invisible disposable worker.
  - Element, attribute, pass and result-count caps from earlier candidates were removed.
- **Reviews** (`EV-SP-ASTRA-G9-001` review package; `EV-SP-G9-TRANSFER-001` records):
  - Astra: **READY WITH CONDITIONS**;
  - independent Claude Opus: **READY WITH CONDITIONS**;
  - Designer reconciliation accepted four findings (scene context, host memory through handoff, single protected source handle, additional clauses) and rejected production decoding in Stage 1 (Errata C13).
- **G9 decision: adopted 2026-10-18 (`86600772…`).** It supersedes, for the DMX worker only:
  - §5.3 `Parsing/` row;
  - §5.4 ¶1 and ¶3;
  - Stage 1 *Done*;
  - Q28 and Q39;
  - the §12 removed-systems entry.

  It also records:
  - readings of §§5.1 and 8.1, and of the §5.4 Revision 1 limits sentence;
  - C6 satisfied; C13 in force;
  - the distinct Scene editor retained.

  Its public implementing specification is `docs/scene-package/E6_DMX_WORKER_HOSTING_CONTRACT.md`. **G9 does not authorize coding.**

### Scene Package evidence history, Steps A–5A (verified; scoped)
All runtime findings below concern one genuine saved session (binary-5 / sfm_session-20) with one custom model/material fixture, on one SFM installation.

- **Stage 0A** (existing-evidence harvest): accepted. No E1–E7 clause fully satisfied (`EV-SP-S0A-01`, `EV-SP-S0A-02`).
- **Step A** (structural decoding): pinned KeyValues2 1.0.0 parsed the session.
  - 58 elements, zero errors, bytes unchanged.
  - Only relative resource values: one custom model occurrence, the active film's map name, and a `filenameBase` with an empty preset list.
  - One-file scope only (`EV-SP-A-03`, `EV-SP-A-04`).
- **Step B** (independent expected closure from the fixture's construction truth):
  - five required custom assets (MDL, VVD, DX90 VTX, VMT, VTF);
  - two policy-permitted companions (DX80 VTX, SW VTX);
  - 12 structural associations corroborated by an independent decoder;
  - map closure held; `filenameBase` unresolved (`EV-SP-B-01` to `EV-SP-B-03`).
- **Step C** (SFMPackager black-box comparison):
  - the archive held all five required assets byte-exact, plus the unchanged root DMX, the saved map and 30 map-related extras;
  - accepted as a bounded observation with disclosed protocol deviations; closed without repeat (`EV-SP-C-03` to `EV-SP-C-05`).
- **Step D, historical attempt:** D0 PASS, R0 PASS, R1 HOLD (`EV-SP-D-02`, `EV-SP-D-03`).
  - R1 restored model/material, but the representative transform edit did not establish visible motion.
  - The R1 adjudication replaced the edit prospectively with an interactive-inspection use test (R1-U), kept the R1 HOLD, and left editability unqualified (`EV-SP-D-ADJ-01`).
  - Three later R1-U attempts stopped on tooling (`EV-SP-D-04` to `EV-SP-D-06`).
- **Step D tooling:**
  - The fresh no-reuse campaign governs (`EV-M4A-AUTH-001`).
  - Observation method: an external retained-process-handle method (`EV-M4C-A1-AUTH-001`, `EV-M4C-R2-AUTH-001`).
  - Recorder: a foreground per-row recorder with an independent assessor and hash-chained seals, qualified non-natively and adopted by the Owner (`EV-M4C-R2-QUAL-001`, `EV-M4C-R2-QUAL-003`, `EV-M4C-A2-AUTH-001`). Row-adapted candidates were preserved per row.
- **Step D fresh campaign `b30e4987` — all eight rows accepted:**

  | Row | Result | Evidence |
  | --- | --- | --- |
  | D0 donor baseline | PASS by Designer manual evidence-integrity adjudication; assessor HOLD retained (attempt-01 was a tooling HOLD) | `EV-SP-D-FRESH-D0-02` |
  | R0 pre-install absence | PASS | `EV-SP-D-FRESH-R0-01` |
  | R1-U receiver unit + interactive inspection | PASS | `EV-SP-D-FRESH-R1U-01` |
  | M0 material pair withdrawn | PASS | `EV-SP-D-FRESH-M0-01` |
  | M1 material pair restored | PASS | `EV-SP-D-FRESH-M1-01` |
  | R2 alternate geometry | PASS | `EV-SP-D-FRESH-R2-01` |
  | R3 post-warm absence | PASS | `EV-SP-D-FRESH-R3-01` |
  | R4 recovery of the receiver unit | PASS | `EV-SP-D-FRESH-R4-01` |

  - **Allowable conclusion:** *scoped receiver claim established for interactive inspection and the measured model/material controls.* It covers this one saved scene, with its declared map/support environment, on the same installation.
  - It is not the transform-edit witness. The historical R1 HOLD stands. Editability, persisted edits, cross-installation portability, precedence over conflicting copies, map closure and other runtime classes are not established.
- **Final restoration:** Owner-run and independently verified PASS (`EV-SP-D-FRESH-CLOSEOUT-01`).
  - Donor baseline restored with exact identities.
  - Receiver files and experiment-created folders are absent.
  - Protected autosaves, profile and configuration are unchanged.
  - Shared Steam bookkeeping is documented, not restored.
  - Normal SFM use is permitted. Recovery copies and evidence are retained privately.
- **Step 5A reconciliation** (`EV-SP-5A-01`; existing evidence only):
  - **R1 edit HOLD — deferred.** For the narrow failed claim there is a plausible but unconfirmed structural hypothesis (a play-mode channel with a single logged key); it is not an established cause. Editability is not claimed. The minimal later observation would be a paired donor/recipient normal-route edit.
  - **Map closure — deferred to Stage 6.** The proposed first slice treats the map as an exact-identity recipient prerequisite. This does not waive Blueprint Stage 5's inspected-map or dependency-free-fixture requirement.
  - **`filenameBase` — resolved** for the first slice: no derived resource is required. Unsupported when the preset list is non-empty.
  - **Step C's 30 extras — resolved** as one map-derived support class.
  - **Q05 — resolved** at one-scene, one-installation, DX9-profile scope.
  - **E1/E4/E5 — first-slice scope limits only.** These are not waivers. E1 viability, narrow E4 qualification and the applicable E5 stage requirements remain outstanding.
  - **E2 corpus and E6 parser adoption** were blocking at the time. They were carried out in Step 5B (above).
  - No governing-invariant contradiction.
- **Designer dispositions** (scoped dispositions, not replacement governing authority):
  1. **Relative paths only.** Relative-path-only support is acceptable for the first internal slice; absolute or topology-sensitive candidates are reported as unsupported. **E1 viability is not fully qualified.** This is not a public portability promise.
  2. **Editability timing.** Transform editability is not a prerequisite for the limited internal Stage 5 milestone. Under the current product definition, editability must be qualified before public release. The historical R1 HOLD is preserved.
  3. **Push gate.** Predecessor commit `3953654b…` had to pass its own push gate before publication. **Satisfied** (`EV-PUB-CHK-001` r4; published with `b3cd5d99…`).

### Governance and tooling milestone history (verified; retained)
- M1 — Claude Code migration / transfer admission: `PASS` (`EV-M1-GIT-001`, `EV-M1-OPC-001`, `EV-M1-PROV-001`, `EV-M1-OPS-001`, `EV-M1-TEST-001`, `EV-M1-TEST-002`, `EV-M1-LEDGER-001`).
- M2 — governance status normalization and publication candidate: `PASS`. The commit-content gate passed (`EV-M2-NORM-001`, `EV-M2-GATE-001`).
- M3 — local governance commit `3953654b…` with post-commit checkpoint: `PASS` (`EV-M3-COMMIT-001`, `EV-M3-LEDGER-001`). It was later pushed under the publication checkpoint (`EV-PUB-CHK-001`, `EV-PUB-CHK-002`). M3A: Astra synchronization audit, READY WITH NON-BLOCKING CONDITIONS.
- M4 — Scene Package evidence-state reconciliation: `PASS` (`EV-M4-SP-RECON-001`, `EV-M4-SP-INDEX`).
- M4A — Owner route decision: the fresh no-reuse Step D campaign governs. Historical D0/R0 are cited only for what they established (`EV-M4A-AUTH-001`).
- M4B — Designer selection of the external retained-process-handle observation method. Method selection was not campaign readiness.
- M4C-R1 — read-only tooling reconciliation (`EV-M4C-R1-REPORT-001`). It confirmed the original continuous observer failed (heartbeat publication denied); the root cause was not established (`EV-M4C-ASTRA-001`).
- M4C-A1 — Owner adoption of the tooling-amendment design approach, after Astra review READY WITH CONDITIONS (`EV-M4C-A1-AUTH-001`). Design approval only.
- M4C-R2 — foreground D0 recorder, qualified non-natively: 63/63 cases at declared scope (`EV-M4C-R2-AUTH-001`, `EV-M4C-R2-QUAL-001`).
  - The v1 typed-console supplement was a **HOLD** (input defect; `EV-M4C-R2-QUAL-002`).
  - A bounded correction produced v2, `PASS` at declared scope (`EV-M4C-R2-QUAL-003`).
- M4C-A2 — Owner adoption of v2 for D0 after Designer review (PASS with documented limitations) (`EV-M4C-A2-AUTH-001`). v1 was never adopted.
- Fresh campaign `b30e4987`: rows D0 through R4 and the closeout, as tabled above. Each row ran on a preserved, row-adapted candidate (v3–v11; `EV-M4C-R2-CANDIDATE-003` to `-011`).
- Publication checkpoint `b3cd5d99…`: `PASS` (`EV-PUB-CHK-001`, `EV-PUB-CHK-002`).

### Retained HOLD / invalid records
- Step D first D0: INVALID (wrong subject opened) (`EV-SP-D-01`).
- Step D historical R1: HOLD (transform motion unestablished) (`EV-SP-D-02`). Preserved; never relabelled PASS.
- Step D R1-U tooling HOLDs (`EV-SP-D-04` to `EV-SP-D-06`). The aborted-attempt recovery was verified (`EV-SP-D-07`).
- Original fresh-campaign continuous-observer tooling HOLD (`EV-SP-D-08` to `EV-SP-D-10`). Its root cause was not established; it was superseded by the adopted foreground method.
- M4C-R2 v1 typed-console HOLD (`EV-M4C-R2-QUAL-002`).
- Fresh D0 attempt-01 tooling HOLD (`EV-SP-D-FRESH-D0-01`). The D0 automatic-assessor HOLD is retained beside the Designer's PASS adjudication.
- Step A and Step C acquisition/preflight HOLDs, superseded by the accepted attempts (`EV-SP-A-01`, `EV-SP-A-02`, `EV-SP-C-01`, `EV-SP-C-02`).
- Step 5B E2 held-out completeness HOLDs: E2-3 (texture-typed `DmeMaterial` parameters) and E2-4 (`DmeGameTempEnt.model`) (`EV-SP-5B-01`).
- Step 5B in-process cancellation HOLD (`EV-SP-5B-01`). Resolved architecturally by G9; it is not an in-process pass.

**Partial / open**
- Step B map closure: deferred to Stage 6 (see Step 5A).
- Provider equivalence, general precedence, cross-installation portability and editability: not established.
- E2 held-out completeness: PARTIAL. The HOLDs stay on record; the adopted profile sets first-slice dispositions for both findings.
- Production DMX worker: hosting and protocol are implemented and qualified with synthetic data. Decoding is not implemented. HC-T1, HC-T2, HC-T2b and HC-T7, and the production parts of HC-T3, HC-T4, HC-T5 and HC-T10, remain for Stage 3.

**Deferred / not run**
- Frozen E1 campaign: deferred, not passed. P4 paused (preparation HOLD, zero baseline rows). P2 parked. Universal P6 deferred.
- Not established for a supported profile: E1 viability, E3, E4 precedence, E5 baseline, E7. Notices, generator exclusion in the real graph, and the release security audit remain at their stages.

**Gate mapping**
- Modern route steps 1–4: satisfied at the scoped one-scene model/material level.
- Step 5:
  - reconciliation (5A) complete;
  - corpus/parser qualification (5B) complete, overall PARTIAL;
  - large-DMX qualification complete.
- Step 6 (component/adoption decisions): G9 hosting and the first-slice profile, with its acceptance criteria, are adopted. The eight-session prospective cohort is not yet reserved.
- Step 7 (bounded product integration): Stage 1 is accepted. Errata C13 bounded it to scaffolding; production DMX decoding and extraction belong to Stage 3. No later stage is authorized.

**Contradictions:** none against a governing invariant. No DESIGN REVIEW REQUIRED.

## Implemented state
**Stage 1 (accepted).** No application feature starts the worker yet, and it decodes nothing.
- `src/SfmPackageBuilder.Scene`: analysis contracts, worker host, protocol reader and validation, immutable result snapshot.
- `src/SfmPackageBuilder.SceneWorker`: the isolated worker process. It pins the KeyValues2 1.0.0 parser; its decoder is a placeholder that reports decoding as unavailable.
- `docs/scene-package/STAGE1_WORKER_PROTOCOL_V1.md`: the protocol specification. Its status line still reads "pending review" because the accepted bytes are published unchanged; this Ledger records the acceptance.
- `tests/SfmPackageBuilder.Scene.Tests`, `.Scene.FixtureWorker` and `.Scene.HostProbe`: tests, synthetic worker and measurement helper.
- `SfmPackageBuilder.sln`, the WinForms project file and `BUILD.md`: solution, publish and build integration. Publishing the application now also publishes the worker beside it.
- `outputs/release-assets/licenses/KEYVALUES2_LICENSE.txt`: the parser's MIT notice.

**Model Package.** Core, WinForms C# source and the existing tests are identical to the v1.0.4 publication commit `e3caabce45192419e97dd9c6b9ece68fad2cf246`. Only the WinForms project file changed. All Scene Package probes, launchers and Step D tooling were private, disposable evidence tooling outside the repository.

## Verification / evidence
- **Stage 1** (`EV-SP-S1-CORR-QUAL-001`; .NET SDK 10.0.400; one machine; synthetic sessions only):

  | Check | Result |
  |---|---|
  | Scene tests | 261 passed, 0 failed (256 plus 5 deliberately visible detector controls) |
  | Model tests: Core / Integration / WinForms | 413 / 4 / 127 passed, 0 failed, 2 skipped (fixtures absent, as before) |
  | Build and publish | 0 warnings; worker published beside the application; parser absent from the main process |
  | Host memory growth | largest measured 426,168,320 bytes, against a limit of 553,648,128 fixed before measuring |
  | HC-T9 Owner observation | 256 passed; no unexpected window, console, dialog or taskbar entry seen (`EV-SP-S1-HCT9-002`) |

  - Scene results are from the accepted tree. Model suites ran at tree `7b9fa223…` and publishing at `5f5e6077…`. Later edits touched only the licence notice and Scene test sources.
  - Nothing was rebuilt or rerun for the Stage 1 checkpoint or for this one.
- Earlier Model Package qualification: 544 passed / 0 failed / 2 fixture-gated skips (`EV-M1-TEST-002`).
- Toolchain recorded at M2: Git 2.41.0 (`core.autocrlf=true`); Python 3.10.6 for manifest and scan tooling.
- **Scene Package evidence:**
  - Runtime rows were native SFM runs with Owner/operator observation, recorder receipts and an independent assessor.
  - Step 5A was static reading of retained evidence.
  - Step 5B and the large-DMX qualification were offline automated parser measurements on read-only staged copies, with pinned packages, SDK 10.0.400, and the probe and launcher identities recorded privately (`EV-SP-5B-01`, `EV-SP-LQ-01`).
- Governance evidence: `EV-M1-*`, `EV-M2-NORM-001`, `EV-M2-GATE-001`, `EV-M3-COMMIT-001`, `EV-PUB-CHK-001` to `-009`, `EV-GOV-REV3-001`, `EV-REC-ID-001`, `EV-NEON-PREP-001`, `EV-NEON-PREP-002`; Ledger revision identities retained privately.
- This checkpoint: static identity and sanitation checks only. No build, test or SFM run.

## Failures / uncertainties / untested behavior
- **Stage 1 limits:**
  - Synthetic data on one machine. Production decoding, its memory and its time are not qualified.
  - Cancelling blocked file access was tested on two real Windows cases only, not on network drives, removable media or security software. If storage ignores cancellation, the host reports an internal failure and blocks new analyses until the file is released.
  - On a PC whose cores are all busy, the below-normal-priority worker can stall until the deadline.
  - After a deliberate crash, Windows ran its error reporter invisibly. That conforms; a visible one would not.
  - The production serializer's buffering must be qualified at Stage 3.
  - Nonblocking evidence gaps: exact source trees were not kept for three superseded development runs; peak memory was not split by component; a few workers in helper processes had narrower automated window observation; recovery time was not measured.
- **Stage 1 failures retained:** the original candidate's review result and the failed development runs (`EV-SP-S1-QUAL-001`, `EV-SP-S1-CORR-QUAL-001`).
- Model Package: MDL golden-oracle and installed-SFM acceptance fixtures are skipped. WinForms.Tests require build artifacts inside the repository tree (`EV-M1-TEST-001`).
- Scene Package runtime claims are scoped to one scene on one installation. The historical R1 HOLD and the Step D tooling HOLDs remain historical records.
- Large-DMX results come from the qualification probe on one workstation, one run each. Not measured:
  - the production worker;
  - the exact 10 GiB / 65 s envelope;
  - about 205–256 MiB inputs;
  - lower-RAM machines;
  - variance.
- The committed M2 Ledger revision's `Last updated` value is later than its actual staging time. This is a non-substantive timestamp inaccuracy.

## Transfer admission
- Accepted baseline verified: yes.
- Operating contracts approved/pinned: yes. Admission was under Revision 2; Revision 3 identities are recorded above.
- Model Package baseline build/test capability verified: yes (`EV-M1-TEST-002`; gaps as above).
- Outstanding operational ownership/HOLDs: none active. Step D campaign `b30e4987` is closed and restored. Retained private recovery copies remain under Owner authority (`EV-SP-D-FRESH-CLOSEOUT-01`).
- Transfer admission: `PASS` (M1).

## Sanitation / publication
- Private-only material: none in this checkpoint. It contains no private review texts, session names, scene files, private paths, receipts or binaries. Private material is referenced by opaque evidence ID only.
- Third-party material: none added by this checkpoint. Already published: the KeyValues2 MIT notice, verbatim. The Owner approved keeping the upstream author's public address in that notice (`EV-SP-S1-O2-001`). The library itself is not in the repository.
- Checkpoint identity and gate results: bound privately under `EV-PUB-CHK-012`.
- Commit/push authorized: none at preparation. Each needs explicit Owner approval of its exact identity, recorded privately.

## Next bounded action
1. **Owner decision** on committing this exact checkpoint, then a separate decision on pushing it. If this revision is read from published `main`, this step is complete.
2. **Owner decision** on the prepared E5 qualification assignment (E5-P01 to E5-P08), starting with independent acquisition of clean reference content.
3. The separate E4 runtime test. Stage 2 (content resolution and distribution providers) is not authorized.

Blueprint Stage 4A remains a possible separate task, not authorized.

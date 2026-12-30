# Authoritative Scene Package Design Pointer

Status: **OPERATING BASELINE REVISION 3** (operative when the Owner-authorized checkpoint containing it is published)

Repository: `chadchan3d/sfm-package-builder`  
Accepted public branch: `main`  
Original accepted transfer baseline commit: `8503b0c3dc5e429424acb42f7b706809dd1de75f`

G9 amendment parent commit: `b3cd5d99aba7eb788746b7df8288d639c3f9dfb9`

Revision 3 parent baseline commit: `866007725940c75b981670495612bb0eb619a68f`

E5-A r2 amendment parent commit: `bd657f53b64c6dc2f339621d626e08bee8e3ef6a`

## Governing design authority

1. `docs/scene-package/SCENE_PACKAGE_INTEGRATION_BLUEPRINT_REVISION_2.md`
   - frozen base Blueprint;
   - SHA-256 recorded by Freeze Errata: `64DD9981B0C4A8B59D3B11DEB0C708FF7B59B8E933D28517B96214E50976015C`;
   - Git blob at accepted baseline: `3eb85679510c4e5ec333bbceb6eedccc3fc7a21b`.
2. `docs/scene-package/REVISION_2_FREEZE_ERRATA_AND_AUTHORITY_RECORD.md`
   - bounded authoritative errata;
   - SHA-256 recorded by project authority: `4C43CC7DDE185B52C506F0CE6BDC7060113D22BEA582DD2FA93294CDE3BF0099`;
   - Git blob at accepted baseline: `085499b2c3e88e95d82023732ee8b5859ea095b1`.
3. `docs/scene-package/decisions/MODERN_PRIOR_ART_ARCHITECTURE_DECISION.md`
   - later bounded architecture-authority decision;
   - Git blob at accepted baseline: `d0e6704e25a64d219dc7363be38ffbc180a7ff8c`.
4. `docs/scene-package/decisions/G9_PROCESS_ISOLATED_DMX_WORKER_DECISION.md`
   - later bounded architecture-authority decision: one disposable, process-isolated DMX worker;
   - it expressly supersedes, **for the DMX worker only**, the Revision 2 provisions listed in its §2: §5.3 `Parsing/` row, §5.4 paragraphs 1 and 3, Stage 1 *Done*, Q28, Q39, and the §12 removed-systems entry for analysis hosting;
   - it records readings of §5.1, §8.1, §5.4's Revision 1 limits sentence, Errata C6 (satisfied) and C13 (in force);
   - Git blob at adoption: `a62d6948fd7a64742a215d602cfdbd408866553f`.
   - **Implementing specification:** `docs/scene-package/E6_DMX_WORKER_HOSTING_CONTRACT.md` (Git blob at adoption: `793a1f1beffb073c0f5b16b8f92909d74def099f`). It is subordinate to the G9 decision and supersedes no Blueprint or Errata provision itself.
     - Amended 2026-12-29 (controlled failure): Git blob `8c340b7af8339f256d85931184817f619fa89273`, SHA-256 `B13AC565FD167AB61BEFE5E3FB6E2F4F810ECA64B633FCD4A3B5CA521F99ADA2`.
5. `docs/scene-package/decisions/E5_A_R2_DISTRIBUTION_AWARE_STOCK_PROVIDER_AMENDMENT.md`
   - later bounded architecture-authority decision: how stock SFM content is identified, verified and grouped;
   - it expressly replaces Blueprint §4.5, the Blueprint §9 and Errata §5 entries for E5, the Blueprint §10 Stage 2 entry and the §11 Q18 row, and the Errata §4.3 decision-group identity bullet;
   - it expressly supplements or clarifies Blueprint §§4.4, 5.4, 5.5, 6.2, 8.1 and 8.5 (VPK access), §12 and F16 (catalogue exclusion), Errata C7, and Supported Profile §§4 and 6.4. The profile's thresholds are unchanged;
   - Git blob at adoption: `d5b85619382be12995f549b706f31769ea47584c`;
   - it does not authorize Stage 2 implementation.

## Subordinate implementation profile

`docs/scene-package/SUPPORTED_PROFILE.md` is the adopted first-slice supported profile.
- Git blob `1e49bb59ec97f21a0f50b595110e558e9dace9cd`, SHA-256 `4986EE6CB86FEC93CF9F793BE9A080529293214AB5CFC67869FB8984C8F5A9A6`.
- It is subordinate to every item above. It is not an architecture decision and supersedes nothing.
- It is the public representation of adopted private profile r3 (`EV-SP-FSP-003`).

**Bounded location correction.** Blueprint Revision 2 §10 (Stage 0) names `docs/scene/SUPPORTED_PROFILE.md`. That location, and only that location, is superseded by `docs/scene-package/SUPPORTED_PROFILE.md`. This correction does not alter the supported profile, governing hierarchy, technical design, milestone requirements, qualification criteria or other document locations. The frozen Blueprint is unchanged.

## Precedence

Explicit later bounded architecture decisions govern only clauses they expressly supersede; Freeze Errata governs its stated corrections; Revision 2 governs all unaffected design.

The Modern Prior-Art decision, the G9 decision and the E5-A r2 amendment govern different clauses (evidence order and scope; DMX worker hosting; stock-provider identity). None modifies another. The E6 hosting specification governs implementation of the G9 worker within the G9 decision; where they differ, the G9 decision governs.

`docs/scene-package/CURRENT_STATUS.md` is a sanitized public checkpoint, not a substitute for the live implementation Ledger.

## Change control

This pointer is a defining operating contract. A change to accepted authority identity, precedence, or governing documents follows the material-change procedure in `CLAUDE.md` §5:
1. a formal coordinated proposal by the Designer Coordinator;
2. Astra technical authorship, adjudication or review;
3. at least one independent adversarial review, normally by NEON, by a reviewer distinct from the author, the Blueprint Architect, the Designer Coordinator and the coding agent;
4. Designer Coordinator reconciliation;
5. explicit Owner approval before adoption or commit.

## Amendment record

- **2026-10-18 — G9 adoption.** Item 4 and the precedence sentences on G9 were added.
  - Change control satisfied: Designer proposal; Astra review (READY WITH CONDITIONS); independent Claude Opus adversarial review (READY WITH CONDITIONS); Designer reconciliation; explicit Owner approval.
  - Private record: `EV-SP-G9-TRANSFER-001`.
  - Items 1–3 are unchanged.
  - `docs/governance/OPERATING_BASELINE_MANIFEST.md` pins this pointer's pre-amendment SHA-256 (`C199E6E6…80C7`) and is unchanged. Under the manifest's own rule, the amended identity of this file is recorded explicitly in `docs/governance/IMPLEMENTATION_LEDGER.md`.
- **2026-12-29 — Operating Baseline Revision 3.** One coordinated transition checkpoint. Private record: `EV-GOV-REV3-001`.
  - **Changes to this file:** the amended E6 identity, the subordinate supported profile, the bounded location correction, the change-control procedure and the parent baseline. Items 1–3 and the G9 decision are unchanged.
  - **E6 controlled-failure amendment.** It completed the change control then in force: Designer proposal, Astra review, independent Claude Opus review (READY) and Owner approval. It needed no exception.
  - **Revision 3 governance.** Astra authored the proposal. NEON reviewed it independently (READY WITH EXACT CORRECTIONS). The Designer Coordinator accepted the corrections, and the Owner adopted the result.
  - **One-time Owner exception.** Revision 2 required independent Claude Opus review of this governance change. **That requirement was not fulfilled.** The Owner granted an explicit one-time exception to it.
    - It applies only to Operating Baseline Revision 3 and its single coordinated transition checkpoint, including the profile-location correction and the incorporation of the E6 identity into this pointer.
    - It establishes no continuing waiver authority. It removes no design, safety, evidence, sanitation or publication protection.
  - The previous identity of this file is SHA-256 `285970A695E0F1036641ED4B8546A80BFDB7F705BE631751AA8D1C9374479281`. The Revision 3 manifest pins the current one.
- **2026-12-30 — E5-A r2 adoption.** Item 5, its parent commit and its mention in the precedence section were added. Private record: `EV-SP-E5-ARCH-ADJ-002`.
  - Change control: Astra authorship; independent NEON review (M1–M6 resolved, READY FOR OWNER ADOPTION), covering the Designer Coordinator's refinements; explicit Owner adoption. No exception was needed.
  - Items 1–4 are unchanged. The frozen Blueprint, the Freeze Errata and the supported profile are not edited.
  - `docs/governance/OPERATING_BASELINE_MANIFEST.md` pins this pointer's previous SHA-256 (`29DF68EC…8667`) and is unchanged. Under the manifest's own rule, the amended identity of this file is recorded explicitly in `docs/governance/IMPLEMENTATION_LEDGER.md`.

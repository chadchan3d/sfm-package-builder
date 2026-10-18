# Authoritative Scene Package Design Pointer

Status: **OPERATING BASELINE REVISION 2** (pointer amended for G9 adoption, 2026-10-18)

Repository: `chadchan3d/sfm-package-builder`  
Accepted public branch: `main`  
Accepted public baseline commit for this transfer revision: `8503b0c3dc5e429424acb42f7b706809dd1de75f`

G9 amendment parent commit: `b3cd5d99aba7eb788746b7df8288d639c3f9dfb9`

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

## Precedence

Explicit later bounded architecture decisions govern only clauses they expressly supersede; Freeze Errata governs its stated corrections; Revision 2 governs all unaffected design.

The Modern Prior-Art decision and the G9 decision govern different clauses (evidence order and scope; DMX worker hosting). Neither modifies the other. The E6 hosting specification governs implementation of the G9 worker within the G9 decision; where they differ, the G9 decision governs.

`docs/scene-package/CURRENT_STATUS.md` is a sanitized public checkpoint, not a substitute for the live implementation Ledger.

## Change control

This pointer is a defining operating contract. A change to accepted authority identity, precedence, or governing documents requires Designer proposal, Astra review, independent Claude Opus adversarial review, and explicit Owner approval before adoption/commit.

## Amendment record

- **2026-10-18 — G9 adoption.** Item 4 and the precedence sentences on G9 were added.
  - Change control satisfied: Designer proposal; Astra review (READY WITH CONDITIONS); independent Claude Opus adversarial review (READY WITH CONDITIONS); Designer reconciliation; explicit Owner approval.
  - Private record: `EV-SP-G9-TRANSFER-001`.
  - Items 1–3 are unchanged.
  - `docs/governance/OPERATING_BASELINE_MANIFEST.md` pins this pointer's pre-amendment SHA-256 (`C199E6E6…80C7`) and is unchanged. Under the manifest's own rule, the amended identity of this file is recorded explicitly in `docs/governance/IMPLEMENTATION_LEDGER.md`.

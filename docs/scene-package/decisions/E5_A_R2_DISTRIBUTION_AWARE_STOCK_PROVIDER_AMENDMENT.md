# Scene Package E5-A r2 — Distribution-Aware Stock Provider Baseline Amendment

Date: 2026-12-30
Status: **Adopted bounded architecture-authority decision.** Authored by Astra, independently confirmed by NEON and formally adopted by the Owner. It becomes governing through the documentation checkpoint that publishes this file together with the updated `docs/governance/AUTHORITY_POINTER.md`. Sanitized for the public repository.

## Adoption record (not part of the amendment text)

| Step | Record | Outcome |
|---|---|---|
| Contradiction found | Stage 2 prerequisite qualification. The examined SFM distribution ships no VPK archives, so the VPK-only stock baseline could never match. | `DESIGN REVIEW REQUIRED` |
| Technical authorship | Astra, `EV-SP-E5-ARCH-ADJ-002` | Revised proposal r2, replacing the original E5-A wording in full |
| Independent adversarial review | NEON, bounded confirmation of its findings M1–M6 and the Designer Coordinator's refinements | **READY FOR OWNER ADOPTION**; M1–M6 resolved |
| Owner | Explicit adoption, 2026-12-30 | **Adopted** |

Adoption does not authorize Stage 2 implementation. That also needs closure of the E5 prerequisites (E5-P01 to E5-P08), separate closure of the applicable E4 qualification, and explicit Owner authorization.

## How to read the adopted text

- Everything below the line is Astra's text, copied exactly: its sections 1, 2 and 4. One line, `**NOT ADOPTED**`, was removed from section 1 because the Owner has since adopted the amendment.
- The words "proposed" and "recommended" remain from the reviewed text. They describe its status before adoption and do not weaken any requirement.
- Section 3 (disposition of review findings) and section 5 (closing judgment) are not normative. They are retained privately with the full original and the review.
- The frozen Blueprint, the Freeze Errata and the supported profile are not edited. Where this amendment expressly replaces or supplements their text, this amendment governs.

<!-- BEGIN ADOPTED TEXT -->

---

# 1. Complete Proposed Amendment — E5-A r2

## A. Purpose and authority

This amendment corrects Blueprint Revision 2's assumption that stock SFM content is identifiable exclusively through VPK provider identities.

The examined SFM distribution supplies stock content as loose files. The architecture shall therefore support independently established identities for loose and container-based distribution content.

This amendment narrowly supersedes the conflicting provisions identified below. It does not create Blueprint Revision 3, change the supported dependency scope, relax exact-identity requirements or authorize implementation.

## B. Blueprint §4.5 — Stock and Third-Party Policy

**Replace §4.5 in its entirety with the following:**

### 4.5.1 Trusted distribution baseline

Establish a versioned stock-provider baseline appropriate to the qualified SFM distribution, supporting loose files, VPK containers or a qualified combination.

Baseline applicability shall identify:

- Application and distribution identity.
- Build and applicable distribution revision.
- Language, relevant platform and content-profile assumptions.
- Required distribution components and their associated depot/manifest identities.
- Qualified provider selectors.
- Baseline format, generation method, provenance and artifact identity.

A trusted baseline requires independently established SHA-256 reference identities.

Either of the following acquisition routes is permitted:

1. Independently authenticated distribution evidence supplying authoritative SHA-256 content identities.
2. A controlled, independently acquired, clean and entitled distribution supplying the reference bytes from which SHA-256 identities are generated.

Distribution manifests containing only SHA-1 identities may establish or corroborate distribution membership. They do not independently satisfy the trusted SHA-256 requirement.

Locally cached unauthenticated manifests, installation records, filenames, directory names, archive names and provider-internal checksum consistency are insufficient to establish stock provenance.

### 4.5.2 Clean reference acquisition

Where reference bytes must be acquired, obtain the applicable distribution through an authorized distribution channel into an empty, isolated destination.

Establish and record that acquisition does not derive its trusted reference bytes from the existing working installation, untrusted local depot caches, library-copy reuse, uncontrolled delta reuse, Workshop content, custom mounts or synchronized user modifications.

Capture the reference identities before launching SFM or otherwise permitting application-generated modifications.

Record the acquisition method, isolation controls, distribution/build, component/depot/manifest identities, language, generation tooling and resulting baseline digest.

A separate physical computer is not mandatory. Demonstrated acquisition independence is mandatory.

An ordinary installation verification, user declaration of cleanliness or rehashing of the user's existing installation cannot manufacture trusted reference provenance.

### 4.5.3 Provider qualification and exact matching

Resolve every virtual request through the central ordered resolver under §4.4 before applying stock classification.

For loose content, baseline eligibility requires:

1. The winning provider is associated with the confirmed SFM installation using its qualified canonical installation-relative content-root selector.
2. The resolved physical file remains contained within that qualified root.
3. The normalized member path matches an applicable baseline entry.
4. Its observed byte length and SHA-256 match the trusted reference.

Use the qualified path-comparison and case-normalization rules. Reject unsafe paths, traversal, ambiguous normalized identities and unqualified reparse-point or junction escapes.

An unrelated external directory named `tf`, `hl2` or another stock-root name does not acquire stock provenance through its name or matching file bytes.

For VPK content, retain independent directory/chunk SHA-256 verification, qualified member resolution and required-member identity verification.

Where multiple baseline records apply, require an independently established, deterministic mapping to the applicable distribution component. Conflicting or unresolved reference identities or component assignments leave the affected member unverified. Identical duplicate records may be consolidated only where no prerequisite or entitlement distinction is lost.

**Zero-byte members:** an existing zero-byte file matches only a reference specifying length zero and the SHA-256 of the empty byte sequence. A missing file is not equivalent to an empty file. Zero length alone establishes neither corruption nor validity for the asset's semantic purpose.

Stock matching never overrides qualified E4 lookup behavior. Do not substitute a lower stock copy for a higher-priority winner.

### 4.5.4 Classification and fallback

| Observed condition | Required classification |
|---|---|
| Qualified provider, applicable reference, exact byte match | Verified stock evidence |
| Expected member with different bytes or length | Unverified; differs from baseline |
| Unlisted member inside a stock root | Unverified loose content |
| Unqualified or unrelated provider | No verified-stock classification |
| Missing, invalid, incompatible or ambiguous baseline | Unverified affected content |
| Missing, unreadable or corrupt required winner | Existing blocking rules apply |

An invalid or unavailable baseline must produce an actionable diagnostic, not silent trust or automatic substitution.

Verified stock evidence establishes eligibility for grouped prerequisite confirmation. It does not independently establish redistribution rights, entitlement, recipient availability or actual runtime success.

Unverified content is not presumed corrupt, pirated, modified intentionally or user-authored.

### 4.5.5 Dependency traversal

Continue dependency traversal through excluded stock and third-party prerequisite parents.

The analyzer and dependency walker must discover and independently resolve applicable descendants, including custom loose material or texture overrides referenced by verified stock models.

Do not substitute stock-baseline or VPK identity for parsing required dependencies.

No descendant inherits stock classification, redistribution permission or prerequisite disposition merely because its parent possesses that status.

Equal-byte deduplication preserves all applicable provider, context, rights and dependency-reason provenance.

### 4.5.6 Rights and prerequisite decisions

Verified stock prerequisites use the distribution-component grouping rules established by amended Freeze Errata §4.3 below.

Other include, redistribution and prerequisite decisions remain scoped by stable logical root and explicit permission or prerequisite scope.

Edits to bytes already covered by an unchanged permission scope do not require per-texture legal reconfirmation. Changed membership, provider replacement, affected prerequisite identity or changed scope requires re-evaluation.

Exact plan and build consent remains bound to current content and profile revisions. Permission does not validate stale analysis.

Unknown ownership requires explicit disposition. Whole-BSP inclusion retains existing embedded-payload disclosure and rights obligations.

---

## C. Blueprint §12 and F16 — Bounded distribution identity index

**Replace conflicting catalogue-exclusion wording with the following clarification:**

The exclusion of a full stock file/dependency catalogue does not prohibit a machine-generated, independently trusted distribution identity index used exclusively for stock verification.

The permitted index is restricted to qualifying stock content-root assets.

Exclude application executables, SDK tools, non-content binaries, mutable application configuration, generated caches and other files outside the supported asset-verification purpose. Their exclusion from stock verification does not remove any independent requirement to inspect configuration for resolution purposes.

The permitted logical schema is closed to:

| Record | Permitted information |
|---|---|
| Header | Format/version, application/distribution/build, language/profile applicability, component and depot/manifest mapping, reference provenance identifier, generation rules and integrity metadata |
| Loose member | Component association, canonical provider selector, canonical relative member path or approved deterministic lookup key, byte length, SHA-256 |
| Container | Component association, qualified container selector, required directory/chunk identifiers, lengths and SHA-256 identities |
| Optional corroboration | Distribution-provided SHA-1 where justified; never a substitute for SHA-256 |

Storage-specific offsets, indexes, compression and encoding metadata are permitted where necessary for bounded access. They must not introduce additional semantic content.

The index shall contain no dependency graph, parsed asset semantics, user installation inventory, personal paths, permission decisions or session observations.

Complete supported-component coverage is permitted. A mandatory installation-wide scan or hashing operation on the end user's installation is not.

Raw proprietary distribution manifests shall not be shipped as product baseline artifacts under this amendment.

### Runtime integrity and distribution

The approved runtime representation shall operate offline, without Steam authentication, a download service or a second clean installation maintained by the user.

The application shall verify baseline authenticity and integrity against an externally established trust anchor bound to the approved product build.

An acceptable initial implementation is an immutable baseline artifact whose expected SHA-256 is pinned in the approved application build, with format and applicability checks before trusted use. A replaceable adjacent checksum file is insufficient.

Baseline replacements require an independently approved identity and delivery mechanism. User working-directory content cannot update the trusted reference automatically.

A filename-free representation using deterministic path lookup keys may be selected to reduce exposed distribution metadata. Such keys must preserve provider separation, normalization semantics and collision-safe generation and lookup.

**Hashing filenames does not establish redistribution rights, confidentiality or permission to publish derived data.**

Before freezing the runtime baseline format, establish a documented, reviewable disposition permitting distribution of the proposed representation.

If the proposed representation cannot be cleared, evaluate another independently grounded, rights-compatible representation within this same contract. If none is available, retain unverified fallback behavior for affected content and return the stock-prerequisite delivery problem for explicit design review.

Do not silently accept an unverified-only product as satisfying E5.

---

## D. Blueprint §§4.4, 4.5 and 5.4 — Verification and invalidation

**Add the following requirements:**

Trusted reference data and observed working-installation data are separate trust domains.

Every new analysis shall freshly resolve required virtual requests against the applicable current provider order and context.

A previous analysis's winning provider or verified-stock disposition shall not be reused as authoritative evidence.

Physical-source identity observations may be reused within one consistent analysis generation where continued applicability is established. Persistent metadata may assist discovery and scheduling but must not independently establish a current verified-stock match.

For required loose members, obtain current SHA-256 identities from the winning bytes during analysis.

Explicit Re-check and Build/Publish revalidation shall unconditionally:

1. Re-establish applicable profile and baseline identities.
2. Resolve required requests afresh, including higher-priority provider existence.
3. Rehash required winning loose-file bytes and verify applicable container/member identities.
4. Compare current observations against the approved reference and analysis/plan identities.
5. Invalidate affected analysis, consent and prerequisite evidence on disagreement.

Revalidation must detect:

- Same-size modifications, including preserved modification timestamps.
- Newly introduced higher-priority overrides without mount configuration changes.
- Removed or replaced files.
- Changed container contents or membership.
- Changed root bindings, provider selectors and ordering.
- Changed build, component, language, manifest or reference-baseline applicability.

File length, timestamps, directory timestamps, previous winner identity and cached digests alone are not authoritative revalidation.

Deduplicate verification of identical physical sources within a consistent operation where safe. Do not duplicate hashing merely because multiple graph edges reference the same unchanged source.

Changed bytes during verification invalidate the affected observation. No inconsistent or incomplete verification may publish a trusted result.

Cache loss, corruption or interrupted refresh shall cause safe recomputation or an unverified finding, never optimistic acceptance.

---

## E. Freeze Errata C7 and §4.3 — Decision-group identity

**Replace the decision-group identity bullet and supplement C7 as follows:**

Logical-root identity, mount identity and observed content identity remain separate and unchanged.

Two decision-group forms are permitted:

| Group | Identity |
|---|---|
| Verified distribution prerequisite | Applicable distribution/build/language identity plus the independently defined required distribution component or entitlement obligation |
| Unverified/custom content | `LogicalRootId` plus explicit permission or prerequisite scope |

Verified stock evidence retains its actual logical-root, mount, member and provider observations even when consolidated into a distribution prerequisite group.

A single distribution component may span multiple logical roots. A single logical root may contain verified members belonging to different distribution components and unverified members belonging to separate permission scopes.

Stock classification is therefore member-specific, never inherited from an entire directory.

### Component and entitlement semantics

A depot is a distribution mechanism. It is not necessarily an independent user obligation.

The qualified baseline shall establish a mapping from distribution membership to the components the recipient must actually possess or install.

- Multiple depots or roots supplying one inseparable base-install requirement form one base prerequisite.
- Independently required optional content components or entitlement obligations remain separately identified.
- Multiple depots belonging to the same required optional component do not automatically create multiple decisions.
- Common entitlement or presentation does not merge genuinely independent installation or prerequisite obligations.
- Unresolved component applicability prevents verified prerequisite aggregation for affected members.

Only components actually required by the scene are reported. An installed but unused optional depot creates no prerequisite.

For mixed roots, include verified members only in their applicable verified prerequisite groups. Modified, unlisted and otherwise unverified members remain independently dispositioned under their logical-root scopes.

Physical remapping preserves logical identity only through the existing explicit reassociation rules. Reevaluate content membership, baseline evidence and affected decisions. Neither permission nor stock trust transfers automatically.

Stage 2 establishes these identity and evidence-group contracts. Stage 5 applies actual in-memory decisions. Stage 7 persists the approved authored associations.

### Supported Profile §§4 and 6.4 clarification

The existing prohibition on automatic stock classification remains operative: neither directory membership nor unattended default choices establish a confirmed prerequisite.

An evidence match proposes the applicable verified prerequisite. Confirmation remains explicit.

Count genuinely independent operator obligations, not files, logical roots, raw depots, screens or clicks.

The existing Stage 6 limits remain unchanged:

- Median: **≤3 decisions**.
- Maximum: **6 decisions**.
- Existing first-use measurement, cohort, denominator and unsuccessful-attempt reporting rules remain unchanged.

Do not merge independent obligations to manufacture compliance with those thresholds.

---

## F. Blueprint §§5.5 and 6.2 — Manifest and authored-state reconciliation

**Add the following clarification:**

For verified distribution prerequisites, the Scene recipient manifest shall retain:

- Applicable distribution/component and baseline identities.
- Required optional-component and entitlement information.
- Exact required virtual members, expected providers and relevant contexts.
- Required member sizes and SHA-256 identities.
- Applicable container identities where required.

The manifest contains the scene's required evidence, not the installation-wide baseline index.

Recipient verification shall independently establish applicable profile, required content, actual winning providers and exact member identity. A manifest declaration does not authenticate its own stock assertions or prove legal entitlement.

A correct lower-priority copy does not satisfy a required winner when another provider shadows it.

The authored `.sfmpack` recipe shall retain grouped prerequisite choices and stable authored scope, including applicable distribution-component associations and the identity binding necessary to detect changed prerequisite membership.

Exact prerequisite expectations remain bound to required member identities through the existing revision/digest-based consent contract.

Do not serialize the complete baseline index, runtime resolution graph, machine-local verification cache, current readiness or thousands of independent file-permission decisions.

Stage 7 retains ownership of final wire-schema design.

---

## G. Blueprint §§8.1 and 8.5 — VPK access safety

**Replace the applicable ValvePak access provision with:**

ValvePak may be used behind the Scene container adapter for bounded VPK access. It does not establish runtime mount precedence, stock origin, redistribution permission or baseline authenticity.

Before any dependency operation capable of allocating or reading from untrusted declared lengths, validate applicable container structure and ranges using checked arithmetic and established resource bounds.

This includes directory-tree regions, entry metadata, preload data, chunk identity and availability, offsets, lengths, aggregate sizes, normalized member paths and duplicate identities.

Validate ranges against actual backing storage before allocation or materialization. Reject unsafe or inconsistent inputs without attempting the excessive allocation.

An exception handler around an already attempted allocation is not sufficient.

If a library operation performs unbounded work before the adapter can establish these conditions, the affected operation is not qualified until contained or replaced within approved scope.

Preserve corrupt-winner refusal, no silent fallback, existing integrity checks, bounded cancellation and no unnecessary extraction of entire archives.

The absence of stock VPKs from the examined distribution does not remove third-party VPK support or the relevant E4 and Stage 2 obligations.

---

## H. Blueprint §9 and Freeze Errata §5 — E5 replacement

**Replace both E5 entries with the following governing requirement:**

> **E5 — Distribution-aware stock baseline and format census.** Establish independently trusted SHA-256 reference identities and distribution membership for the qualified SFM build, components, language and applicable provider types. Establish a bounded, integrity-protected and distributable offline baseline representation. Record actual MDL/BSP variant census, modified and unverified content behavior, stock/custom override evidence, representative verification costs and practical grouped prerequisite expectations. Preserve applicable container-provider qualification. No precomputed installation-wide dependency catalogue or mandatory end-user installation-wide hashing.

E5 establishes prerequisite evidence. Stage 2 implements and verifies the corresponding resolver and baseline contracts.

E4 remains responsible for effective runtime lookup behavior.

---

## I. Blueprint §10 — Stage 2 replacement

**Replace the existing Stage 2 entry with:**

### Stage 2 — Content Resolution and Distribution Provider Qualification

- **Objective:** deterministic typed virtual-request resolution, effective provider and member identity, independently verified stock evidence and correct prerequisite evidence grouping.
- **Files:** Scene Content/KV adapters, profile, loose and container providers, central resolver, `StockProviderBaseline`, provider/group identity contracts and focused tests.
- **Dependencies:** existing predecessor requirements, applicable E4 evidence, E5 prerequisite closure and adopted E5-A r2.
- **Tests:** retain duplicate Game keys, combined IDs, qualified tokens/includes/conditions, provider ordering, shadow traces, loose/VPK and map-context requirements. Add the Stage 2 acceptance criteria in §2.2 below.
- **Fixtures:** use independently specified synthetic or pre-extracted virtual-request lists, physical assets and expected provider/member identities. Include paired stock-model and overridden-material requests without requiring production dependency traversal.
- **Measurements:** verify full supported-index scale separately from on-demand hashing of representative file sets, including textures. Measure controlled cold and warm conditions.
- **Untouched:** Model automatic material discovery, package writer, Scene persistence/UI and production dependency extraction assigned to later stages.
- **Done:** applicable winner bytes agree with qualified SFM evidence; provider identity is independently established; modified, shadowed and unverified cases are correctly distinguished; prerequisite evidence groups are correct and practical; applicable safety and cost requirements pass.

Stage 2 does not implement full MDL/VMT traversal, whole-session decision counting, final package consent or recipient workflow qualification.

---

## J. Blueprint §11 — Q18 replacement

Preserve the existing table structure:

| ID | Automated assertion | Runtime/physical gate |
|---|---|---|
| Q18 | Trusted distribution membership and exact loose/container identity versus modified, unlisted, stale, ambiguous or self-consistent impostor content; independent paired-request classification in Stage 2; actual stock-parent/custom-descendant traversal in Stage 3. | Independently established clean distribution matches; actual winning stock and custom providers agree with qualified SFM evidence; stock parents retain applicable custom descendants through the integrated workflow. |

Q17, Q19, Q21 and all other applicable test requirements remain effective.

---

# 2. Qualification and Stage Boundaries

The following tables form part of the proposed amendment.

## 2.1 E5 prerequisite closure — before Stage 2

These establish the evidence needed to implement the approved design. They are not production implementation tests.

| ID | Required evidence | Closure condition |
|---|---|---|
| E5-P01 | Independent acquisition | Trusted reference acquisition and isolation documented; no circular dependence on the working installation. |
| E5-P02 | Reference identities | SHA-256 reference generation demonstrated against the qualified distribution, including zero-byte reference members. |
| E5-P03 | Applicability | Component/depot mapping, relevant language, build, provider selectors and ambiguous membership treatment established. |
| E5-P04 | Baseline viability | Proposed offline representation, runtime integrity mechanism, provenance and rights-compatible delivery disposition established. |
| E5-P05 | Physical evidence | Existing stock, modified and unverified observations reconciled; independently grounded positive and negative comparisons available. |
| E5-P06 | Format census | Actual MDL/BSP variants documented with evidence limitations. Production layout support remains downstream. |
| E5-P07 | Practical cost | Representative identity-index sizing and on-demand SHA-256 verification feasibility established, including textures and documented cache conditions. |
| E5-P08 | Grouping feasibility | Existing inventories demonstrate meaningful component-level aggregation and separation of mixed-root unverified content. |

The current SHA-1 sampling and model-family measurements remain supporting evidence. They do not independently close E5-P02 or the complete SHA-256 cost claim.

A documented restricted distribution slice is permissible only where explicitly accepted, materially useful and accurately represented. A toy subset cannot establish full-scale viability.

Apply Freeze Errata C1: reuse admissible evidence and obtain only the missing facts.

## 2.2 Stage 2 implementation acceptance

| ID | Acceptance criterion |
|---|---|
| S2-01 | Resolver preserves qualified provider order, typed requests, material directory order, shadow information and applicable map context. |
| S2-02 | Correct loose members match trusted provider selector, path, length and SHA-256; absent and empty files remain distinguishable. |
| S2-03 | Modified bytes, same-size/same-mtime mutations, unlisted files and unrelated same-name roots cannot acquire verified stock status. |
| S2-04 | Invalid or substituted baseline artifacts, incompatible versions, language mismatch and conflicting entries fail closed with appropriate diagnostics. |
| S2-05 | Canonical path handling rejects traversal, ambiguous equivalent names and unqualified containment escapes. |
| S2-06 | New higher-priority overrides invalidate previous stock observations despite unchanged lower files, profile timestamps and mount ordering. |
| S2-07 | Fixture-supplied stock MDL and overridden VMT requests resolve independently. No classifier contract propagates stock status to descendants or suppresses future traversal. |
| S2-08 | Loose/VPK precedence and supported provider behavior agree with applicable E4 evidence. Unreadable or corrupt winners never silently fall back. |
| S2-09 | VPK fixtures cover directory/chunk/preload access, truncation, invalid offsets, forged lengths, unsafe paths, duplicate entries and internally consistent impostors. Excessive allocations are prevented before materialization. |
| S2-10 | Pre-extracted request lists correctly group required distribution components across multiple roots, distinguish genuinely independent optional obligations and separate unverified members within mixed roots. |
| S2-11 | Explicit re-check performs fresh resolution and required SHA-256 verification. Cached observations cannot override current evidence. |
| S2-12 | Baseline loading, bounded memory, lookup, cancellation and on-demand SHA-256 performance pass prospectively agreed requirements using representative workload sets and full supported-index scale. |
| S2-13 | E4/E5 integration establishes both correct winning providers and accurate baseline classification without treating one as proof of the other. |

### Measurement requirements

Use a realistic index scale corresponding to the qualified distribution. The submitted evidence provides a planning reference of approximately 208,000 content-root entries before eligibility exclusions.

Record separately:

- Actual supported entry count, exclusions and artifact size.
- Initial load time, retained memory and peak memory.
- Required file counts and bytes hashed.
- Representative model-family and texture workloads.
- Controlled cold and warm filesystem-cache conditions.
- Cancellation and invalidation behavior.

A representative synthetic scale fixture may supplement private real-distribution evidence but cannot establish actual stock provenance.

No new arbitrary numerical performance threshold is introduced by this amendment.

## 2.3 Downstream obligations

| Stage | Retained responsibility |
|---|---|
| **Stage 3** | Actual DMX extraction, MDL/VMT dependency traversal, supported model layouts, stock-parent/custom-descendant discovery and model/material subgraph qualification. |
| **Stage 4** | Existing exact-content staging, container-member reads, source identity, cancellation and pipeline verification obligations. |
| **Stage 5** | In-memory grouped policy decisions, explicit consent, plan and prerequisite binding, fresh build/publish verification, manifest generation and first runtime recipient slice. |
| **Stage 6** | Supported BSP layouts, map/audio closure, recipient winner and prerequisite verification, complete-session eligibility and first-use decision-burden qualification. |
| **Stage 7** | Persistence of established authored identities and choices without serializing runtime trust state. |
| **Stage 10** | Existing integrated release, deployment, notices, privacy and final distribution compliance obligations. |

The Stage 6 decision-burden thresholds remain Stage 6 acceptance requirements. Stage 2 establishes the data and grouping behavior needed to make those outcomes possible.

---

# 4. Record Identity and Precedence

| Identifier | Purpose |
|---|---|
| `EV-SP-S2-E5-ASTRA-001` | Original private evidence packet submitted for architectural adjudication. |
| `EV-SP-E5-ARCH-ADJ-001` | Recommended identity of the original Astra adjudication, retained historically. |
| `EV-SP-E5-ARCH-ADJ-002` | Recommended identity of this revised architectural adjudication. |
| `E5-A r2` | Proposed governing amendment identifier, effective only upon adoption. |

**Recommended retained filename:**  
`E5_A_R2_DISTRIBUTION_AWARE_STOCK_PROVIDER_AMENDMENT.md`

Upon adoption, E5-A r2 shall supersede only the conflicting provisions expressly identified herein.

All unaffected Blueprint requirements, Freeze Errata, existing Owner decisions, supported-profile boundaries, safety controls, thresholds, architecture ownership and release obligations remain unchanged.

<!-- END ADOPTED TEXT -->

# Authority and Roles

Status: **OPERATING BASELINE REVISION 3** (operative when the Owner-authorized checkpoint containing it is published)

| Participant | Responsibility |
|---|---|
| **Owner** | Final authority over scope, design adoption, implementation authorization, irreversible or destructive actions, commits, publication, release and deployment. |
| **Astra — Blueprint Architect** | Authors and maintains the technical Blueprint, adjudicates architectural and design findings, evaluates implementation against adopted requirements and authors bounded design corrections. |
| **ChatGPT — Designer Coordinator** | Oversees project sequencing, coordinates reviews, reconciles findings, reviews evidence and implementation correctness, prepares bounded assignments and formalizes proposals for Owner approval. |
| **NEON — Independent Adversarial Reviewer** | Independently evaluates consequential design and implementation changes, challenges unsupported assumptions and identifies architectural, operational and evidentiary defects. |
| **Claude Code — Implementation Agent** | Inspects canonical implementation state, executes Owner-authorized bounded assignments, conducts approved tests and qualification procedures, and maintains verified implementation evidence and the Ledger. |

Astra's architectural responsibility does not confer independent adoption authority. Frozen or adopted design text may be changed only through applicable change control (`CLAUDE.md` §5).

ChatGPT coordinates rather than supersedes Astra's architectural responsibility.

Claude Code does not independently expand scope, establish governing architecture or authorize publication.

**Specialist consultation:** Claude Opus and other outside specialists may be commissioned for specific reviews suited to their capabilities. Such assignments confer no standing governance, administrative, oversight, mandatory-review or adoption authority.

**Role labels in earlier documents:** `Designer` in the carried-forward Revision 2 contracts (`LEDGER_CONTRACT.md` and `TRANSFER_BASELINE.md`) means the Designer Coordinator. It does not mean Blueprint authorship. Historical records keep their original role titles and reviewer names.

## Source and state authority

- Public GitHub repository: authoritative released/public source baseline.
- Blueprint + explicit authoritative errata/decisions: design authority.
- Actual canonical checkout: implementation source truth.
- Ledger: verified current implementation/test state.
- Private historical workspaces/evidence: provenance/reference only unless explicitly reconciled.

The exact approved revisions are pinned by `AUTHORITY_POINTER.md` and `OPERATING_BASELINE_MANIFEST.md`.

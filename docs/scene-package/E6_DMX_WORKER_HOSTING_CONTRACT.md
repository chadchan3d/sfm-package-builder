# E6 DMX Worker Hosting Contract

Date: 2026-10-18
Status: **Approved implementing specification** for the G9 decision (`decisions/G9_PROCESS_ISOLATED_DMX_WORKER_DECISION.md`). Public, sanitized.

**Source:** derived from the Owner-approved private E6 Hosting Contract r3 (`EV-SP-E6-HC-003`, SHA-256 `894B9353A9AEF7CA54D7B19B08531AF725A0B3E839CD02F9510DC0216C26FDB7`), with:
- the Owner's two final corrections;
- the G9 safeguards accepted after Astra and independent Claude Opus review.

**Authority:**
- The G9 decision governs this specification. Revision 2 and the Freeze Errata govern everything G9 does not expressly supersede.
- This specification describes **required behavior of software that does not yet exist**. Nothing here is implemented or qualified yet.
- Freeze Errata C13 applies: Stage 1 builds hosting/protocol scaffolding only. Production decoding and extraction belong to Stage 3 (§10).

**Amendment record:**
- **2026-12-29 — controlled-failure amendment.** It changes §5.6 (early pipe closure), §7.2 (incomplete output), §8.1 (classification order) and adds §7.6 (controlled failure).
  - Astra supplied the exact wording. Independent Claude Opus review: READY. The Owner approved it.
  - G9, the limits in §3 and the approved memory-exhaustion message are unchanged.
  - The pre-amendment Git blob is `793a1f1beffb073c0f5b16b8f92909d74def099f`.
  - Private record: `EV-GOV-REV3-001`.

## 1. Scope and roles

**Worker.** One bundled worker executable, one disposable process per analysis.
- It hosts only:
  - KeyValues2 decoding of the selected SFM session DMX;
  - its complete deferred traversal;
  - context-preserving SFM session reference extraction.
- It is built for the Windows GUI subsystem: a console-subsystem process receives a console host even when started without a window.
- Third-party parser types never cross the process boundary.
- The worker is not a security sandbox. Isolation contains resources, cancellation and crashes.

**Host.** The Scene application layer owns:
- admission and the immutable DMX identity;
- worker launch, limits, deadline, cancellation and termination;
- protocol reading and complete result validation;
- the accepted analysis snapshot;
- all user-visible state.

**Main process.** It **never loads the parser assembly**, by any path, including fallback. KeyValues2 and its generator are referenced only by the worker project (G9 §2).

**Unchanged.** Content resolution, providers, MDL/VMT/BSP/VPK readers, closure, policy, planning, staging, ZIP and recipient verification remain in-process as in Revision 2.

**Cancellation** is host-initiated termination. There is no cooperative cancellation protocol inside the worker.

**Threading.** All host work runs off the UI thread: admission, hashing, transfer, waiting, reading, validation and handoff.

## 2. Supported profile

| Item | Value |
|---|---|
| OS / architecture | Windows 10 22H2 or Windows 11, x64 (self-contained `win-x64`) |
| Minimum RAM | **No fixed requirement** (Owner decision). There is no admission check against installed or free memory. |
| DMX encoding / format | `binary` version 5 / `sfm_session` version 20 only. The host validates the exact header; the parser library does not validate the format version. |
| Input size | ≤ 256 MiB |
| Element / attribute counts | **No admission ceiling.** Structural counts are recorded and validated, not capped. |

## 3. Operative limits

| ID | Limit | Value | Enforced by |
|---|---|---|---|
| L1 | Input size | **≤ 268,435,456 bytes (256 MiB)**; larger files are rejected before launch | Host |
| L2 | Worker committed memory | **10,737,418,240 bytes (10 GiB)**, hard | Windows Job Object per-process and job memory limits |
| L2a | Managed heap | Runtime default, which is 75% of L2 (about 7.5 GiB); not overridden. Overriding it requires separate qualification. | .NET runtime |
| L3 | Working set | No limit; recorded only | — |
| L4 | Cumulative allocation | No limit; recorded only | — |
| L8 | Complete analysis deadline | **65 seconds**, starting when analysis begins, before any file access. It runs through final result validation, whether accepted or rejected. | Host timer; on expiry, cancel all host work and terminate the job |
| L9 | Cancel request → termination issued | ≤ 250 ms, in every phase | Host |
| L10 | Termination issued → confirmed (job has zero active processes) | ≤ 2 s | Host |
| L11 | Worker output stream | ≤ 268,435,456 bytes in total, all frames included | Host incremental reader |
| L12 | Worker diagnostic stream (stderr) | Drained continuously; first 64 KiB retained, the rest discarded | Host |
| L13 | Concurrent workers | 1 per Package Builder instance | Host |

**Count caps.** Earlier candidate caps on elements (1,000,000), attributes (6,000,000), traversal passes (16), result records (250,000) and string length (4,096) were **removed**. They would have rejected successfully parsed production scenes, or they were derived from a small corpus rather than an approved boundary. Resource containment rests on L2 and L8. Communication is bounded by L11 and by structural validation.

## 4. Evidence basis for the limits (measured; scoped)

**Large-DMX qualification (`EV-SP-LQ-01`):**
- **Subject:** three private Owner production sessions, identified only as L1–L3.
- **Tooling:** the frozen Step 5B parser probe (not the production worker), one run per session.
- **Containment:** a Windows Job Object with a 12 GiB / 70-second qualification envelope, timed from before any file access.

| Session | Size | Total time | Peak committed memory | Elements / attributes | Result |
|---|---|---|---|---|---|
| L1 | 93.4 MB | 14.43 s | 1.687 GiB | 859,399 / 4,534,501 | PASS |
| L2 | 131.3 MB | 21.80 s | 2.564 GiB | 1,354,006 / 7,119,526 | PASS |
| L3 | 215.4 MB | 39.18 s | 4.746 GiB | 2,450,987 / 12,925,661 | PASS |

**Headroom at L3:**
- 2.11× under 10 GiB;
- 1.66× under 65 s;
- about 1.58× under the default managed-heap ceiling.

**Containment mechanisms demonstrated in the same qualification:**
- the OS job memory-limit event fired and stopped the process;
- the runtime's 75% managed-heap ceiling was observed;
- deadline termination was confirmed in 43.4 ms, at about 368 MB commit;
- no process outlived any run.

**Not established:**
- the production worker;
- the exact 10 GiB / 65 s envelope as a run;
- inputs between about 205 MiB and 256 MiB (extrapolation only);
- lower-RAM or slower machines (one evidence workstation was measured);
- repeat variance;
- termination at multi-GiB commit.

**Step 5B (`EV-SP-5B-01`, 13 sessions):**
- pinned KeyValues2 1.0.0 decoded every session with zero errors and unchanged input bytes;
- deferred access can mutate the element collection during enumeration;
- 52 malformed cases were contained, but 14 were silently accepted, including an unvalidated format version and damaged class names;
- the library has no cancellation API and no resource limits.

## 5. Worker lifecycle

### 5.1 Analysis start and admission (host, background thread)

1. **The L8 clock starts here, before any file access.**
2. **Open the source once**, as **one protected handle**: read access, read-only sharing (no writers, no delete or rename). Hold it until input transfer completes. If the file cannot be opened this way (for example, another program has it open for writing), the outcome is *Input unavailable* (§8).
3. **On that same handle:** confirm it is a regular file, read its size, and check L1. Then read and validate the header line against §2. A failure means no launch.
4. Transfer then streams from offset 0 **through the same handle** (§5.3). Preflight and decoded bytes therefore cannot diverge.

### 5.2 Launch

- **Job Object:** create it with:
  - the L2 process and job memory limits;
  - active-process limit 1;
  - kill-on-job-close;
  - die-on-unhandled-exception;
  - UI restrictions;
  - a completion port for limit and exit events.
- **Process creation:** create the worker suspended, with no window. Assign it to the job before any worker code runs.
- **Priority:** below normal.
- **Command line:** carries only a protocol-version token. No file path, user data, network configuration or secrets.
- **Before resuming:** start all three stream pumps (§5.3), so no pipe can fill unread.

### 5.3 Concurrent pumps (asynchronous, cancellable, never on the UI thread)

**Input pump.**
- Writes the input header (§7.1), then the file bytes in fixed chunks from the protected handle.
- Hashes exactly the bytes it sends, in one pass. That SHA-256 and the length are the **immutable DMX identity**.
- After the last DMX byte, checks that the streamed length equals the admitted size.
- Then writes the 32-byte SHA-256 **trailer**, and **only then closes stdin**. stdin is never closed before the trailer is written.
- No full-file host buffer is required.

**Output pump.**
- Reads stdout incrementally into the bounded frame reader (§7.2, §7.4).
- Enforces L11 on every read.

**Diagnostic pump.**
- Drains stderr continuously while the worker lives.
- Retains L12 and discards the rest.

### 5.4 Analysis (worker)

1. Read the input header, then exactly the declared byte count, into memory, hashing as it reads.
2. Reject on:
   - a short read;
   - extra bytes;
   - a trailer mismatch;
   - a header line outside §2 in the received bytes.
3. Decode with `Datamodel.Load(memoryStream, DeferredMode.Automatic)`, keeping the stream alive. Traverse completely (§6) and extract (§6.2).
4. Write frames (§7.2) and exit 0.
5. Only protocol frames go to stdout. All library and runtime text goes to stderr.

### 5.5 Completion (host)

Acceptance requires all of the following:
- all three pumps have finished;
- the job reports zero active processes;
- the result is completely validated (§7.3), within L8;
- the analysis revision is still current.

Only then is the accepted snapshot handed to Scene analysis (§7.5).

### 5.6 Termination paths

These all trigger termination:
- cancel in any phase (admission, transfer, decode, traversal, result read, validation, handoff);
- deadline;
- job limit event;
- protocol or validation failure;
- host shutdown;
- a new analysis request.

Each of them leads to the same steps:
1. cancel the pumps;
2. terminate the job and confirm zero active processes within L10;
3. close the source handle;
4. discard all partial output and staging;
5. classify the outcome (§8).

If cancellation happens before launch, the host simply stops reading the file.

**Early pipe closure.** If no failure cause is recorded, a broken stdin pipe or incomplete stdout stream does not immediately trigger termination. The host first waits for the worker's own exit, for a short bounded interval fixed in the Stage 1 protocol specification and within L8. Necessary stream draining and monitoring continue during this interval.

Cancellation, deadline, job-limit events and independently established failures interrupt the wait and invoke the applicable termination path immediately.

If the worker has not exited when the interval ends, the host records an internal failure, terminates the job and applies §8.1. This interval does not extend L8, L9 or L10.

**Unconfirmed termination** (beyond L10): report it, keep the job handle, and block new analyses until termination is confirmed.

**No reuse:** there is no pool, warm worker or persistent process.

## 6. Traversal, extraction and integrity (worker)

### 6.1 Complete traversal

1. **Snapshot traversal with a progress rule.**
   - Repeatedly pass over the elements not yet visited, until a pass finds none.
   - Every pass must add at least one newly visited element.
   - Deferred access can add elements during enumeration, so this rule is required.
2. **Force-access** every attribute of every non-stub element. Count stubs; never dereference them.
3. **Any exception** at load or at any attribute access fails the analysis.
4. **Damaged names fail the analysis:** a class or attribute name that is empty or contains U+FFFD or C0 control characters.
5. **Structural counts are recorded and validated, not capped:**
   - elements, stubs, attributes, array items and references;
   - traversal passes;
   - reachability.
6. **Residual limitation:** corruption that still decodes validly cannot be detected, because the format carries no integrity data.

### 6.2 Context preservation and unsupported findings (G9 §3.1)

The worker **reports facts**. Relevance and dependency decisions stay with host Scene policy.

**Occurrences.** Every extracted occurrence carries:
- its class, attribute and value type;
- its value;
- the **context** needed to evaluate shot/bin relevance, reachability, map binding and resource identity.

**Contexts.** At minimum, each context identifies:
- the owning clip or editable container, by reportable identity;
- its lane: active-timeline shot, active clip outside a shot, bin, other root-reachable content, or unreachable;
- the **map binding** in effect, including SFM map inheritance (for example, a shot with an empty map name).

An occurrence reachable through several contexts carries all of them. Every occurrence has at least one context; unknown context is reported as unknown. **Uncertain relevance is never treated as optional.**

**No concealment.**
- No pattern or wildcard rule may omit an occurrence. Omission requires an exact, evidenced non-resource rule (class and attribute).
- Previously unknown string-bearing slots are reported as unclassified, never dropped.
- Authoring and provenance occurrences are reported too. The host needs them for the source-DMX privacy warning.

**Structured findings.** Conditions that affect completeness are reported as typed **findings**, never only as diagnostic text, which may be truncated. These include at least:
- stubs;
- binary-valued attributes outside a qualified slot (Blueprint §4.2);
- damaged values in resource-bearing or unclassified slots;
- unsupported conditions.

**Ruleset identity.** The result names the extraction ruleset version (Blueprint §5.5).

**Compact representation.** The representation stays compact and bounded. The worker does not transfer the parser object graph, and does not enumerate redundant context paths unnecessarily.

The concrete encoding of contexts and findings is fixed in the Stage 1 protocol contract (schema version 1) within these rules.

## 7. Protocol

### 7.1 Host → worker (stdin)

```
magic "SPBI" (4 bytes ASCII) | protocolVersion u16 LE = 1 | reserved u16 = 0 | inputLength u64 LE | exactly inputLength DMX bytes | inputSha256 (32 bytes, trailer) | EOF
```

The host writes the trailer **after the complete DMX byte stream and before closing stdin**. If stdin closes without a complete trailer, the protocol has failed.

The worker rejects:
- a wrong magic or version;
- a length above L1;
- a short read;
- any byte after the trailer;
- a trailer that differs from its own hash.

### 7.2 Worker → host (stdout): length-prefixed frames only

```
frame = type u8 | payloadLength u32 LE | payload
```

| Type | Payload | Rules |
|---|---|---|
| `0x01 PHASE` | 1-byte phase code (`1` input received, `2` decoded, `3` traversed) | Optional. Codes strictly increasing. No data. |
| `0x02 RESULT` | UTF-8 JSON, schema version 1 (§7.3) | Exactly one, after any `PHASE` frames |
| `0x03 END` | 32-byte SHA-256 of the `RESULT` payload, plus u64 LE occurrence-record count | Exactly one, last, followed by EOF |

The stream is a protocol failure if it contains any of:
- an unknown frame type;
- a length beyond the remaining L11 budget;
- a duplicate or out-of-order frame, or a missing required frame established independently of premature EOF;
- bytes after `END`.

A protocol failure means terminate, discard and classify under §8.1 as an internal failure unless an earlier recorded cause governs.

EOF before a complete `END`, including inside a frame or JSON token, is an **incomplete stream** when the received bytes remain a valid, possibly truncated prefix of the required stream. It is not, by itself, a §7.2 or §7.4 format failure. It is never accepted and is classified under §8.1.

Premature EOF does not excuse independently established protocol corruption or validation failure.

### 7.3 `RESULT` content and acceptance validation

`RESULT` is JSON with these properties:
- duplicate property names are rejected;
- unknown top-level members are rejected;
- top-level members appear in a **fixed order**, so validation is one forward pass.

It carries:

| Member | Content |
|---|---|
| `schemaVersion` | Schema version |
| `workerBuild` | Worker build identity |
| `ruleset` | Extraction ruleset identity |
| `input` | `length` and `sha256` |
| `document` | Encoding and version, format and version, root class and name |
| `counts` | Structural counts |
| `reachability` | Reachability counts |
| `strings` | String table, deduplicated |
| `slots` | Slot table |
| `contexts` | Context table (§6.2) |
| `occurrences` | Occurrence records, each referencing table entries and its context or contexts |
| `findings` | Structured findings (§6.2) |
| `diagnostics` | Bounded notes |

**A result is accepted only if all of the following hold.** Otherwise the analysis fails closed and nothing is shown or used.

- **Frames:** every rule in §7.2 holds. The `END` hash matches the received `RESULT` bytes, and the `END` count matches the number of occurrence records.
- **Process:** exit code 0; the job has zero active processes; the pumps completed without error.
- **Identity:** `input.length` and `input.sha256` equal the host's streaming identity.
- **Profile:** `document` equals the §2 profile.
- **Build:** `workerBuild`, `ruleset` and `schemaVersion` match the bundled worker.
- **Structural integrity:**
  - every index is in range, and every element reference is below the element count;
  - every string, slot and context entry is referenced, which is tracked with a bit per entry;
  - tables and occurrence records are in a defined strictly increasing order, so duplicates are found by comparing with the previous entry, without hash sets;
  - indices are JSON integers in the int32 range;
  - categories, lanes and finding kinds are known values;
  - every occurrence has at least one context;
  - reachability counts are consistent with the element count.
- **Revision and deadline:** the analysis revision is current, and validation completes inside L8.

Dependencies reach the UI or planning **only after** acceptance. Revision 2 plan-time revalidation is unchanged.

### 7.4 Bounded reception and decoding (host memory, part 1)

1. **Bounded reading.**
   - stdout is read through a fixed-size buffer.
   - Reading applies backpressure to the worker through the pipe, never through an unbounded queue.
   - L11 is checked on every read. The byte that would cross it terminates the job.
2. **Forward-only decoding.**
   - `RESULT` is decoded in one pass with a forward-only UTF-8 reader.
   - No document object model, per-record object graph or full-payload buffer is created.
   - The `END` hash is computed incrementally.
3. **Long strings.** A single long JSON string must not force unaccounted buffering. Either stream string bodies directly into the arena, or include the worst-case token buffer in the accounted bound.
4. **Compact staging.** Data is staged in fixed-size segments appended without whole-array copies:
   - a UTF-8 string arena with offsets;
   - integer tables for slots, contexts and occurrences;
   - reference bits.
5. **Staging on failure.** Staging is invisible to the UI and to planning. It is discarded wholesale on any failure, cancellation or deadline.
6. **Diagnostics retention.** The first 64 KiB of `diagnostics` is retained; the rest is counted. Nothing that affects completeness may be carried only in `diagnostics` (§6.2).
7. **Format failures.** Each of these is a protocol failure:
   - invalid UTF-8;
   - non-integer or out-of-range numbers;
   - unexpected nesting;
   - missing or out-of-order members;
   - ordering violations.

### 7.5 Handoff into Scene analysis (host memory, part 2; G9 §3.2)

- The accepted compact staging **becomes the immutable analysis snapshot** handed to Scene analysis.
- Results are **not** expanded into millions of independently allocated objects.
- Strings are materialized on demand. Per-occurrence objects exist only for bounded views.
- Further downstream growth is governed by Revision 2 §5.4: bounded readers and graph, and limit hits report incomplete analysis.

**End-to-end host bound.** The private r3 design target (staging ≤ 1.5 × received `RESULT` bytes + 4 MiB, about 388 MiB at the L11 ceiling) is an **unverified design assertion**. The implementation must:
- state its accounted end-to-end bound, covering temporary decoding storage, long tokens, segment overhead and the handoff snapshot;
- demonstrate that bound through HC-T8.

No scene-size, element-count, occurrence-count or string-length restriction is introduced to achieve it.

### 7.6 Controlled failure

1. Exit status 0 is reserved for completed successful output. It never establishes acceptance by itself.
2. Protocol version 1 reserves three distinct non-zero statuses: memory exhaustion, damaged or unreadable DMX, and worker input failure (§5.4 step 2, §7.1). The Stage 1 protocol specification fixes their values. They must not equal 1, 259, any host termination status, or a known documented abnormal-termination status of Windows or the .NET runtime.
3. The damaged status covers only exceptions from DMX loading or forced attribute access, damaged names, and a missing root. It does not cover memory exhaustion or failures in other worker code.
4. Memory exhaustion is signaled by a minimal best-effort path that does not depend on diagnostic serialization. If it cannot be signaled, the host does not guess the cause.
5. The host recognizes a reserved status only after confirmed worker exit, where the received bytes are a valid, possibly truncated prefix of a §7.2 stream with no complete `END`, and the host has not initiated worker termination. The damaged status also requires that the host delivered the complete input and trailer. Otherwise the status is not recognized as a controlled failure.
6. The host records its termination decision before issuing termination. A resulting exit status cannot establish a controlled worker failure. Reserved statuses reduce accidental collisions; they do not authenticate exit provenance. Independent evidence contradicting a controlled exit precludes its recognition.
7. A controlled failure may end without `RESULT` or `END`. All its output is discarded.

## 8. Outcome classification and user experience

### 8.1 Outcome classes

Final wording belongs to the Scene UX stage, except for the approved memory message.

| Condition | Class | User sees |
|---|---|---|
| Header not binary 5 / `sfm_session` 20, or not a DMX | Unsupported | "This file isn't a supported SFM session. Package Builder currently supports binary session files saved by SFM." |
| Size > 256 MiB | Too large | "This scene is larger than Package Builder currently supports (256 MB)." |
| Job memory-limit event (L2) | Memory exhausted (internal code: job limit) | **"Scene analysis stopped because it ran out of memory. Package Builder limits scene analysis to 10 GiB. Your scene file was not changed."** |
| Out-of-memory without a job limit event (managed-heap ceiling, or the system cannot supply memory) | Memory exhausted (internal code: no job event) | **Same approved message** |
| L8 deadline | Too slow | "Analysis took too long and was stopped. The scene may be too large for this computer right now." |
| Decoder exception, damaged names, missing root | Damaged or unreadable | "The scene file appears to be damaged or uses structures Package Builder can't read." |
| Crash, abnormal exit, protocol or validation failure, identity mismatch | Internal failure | "Scene analysis stopped unexpectedly. Your file was not changed." |
| Worker missing, blocked or unable to start | Installation problem | "A required Package Builder component is missing or was blocked. Reinstall Package Builder or check security software." There is **no in-process fallback**. |
| Source cannot be opened with the protected handle, or a **source-side** read fails | Input unavailable or changed | "The scene file changed or became unavailable during analysis. Save it and try again." |
| Termination not confirmed | Internal failure | "Analysis could not be stopped. Close and reopen Package Builder if this persists." |
| User cancel (any phase) | Cancelled | "Analysis cancelled." Not an error. |

**Classification order.**

1. If termination is not confirmed within L10, the unconfirmed-termination row applies whatever the original cause, and S2 applies. Later confirmation lifts the §5.6 block but does not change the outcome.
2. Otherwise, the first cause atomically recorded in a single authoritative per-analysis host record decides. Causes are source-side failure, cancellation, deadline, job memory-limit event, and independent protocol or validation failure. Expiry of the §5.6 early-closure interval records an internal failure if no earlier cause exists.
3. Record the cause before initiating consequential termination or pipe closure. Later pipe errors, truncation, events or exit statuses do not replace it. Worker exit and incomplete streams alone are not recorded causes.
4. If no cause is recorded, the host classifies after the worker has exited, the pumps have finished and queued job events have been read. In order: an observed job memory-limit event or recognized memory status is memory exhaustion; a recognized damaged status is damaged or unreadable; worker input failure, contradictory evidence, and any other exit without an accepted result are internal failures.
5. Final classification and acceptance are serialized against cause recording. Any recorded cause or observed job memory-limit event before finalization prevents acceptance, even if a complete result arrived. All §5.5 and §7.3 success requirements remain mandatory.
6. A broken stdin pipe never establishes a source failure. *Input unavailable or changed* applies only to source-side failures.

Pre-launch and *Installation problem* outcomes are unchanged.

**Every failure:**
- leaves the user's file unmodified;
- shows no partial dependency list;
- offers **Details** with the class, internal code and elapsed time.

### 8.2 Mandatory invisible experience (acceptance requirements)

- **Never visible**, including on crash: no console, terminal, PowerShell window, secondary window, taskbar entry or crash dialog.
  - The worker is GUI-subsystem with no forms.
  - It launches without a window.
  - It suppresses error-reporting and critical-error dialogs.
  - The job sets die-on-unhandled-exception.
- **Workflow:** the user selects **New Scene Package**, chooses a DMX and analyzes it in the **distinct Scene editor** (Blueprint §7).
- **No UI freeze** in any phase.
- **Cancel** is available from the moment analysis starts and takes effect within L9 + L10 in every phase.
- **Activity feedback:** an indeterminate indicator, a phase label and elapsed time. **No percentage or estimate.**
- **Bundled deployment:**
  - the worker ships in the same self-contained `win-x64` publish;
  - no separate setup, runtime or PATH change;
  - the generator assembly is excluded;
  - the main process never loads the parser.

## 9. Open items carried by this specification

| Item | Resolution point |
|---|---|
| Production-worker memory and time; worker launch and transfer overhead | HC-T2 (Stage 3) |
| Termination at multi-GiB commit | HC-T4, HC-T5 (Stage 3) |
| The end-to-end host memory bound (§7.5) | HC-T8 |
| Invisibility of the GUI-subsystem worker | HC-T9 |
| Inputs about 205–256 MiB; lower-RAM machines; repeat variance | Accepted residuals under Owner-fixed budgets. Low-RAM computers are not qualified. |
| Text `keyvalues2` encoding and other session versions | Unsupported; future scope |

## 10. Qualification obligations (HC-T1–HC-T13)

These are the existing obligations from the approved contract. They are not an additional test campaign.

**Repetition rule.** Each test runs **once** as specified. Further targeted repetitions are allowed only to diagnose an observed failure, and are recorded as diagnostic runs.

**Stage timing (C13 and G9 §4).**
- Hosting, protocol and deployment behavior can be exercised at **Stage 1**, using bounded test fixtures and a scaffolding worker.
- The **production worker** is qualified at **Stage 3**.
- Every test must pass before the worker is accepted at Stage 3.
- The Stage 1 and Stage 3 assignments state which cases each stage runs.

**Fixtures:**
- the Step A anchor session;
- the Step 5B corpus session D8;
- the private large-DMX sessions L1–L3 (not redistributable);
- the 52 Step 5B malformed cases, regenerated deterministically.

| Test | Procedure | Pass criterion |
|---|---|---|
| HC-T1 Parity | Anchor, D8, L1–L3 | Structural counts equal the qualification probe's. Occurrences and contexts match the expected set under the **adopted first-slice rules** (not the superseded `DmeMaterial|$*` pattern exclusion). Identity equals the streaming hash. |
| HC-T2 Resources | L1–L3, production worker, one successful run each | Each accepted within 65 s (from analysis start) and under 10 GiB. Records commit, working set, allocation, launch, transfer and validation times. |
| HC-T2b Test-only reduced-memory allowance | L3 once, under a test-only allowance below its measured need, with the default runtime configuration | Approved memory message. Termination confirmed ≤ L10. No hang, dialog or partial result. **Exercises the failure path only; this does not qualify low-RAM computers.** |
| HC-T3 OS memory containment | L3 once, with a test-only 1 GiB limit and the managed ceiling raised above it | Job memory-limit event. Approved memory message. Confirmed ≤ L10. No orphan. |
| HC-T4 Deadline at multi-GiB commit | L3 once, with a test-only deadline that lands in traversal | Terminated and confirmed ≤ L10. Termination duration recorded. |
| HC-T5 Cancel, one per phase | One cancellation each during: admission and header check; input transfer; decoding; traversal at multi-GiB commit; result reading and validation | Kill issued ≤ L9 (or no launch yet). Confirmed ≤ L10. Source handle released. The next analysis succeeds. |
| HC-T6 Host death | Kill the host mid-analysis | Worker gone ≤ 2 s |
| HC-T7 Malformed | The 52 cases | Each produces a valid result or a classified failure. Header mutations rejected before launch. Damaged-name cases rejected. No visible crash. |
| HC-T8 Protocol, faults and host memory | **Worker-side faults:** unhandled exception; fail-fast; EOF before END; second RESULT; unknown frame; oversize frame; wrong END hash or count; duplicate key; out-of-order member or record; out-of-range index; wrong input hash; wrong schema, build or ruleset; stdout flood; stderr flood (≥ 100 MiB). **Host-side faults:** stdin closed before the trailer; wrong trailer; source-file swap attempt between preflight and transfer. **Bound cases:** one worst-shape output at the 256 MiB ceiling; one output 1 byte over the ceiling; **one maximal single-string output.** | Each case gets its §8.1 class. No pipe deadlock. No dialog. No partial acceptance. The over-ceiling case is rejected at the crossing byte. **Host memory, measured through handoff into the analysis snapshot, stays within the implementation's accounted bound (§7.5).** |
| HC-T9 Invisibility | Automated observer during T2–T8, plus one Owner observation | Zero visible or taskbar windows, zero console hosts in the job, zero dialogs |
| HC-T10 Responsiveness | UI-thread heartbeat during L3 analysis, including admission and transfer | Maximum gap ≤ 250 ms. Indeterminate indicator only. |
| HC-T11 Admission | Oversize sparse file; text header; non-DMX; file already open for writing | Classified per §8.1; pre-launch where specified |
| HC-T12 Deployment | Clean self-contained offline publish of the actual solution (Errata C2 actual-graph check) | Exactly one worker. Parser and generator absent from the main process and its project references. Worker removed or blocked gives the install message, with no fallback. |
| HC-T13 Concurrency | A second analysis during a first | The first is confirmed terminated before the second launches. Never more than one worker. Stale result discarded. |

## 11. Stop conditions

| ID | Condition | Required response |
|---|---|---|
| S1 | HC-T2 exceeds 65 s or 10 GiB on any of L1–L3 | Stop and report the measurements for Owner review. Never raise limits or drop the scene from the target. |
| S2 | Termination not confirmed | Treat as a safety failure. |
| S3 | Any accepted partial or unvalidated result, or any modification of a user file | Treat as a safety failure. |
| S4 | Any visible window, console, console host, taskbar entry or dialog | Mandatory-requirement failure |
| S5 | The parser assembly loads in the main process | Stop |
| S6 | Work needs something this specification excludes: a cooperative cancellation protocol; a persistent or pooled worker; a second worker type; other IPC endpoints; non-DMX readers in the worker; new count ceilings | Stop for design review |
| S7 | A governing-invariant contradiction | Follow `CLAUDE.md` §4 |

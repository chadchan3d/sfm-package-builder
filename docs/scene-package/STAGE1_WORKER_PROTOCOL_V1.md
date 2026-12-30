# Scene Worker Protocol — Version 1 Specification (Stage 1)

Status: **IMPLEMENTATION CANDIDATE — pending review.** This document does not amend any governing document.

This document fixes the concrete encoding that the hosting contract (`E6_DMX_WORKER_HOSTING_CONTRACT.md`, "E6") leaves to Stage 1. If the two differ, E6 governs. Scope: a synthetic worker and host. No production session is decoded at Stage 1.

## 1. Constants

| Item | Value |
|---|---|
| Protocol version, `RESULT` schema version | 1, 1 |
| Worker command line | exactly `--spb-protocol=1` |
| Maximum input; maximum stdout, all frames included | 268,435,456 bytes each |
| Early-pipe-closure interval (E6 §5.6) | **2 seconds** |
| Accepted DMX header | `<!-- dmx encoding binary 5 format sfm_session 20 -->` followed by LF |

### 1.1 Exit statuses (E6 §7.6)

| Status | Meaning |
|---|---|
| `0` | Completed output. Never acceptance by itself. |
| `0x53504201` | Reserved: memory exhaustion |
| `0x53504202` | Reserved: damaged or unreadable DMX |
| `0x53504203` | Reserved: worker input failure |
| `0x53504210` | Not reserved: any other handled worker failure. Classified as internal failure. |
| `0x53504281` | Status the host assigns when it terminates the worker |

The reserved values are positive. They differ from 1, 259 and the host termination status, and lie outside the NTSTATUS and HRESULT failure ranges that Windows and the .NET runtime use for abnormal exits.

## 2. Streams

Input and frames are exactly as in E6 §7.1 and §7.2. A `RESULT` frame may follow zero to three `PHASE` frames.

End of file while the bytes received so far are still a valid prefix means **incomplete**. Any byte that cannot continue a valid stream means **protocol failure**, even if the stream also ends early.

The byte that crosses the output limit is read alone, after every earlier byte was checked. It is rejected as `output-limit`. A frame header that promises more than the remaining allowance is rejected at once as `frame-oversize`.

## 3. `RESULT` text form

`RESULT` is JSON in one canonical form:
- UTF-8, no byte-order mark, no whitespace between tokens;
- every member present, once, in the order given here;
- numbers are decimal integers in the int32 range, with no fraction, exponent, leading zero or `-0`;
- no `null`, `true` or `false`; `-1` means "none" where a column allows it;
- strings may use any standard JSON escape; surrogate escapes must be paired.

Other valid JSON spellings are protocol failures. This keeps validation to one forward pass without buffering.

### 3.1 Top-level members, in order

| Member | Form |
|---|---|
| `schemaVersion` | `1` |
| `workerBuild`, `ruleset` | strings; must equal the bundled worker's identities |
| `input` | `{"length":n,"sha256":"64 uppercase hex digits"}`; the hash is written without escapes |
| `document` | `{"encoding":"binary","encodingVersion":5,"format":"sfm_session","formatVersion":20,"rootClass":string,"rootName":string or -1}`; the last two are string-table indices |
| `counts` | `{"elements","stubs","attributes","arrayItems","references","passes"}`, whole-document totals |
| `reachability` | `{"reachable","unreachable"}`; the sum equals `counts.elements` |
| `strings` | array of strings, strictly ascending by UTF-8 bytes |
| `slots` | rows, §3.2 |
| `contexts` | object, §3.3 |
| `occurrences` | rows, §3.4 |
| `findings` | rows, §3.5 |
| `diagnostics` | array of strings; not evidence |

Rows are fixed-length integer arrays. A "string", "slot", "element" or similar column holds a zero-based position in that table.

### 3.2 `slots`: `[class, attribute, type, shape]`

Strictly ascending by the whole row. `type` 0 and `shape` 0 occur only together and mean that no type was established.

### 3.3 `contexts`

`contexts` holds the relational records, in this member order. No new top-level member is introduced.

| Member | Row | Strictly ascending by |
|---|---|---|
| `elements` | `[documentIndex, state, class, name, identity]` | `documentIndex` |
| `attributes` | `[element, slot, state, length]` | `element, slot` |
| `maps` | `[subject, ownDeclaration, state, declaration, rule, reason]` | whole row |
| `records` | `[lane, reachability, containerState, container, ownerState, owner, map]` | whole row |
| `sets` | non-empty, strictly ascending array of `records` positions | element by element, a prefix first |
| `relations` | `[attribute, position, kind, state, target, set]` | `attribute, position` |
| `channels` | `[element, target, targetName, targetPosition, targetState, targetAttribute, logState, log, set]` | first four columns |

**Elements.** `documentIndex` is the element's index in the decoded document and is its identity in the result. It is below `counts.elements`. Two elements with the same class, name and content remain two rows. A stub has no class or name. `identity` is optional text, for example a stub's DMX GUID.

**Attributes.** The slot's class equals the element's class. One element cannot have two rows for one attribute name. `length` is the array length of a present array, otherwise `-1`. An empty array is *present* with length 0. *Absent*, *damaged* and *indeterminate* are separate states.

**Relations.** A relation is directed from its attribute's element to `target`. `position` is the array position, or `-1` for a scalar, so repeated targets and order survive. Relation kinds describe the role; `Unknown` is an explicit uncertainty. Cycles and self-references are valid. A target is present only for *concrete* and *stub*, and must match the element's state. *Null* and *unresolved* have none.

**Channels.** A channel row ties a channel to its target, target attribute and log. *Unsupported* means the kind of target is not supported. The recorded selector and a link to an attribute row are separate facts:

| Target state | `target` | `targetName`, `targetPosition` | `targetAttribute` |
|---|---|---|---|
| concrete | a concrete element | name required, position optional | optional |
| stub | a stub | both optional | `-1` |
| null, unresolved | `-1` | both optional | `-1` |
| unsupported | `-1` or any known element | both optional | `-1` |

- A position (0 or more) always requires a name. `-1` means that no array item was named.
- A link must be to an attribute of the target with exactly that name. With a position, it must be a present array that contains the position.
- Without a link, a position is still rejected if the result itself describes that attribute as a scalar or as too short. If the array's extent is unknown, the position may be stated but not linked.

**Maps.** The subject is the clip or container whose map is being described. Its own declaration is kept apart from the binding in effect:
- *Explicit*: `declaration` equals `ownDeclaration` and has an established, non-empty string value;
- *Inherited*: `declaration` is on another element and has an established, non-empty value; `rule` names an inheritance rule the host has qualified; the subject's own declaration does not contradict it;
- *Unknown*: no declaration or rule, and a `reason` that agrees with the subject's own declaration.

**The bundled host has no qualified inheritance rule**, so it rejects every *Inherited* binding. Qualifying SFM's rule is later work.

**Contexts.** One record is one combination that actually occurs: lane, reachability, container, owner and map together. Several contexts are expressed as a set of records, never as separate lists that could be recombined. Timeline-shot, clip and bin lanes must state their container or say that it is unknown.

### 3.4 `occurrences`: `[attribute, position, state, value, set]`

Strictly ascending by `attribute, position`. Every occurrence has a non-empty context set.

| Slot type | `value` when `state` is *Value* |
|---|---|
| Int32 | the integer |
| Boolean | `0` or `1` |
| Any other non-element type | string position holding canonical text |
| Binary | never carried; `state` is *NotCarried* |

For every other state `value` is `-1`. Element references are relations, not occurrences.

### 3.5 `findings`: `[kind, subject, index, detail, set]`

Strictly ascending by the whole row. `index` is a position in the table named by `subject`. The finding must agree with that row: a *stub* finding names a stub, for example. *Unsupported* requires a `detail`. A finding about the whole document has `index` and `set` of `-1` and must be *Unsupported*. Findings never depend on diagnostics, which may be truncated.

### 3.6 Enumerations

| Name | Values |
|---|---|
| Element state | 1 concrete, 2 stub |
| Value type | 0 unknown, 1 element, 2 int32, 3 single, 4 boolean, 5 string, 6 binary, 7 time, 8 color, 9 vector2, 10 vector3, 11 angle, 12 vector4, 13 quaternion, 14 matrix |
| Shape | 0 unknown, 1 scalar, 2 array |
| Attribute state | 1 present, 2 absent, 3 damaged, 4 indeterminate |
| Value state | 1 value, 2 damaged, 3 indeterminate, 4 not carried |
| Relation kind | 0 unknown, 1 reference, 2 material ownership, 3 channel target, 4 channel log, 5 log layer |
| Reference state | 1 concrete, 2 stub, 3 null, 4 unresolved, 5 unsupported (channel targets only) |
| Lane | 1 active-timeline shot, 2 active clip outside a shot, 3 bin, 4 other reachable, 5 unreachable, 6 unknown |
| Reachability | 1 reachable, 2 unreachable, 3 unknown |
| Association state (container, owner) | 1 known, 2 none, 3 unknown |
| Map state | 1 explicit, 2 inherited, 3 unknown |
| Map reason | 0 none, 1 empty declaration, 2 missing declaration, 3 indeterminate declaration, 4 ambiguous |
| Finding kind | 1 stub, 2 unqualified binary, 3 damaged value, 4 unclassified string, 5 unsupported, 6 indeterminate |
| Finding subject | 0 document, 1 element, 2 attribute, 3 occurrence, 4 relation, 5 channel, 6 map binding |

## 4. Validation

The host validates while reading and hashes the payload in the same pass. Checks that need a complete table run on staged data, never on a second read of the text. In addition to the rules above:
- every string, slot, element, map, context record and set must be referenced, tracked with one bit per entry. Attributes are exempt, because an absent or empty attribute is itself a fact;
- stub, attribute, relation and array-length figures cannot exceed `counts`;
- `END` must match the payload hash and occurrence count.

**Input identity.** `input` must equal what the host sent. The length is known before launch and is compared digit by digit. The hash is known only when the last byte has been sent, so reported digits are kept and compared as soon as both sides exist, in either order. A wrong digit is a protocol failure (`input-identity`) even if the output ends there and even if the worker exits with a reserved status. A number or hash that is only cut short is *incomplete*. If the input was never sent completely, the host has no hash to compare with, and the worker's exit decides (E6 §8.1).

One failure rejects the whole result. No partial data reaches a consumer.

## 5. Host memory bound (E6 §7.5)

**Claim: one analysis never makes the host process grow by more than 553,648,128 bytes (528 MiB)**, for every output that L11 allows, valid or not. The interval runs from before the first output byte until after the snapshot is handed over. Growth means private committed bytes, so it includes the garbage collector, thread stacks and the runtime.

**Where the number comes from.** With `R` = received `RESULT` payload bytes, storage never exceeds

**S(R) = 2R + ⌈R/32⌉ + 8 MiB**, and S(268,435,456) = 553,648,128.

- An integer takes at least 2 bytes on the wire and is stored as 4.
- A set adds a 4-byte offset to at least 4 wire bytes, a string to at least 3.
- Reference bits add at most one bit per 4 wire bytes.
- The 8 MiB covers partly filled segments (12 integer tables and the string offsets at 256 KiB, the string arena at 1 MiB), the 64 KiB pipe and read buffers, 64 KiB each of retained diagnostics and standard error, and the one empty string that can exist.

**Why the same number can include the runtime.** 2R would need every integer to be a single digit. Rows and sets must be distinct, so that is impossible at this size. An upper limit over *all* valid results, which ignores most validity rules and can therefore only be too high, is 425.1 MB for the tables, 8.4 MB for reference bits and 8.4 MB for the fixed part: **441.9 MB**. The remaining 106.6 MiB is the allowance for the garbage collector, threads and the runtime. Whether that allowance is enough is an empirical question, answered by measurement (HC-T8), not by this derivation.

**What is not claimed.** S(R) limits storage only. Whole-process growth is not claimed to follow S(R) for small results, where fixed runtime costs dominate. Only the fixed limit of 528 MiB applies to them.

The densest shape known is a channel table of distinct rows `[e,t,n,p,1,-1,1,0,0]` with `e`, `t`, `n` and `p` below 1,000: about 11.56 million rows, 416 MB stored.

**Handoff.** The staging tables *become* the snapshot. Nothing is copied or expanded.

**Outside the claim:** text that a consumer later requests for display. It is decoded directly from the segments into one .NET string, without another full copy. A string of `n` UTF-8 bytes needs up to `2n` bytes, so one maximal string can need about 512 MiB more. Later stages must limit what they display.

This is larger than the unverified private design target recorded in E6 §7.5 (1.5R + 4 MiB, 406.8 MB). The densest known shape alone stores more than that.

## 6. Startup failures

These are *Installation problem* outcomes, with no in-process fallback:
- the worker file is missing, or Windows refuses to create the process;
- the job or its limits cannot be applied. This includes running inside a parent job that already has UI restrictions, which Windows 10 does not allow to be nested;
- the worker wrote nothing and exited with a .NET host startup status (`0x80008081`–`0x800080FF`) or a Windows loader status (`0xC0000135`, `0xC0000139`, `0xC0000142`, `0xC000007B`).

## 7. Ending an analysis

- **One owner.** The source file, process, job, pipes, pumps and event monitor of an analysis have one owner. It releases each once, when nothing can still use it, even if that is after the outcome was reported or the host was closed.
- **One analysis per application.** Another host's request waits, and can be cancelled while waiting. Waiting counts toward the 65-second deadline (L8). While any earlier cleanup is unfinished, new requests are refused at once: *Termination not confirmed* while the worker is unconfirmed, otherwise *Internal failure* (`blocked-by-previous-cleanup`). The refusal ends by itself when the cleanup finishes.
- **Termination is confirmed** only when the process itself has exited *and* its job is empty, both asked of Windows directly. A launch that fails at any step ends the same way.
- **Blocked storage.** Opening and reading run on dedicated threads. Cancelling uses the Windows request to cancel that thread's I/O, repeated until the thread has finished.
- **Cancelled** is reported only after the source file is closed. If Windows or the storage driver does not end the operation within 2.25 seconds of the request, the outcome is *Internal failure* (`cleanup-outstanding`), and new work stays blocked. An earlier cause, such as the deadline, keeps its own class.
- **Late confirmation** never changes an outcome that was already reported.
- **Closing the host** never waits. It is safe on a UI thread and inside a progress callback.

**Limit.** A Windows job does not stop its process from opening a console: Windows exempts the console host from the process limit. The worker stays invisible because it is a GUI program that never asks for a console, and this is observed during qualification. If a worker crashes, Windows may also start its error reporter, without a window, outside the job.

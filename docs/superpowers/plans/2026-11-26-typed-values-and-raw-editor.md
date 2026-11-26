# Typed values + raw editor tools (approved feature, plan)

> Executed natively in-session. Checkboxes = progress. No todo tool exists in this harness.

**Goal:** Guided, validated creation/editing of structured secrets (objects, arrays of typed items), and nano-style editing in the raw JSON editor.

**Spec (approved in chat):**
- Types: text, number, true/false, date (`yyyy-MM-dd`), date-time (ISO 8601), object, array of any.
- `n` new typed value: key → type → scalar validated live; object = loop of (name,type,value), nests; array = element type first, scalar items one per line with the bad line reported; ends with an editable JSON preview, OK saves.
- `e` validates against the value's current type (number/bool always; date/date-time only for array items whose siblings are all dates). Bad input rejected, nothing saved. Changing a type = delete + re-add.
- `+` appends an item to the array of the selected value, validated against siblings (asks the type if the array is empty).
- Raw editor: select / cut / copy / paste / undo (TextView built-ins), find (F2, Ctrl+W), find next (F3), replace all (F4, Ctrl+R), with a hint line.
- Not now: GUID/URL types, schema files, `+` for arrays of objects.

## Global Constraints
- Native AOT must keep publishing (JsonNode + Utf8JsonWriter only, no reflection serialization).
- Dates are stored as JSON strings (ISO), never reformatted.
- Never write a value that failed validation.

## Tasks
### Task 1: TypedValue (Core)
**Files:** `src/Dsm.Core/TypedValue.cs`, `tests/Dsm.Tests/TypedValueTests.cs`
**Produces:** `enum ScalarKind { Text, Number, Bool, Date, DateTime }`; `static bool TryParse(ScalarKind, string text, out JsonNode node, out string error)`; `static ScalarKind InferScalar(JsonNode? node)` (Number/Bool/Text only); `static string Describe(ScalarKind)`.
- [x] Tests: number accepts `-3`, `1.5`, `1e3`, rejects `abc`, `NaN`, `""`; bool `true/False`; date `2026-11-26` ok, `2026-13-01`/`26/11/2026` rejected; date-time `2026-11-26T10:30:00Z`, `...+01:00`, `...T10:30` ok, `2026-11-26` rejected; text accepts anything incl. empty.
- [x] Implement.

### Task 2: SecretsDocument typed API (Core)
**Files:** `src/Dsm.Core/SecretsDocument.cs`, `tests/Dsm.Tests/SecretsDocumentTests.cs`
**Produces:** `bool Exists(string key)` (leaf or section); `void SetNode(string key, JsonNode node)` (same nest/flat placement as `Set`, throws if `Exists`); `ScalarKind KindOf(string key)` (Number/Bool from value; Date/DateTime when key is an array item and all siblings parse as that kind; else Text); `bool TryEdit(string key, string text, out string error)` (validates with `KindOf`; containers rejected); `bool CanAppend(string selectedKey)` (selected is an item of a scalar array, or an empty array); `ScalarKind? ElementKind(string selectedKey)` (null if empty/mixed); `void AddItem(string selectedKey, JsonNode node)`. Empty `[]`/`{}` become visible flat leaves (shown `[]`/`{}`).
- [x] Tests: SetNode nested object with two arrays round-trips structure; SetNode on existing key throws; TryEdit number rejects `abc` and file unchanged; TryEdit date item in date array rejects `nope`, accepts `2026-01-02`; KindOf plain date-looking scalar string = Text; AddItem validates nothing itself but appends in order; ArrayKeyFor cases; empty `[]` visible in Flat.
- [x] Implement.

### Task 3: Raw editor tools (TUI)
**Files:** `src/Dsm/MainWindow.cs` (`Prompt` multiline branch)
- [x] (compiles; NOT run, no pty here) TextView `KeyDown`: F2/Ctrl+W find, F3 next, F4/Ctrl+R replace all (nested prompts), status label in the dialog; hint line `^A select  ^X cut  ^C copy  ^V paste  ^Z undo │ F2 find  F3 next  F4 replace`.
- [ ] Manual check by user: find, replace, select, cut, paste in the raw editor.

### Task 4: Typed builder + strict edit (TUI)
**Files:** `src/Dsm/TypedBuilder.cs` (new, dialogs + recursion), `src/Dsm/MainWindow.cs` (`n`, `e`, `+`, hints)
- [x] (compiles; NOT run) `Choose(title, options)` list dialog; scalar read loop with validation; object/array recursion per spec; preview via editable multiline prompt, parsed back before `SetNode`.
- [x] (compiles; NOT run) `e` uses `TryEdit` (error dialog on failure); `+` uses `ArrayKeyFor/ElementKind/AddItem`.
- [x] Build OK; core logic covered by Task 1-2 tests (61 pass); dialogs untested.

### Task 5: Verify
- [x] `dotnet test`, `dotnet publish` (AOT warnings unchanged), update this file's checkboxes honestly.

---
## Addendum: keep comments (approved in chat)
Raw editor shows the REAL file text and saves it verbatim; no edit may ever remove a comment.
**Approach:** text is the source of truth. `Jsonc.cs` scans the text into spans (objects/arrays/entries/comma positions, comment-aware). Edits are text patches: replace a value span, remove an entry (+ its comma; a comment on the line stays), insert an entry (keeps indent, CRLF, trailing-comma style, trailing same-line comments). Prune an emptied section only if nothing but whitespace is left inside it. Every patch is verified: re-parse the new text and compare with the same edit applied to the JSON tree; mismatch => throw, nothing written.
- [x] Task 6 (80 tests pass): `src/Dsm.Core/Jsonc.cs` (scanner + Replace/Remove/Insert), `SecretsDocument` rewritten on it (`ToJson()` returns exact text, `Save` writes exact text), tests `SecretsDocumentCommentTests.cs` (line/block/trailing comments survive edit/remove/add/append/prune, CRLF kept, raw text byte-identical, empty container with comment).
- [x] Task 7 (compiles; dialogs NOT run): UI catches the "could not apply safely" `InvalidOperationException` from Set/Remove/AddItem and shows it.
- [x] Task 8: test, publish AOT, report honestly.

---
## Addendum: Azure App Service export (`A` key)
Output = JSON array for Environment variables > Advanced edit: `[{"name","value","slotSetting"}]`, all values strings.
Linux: `:`->`__`, `.`->`_` (warn); skip names with chars outside `[A-Za-z0-9_]`, leading digit, or > 64 chars (64 = MS 2019 blog "Things you should know: Web Apps and Linux", NOT in current docs; user also confirmed). Windows: keep `:`; `-` warns; other odd chars skipped. Both: skip name collisions (case-insensitive, after conversion), skip empty `{}`/`[]`, warn on reserved prefixes (WEBSITE_, APPSETTING_, *CONNSTR_). No size limits beyond the 64 (not confirmed in docs).
- [x] Task 9 (13 tests, 93 total pass): `src/Dsm.Core/AzureExport.cs` + `tests/Dsm.Tests/AzureExportTests.cs`.
- [x] Task 10 (compiles; dialogs NOT run): UI `A` (target picker, sticky confirm, notes dialog, JSON in the editor dialog + clipboard attempt), hints.
- [x] Task 11 (AOT: found and fixed a JsonArray.Add<T> warning): test, publish AOT, report honestly.

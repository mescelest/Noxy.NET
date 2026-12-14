# Phone server address without a scheme Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The phone takes a server address without `http://` or `https://`.

**Architecture:** `Presentation` turns a text into the addresses it can stand for and asks which answers; `ServerField` uses the answer. `ServerAddressCheck.Check` (Windows) stays.

**Spec:** `docs/specs/mediaplayer/2026-12-14-phone-server-address-design.md`

## Global Constraints

- `http` is only guessed for a local host (list in the spec). Never commit; `git add` by name. No new CSS.

## Review Focus

- A half-typed scheme (`http:/x`) is invalid, not a host called `http`.
- A public IP or domain never gets an `http` candidate.
- A newer text typed while an older check runs: the older one changes nothing.

### Task 1: The logic

**Files:** `Presentation/Extensions/StringExtensions.cs`, `Presentation/Services/ServerAddressCheck.cs`, `Presentation/Models/ServerAddressResult.cs`; tests in `StringExtentionsTest.cs`, `ServerAddressCheckTest.cs`, `Fakes/FakeAuthApiClient.cs`

**Produces:** `IReadOnlyList<string> ServerAddressCandidates()` (https first; `ArgumentException` when invalid); `record ServerAddressResult(ServerAddressStateEnum State, string? Address)`; `Task<ServerAddressResult?> ServerAddressCheck.Find(string? text, CancellationToken)` (null when cancelled; unreachable gives the first candidate, invalid gives no address).

- [ ] Failing tests, run (`dotnet run --project Noxy.NET.Test/Noxy.NET.Test.UnitTest -- -class "*ServerAddressCheckTest" -class "*StringExtentionsTest"`), implement, pass.

### Task 2: The phone field

**Files:** `AndroidApp/Components/Login/ServerField.razor`, `AndroidApp/Resources/AndroidTexts.resx` (`LoginServerReachable` = `Server found at {0}`)

- [ ] `Apply` tries the first candidate, then the found address; the field keeps the typed text. Input attributes: `inputmode=url`, `autocapitalize=off`, `autocorrect=off`, `spellcheck=false`.
- [ ] Android build into the scratchpad: `0 Error(s)`. Whole unit project passes.

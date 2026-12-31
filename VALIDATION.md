# BudgetDesk 2.026.5 Final verification

The release job compiles the EXE on Windows with the Microsoft C# compiler, checks its version and records its SHA-256. It runs the 21 test programs in Tests, including the upgrade and privacy changes described in [the release notes](RELEASE-NOTES.md). The release ZIP includes a native summary and per-suite results under Support/Tests. The release page supplies the outer ZIP digest. Support/SHA256SUMS.txt lists the internal files.

The tests use temporary folders and synthetic examples. The compatibility suite examines the built EXE. The startup suite drives four launches. All other suites exercise compiled source. A CI pass cannot establish rendering on every desktop, behavior across every Windows session, Excel import behavior or an antivirus verdict. For local verification, run Support/Check-Windows.cmd from the extracted release and check the fresh report, date and executable hash.

## Verification for 2.026.5

[Release v2.26.5](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.5) · [ZIP checksum](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.5/SHA256SUMS.txt) · [Recovery and Store checks](UPGRADE-RECOVERY.md)

[Windows release build 52998162652](https://github.com/DimitrisLai/BudgetDesk/actions/runs/52998162652) compiled [commit 1c949fd8](https://github.com/DimitrisLai/BudgetDesk/commit/1c949fd882b4f6f8c70fc07a452f8862fab82319). All 21 suites passed. This includes 93 PatchTests checks, 75 term-deposit checks and four separate launches of the final EXE. The downloaded ZIP was checked against its published digest, internal manifest and all 128 tracked files at the release commit, accounting for the build evidence appended to the validation file.

| Downloaded file | SHA-256 |
| --- | --- |
| BudgetDesk_v2.26.5_Windows.zip (2,134,881 bytes) | `81ce29e9b97f4d3ff2f744f1e98449069297068483259a636c8f9a335253ad0e` |
| BudgetDesk.exe | `be5d33a5a41a165c8bd1405495e48f39f97e0f3c6083b3f312c5e882b2bb07af` |

A separate Mono exercise used the public 2.026.4 and 2.026.5 executables with a synthetic budget. Declining consent left the original file unchanged. Accepting Windows protection retained a byte-identical recovery file and the next launch reopened the protected budget. Five normal launches and one cancellation produced six automatic technical reports. These checks complement the native Windows tests. They cannot establish MSIX upgrade behavior or antivirus status.

Three focused C# probes reproduced the following issues against the unchanged 2.026.4 source under Mono. All three passed on the updated source. A transfer with an explicit midnight and one with no recorded time now share an instant. A reporting rate of 10⁻²⁸ is rejected before use. A 33,553,962-byte synthetic UTF-8 budget grew to 33,555,327 bytes during migration and could be saved, exported and read back.

[Windows pre-merge run 52996668160](https://github.com/DimitrisLai/BudgetDesk/actions/runs/52996668160) passed all 21 suites, including four EXE launches, before the final test and documentation updates. The independent Windows size test crossed from 33,554,038 to 33,555,381 bytes. The final package contains its own results in Support/Tests.

The extended PatchTests suite checks midnight equivalence, a genuine one-second overdraft, rate and aggregate bounds, rejected restores, UTF-8 size and atomic export failures. It also checks migration with due entries, retention after 23 more saves, blocked writes, diagnostics, consent, protected snapshots and the CUSTOM DATA marker. The executable launch tests use temporary synthetic consent receipts. Separate UI tests choose the options in the real consent dialog.

The portable JSON test embeds an exact 877-byte synthetic export from the first Windows build, with no user files or keys. Its SHA-256 is `2cc78e81fbe6b74ea5187f19683f5be4131bdc9bd13a0a0d20ad845481170bb9`. [A second Windows runner](https://github.com/DimitrisLai/BudgetDesk/actions/runs/52997815974) and the release build verified the bytes, restored and re-protected the data, checked the category link and time, added an entry and verified a new backup. Four larger fixtures also round-trip locally through protected storage, portable export and a separate folder. These standalone tests leave the real Store upgrade and installed-package recovery checks open.

## Windows package for 2.026.4

[Release v2.26.4](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.4) · [ZIP checksum](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.4/SHA256SUMS.txt)

The Windows workflow publishes only after all 21 suites and package checks pass. Look in `Support/Tests` for the results for this build. OrderCategoryTests covers migration, icon selection, cancelling or committing a category from an expense and the 100-category limit. GoalSplitTests covers allocations across five tabs. ScrollFreeTests checks the category manager and monthly overview at the limit. The older evidence below applies to its named version.

[Windows build 52975906492](https://github.com/DimitrisLai/BudgetDesk/actions/runs/52975906492) compiled [commit 622c7eea](https://github.com/DimitrisLai/BudgetDesk/commit/622c7eea969b5b55580be02eacd26733ac7f6c3a) on 31 December 2026. All 21 suites succeeded with 645 PASS lines. The public ZIP matched the checked Windows artifact byte for byte. Its 150 files include the manifest and 149 verified entries.

A separate upgrade check under Mono used the published 2.026.3 and 2.026.4 executables with synthetic data. A custom Gas category kept its ID, icon and budget. Only the 11 missing starters were added. All earlier records matched after saving and reopening. The backup matched the original file byte for byte.

**BudgetDesk_v2.26.4_Windows.zip** · 2,101,598 bytes · SHA-256

```text
e4e1a8411a3bdc2c7c85278a7b81a2792984e4bbed7ef74ca9f46d8aed91db09
```

## Windows package for 2.026.3

[Release v2.26.3](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.3) · [ZIP checksum](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.3/SHA256SUMS.txt)

The deposit suite covers independent balances, insufficient funds, dated account availability, correction of individual transfers, foreign currency debits, cancellation, deletion, backups and reopening. The Windows ZIP contains the results in `Support/Tests/Windows-CI-TermDepositTests.txt` and the build summary in `Support/Tests/Windows-CI-summary.txt`.

[Windows build 52935600705](https://github.com/DimitrisLai/BudgetDesk/actions/runs/52935600705) compiled [commit 0ba8fa2a](https://github.com/DimitrisLai/BudgetDesk/commit/0ba8fa2a06e17068f3e7050321f3ffa1febeff65) on 31 December 2026. All 21 suites succeeded with 633 PASS lines, including 75 term deposit checks and four startup scenarios. The public ZIP matched the checked build byte for byte. Its 150 files include the manifest and 149 verified entries.

**BudgetDesk_v2.26.3_Windows.zip** · 2,092,937 bytes · SHA-256

```text
41bd01b9d91be4234a2d584025f79ec8672920487b1fd270c71564a51b5c5420
```

## Previous Windows build on 25 December 2026

[Release v2.26.2](https://github.com/DimitrisLai/BudgetDesk/releases/tag/v2.26.2) was built from [commit c582fdc9](https://github.com/DimitrisLai/BudgetDesk/commit/c582fdc926a0d2e48670c4be8aaf83b1e269ec23). [GitHub Actions run 51789701257](https://github.com/DimitrisLai/BudgetDesk/actions/runs/51789701257) completed all 21 suites with 595 PASS lines. All 21 test programs exited successfully.

- The executable passed compatibility checks and four launch/close scenarios covering a new budget, demo mode, an unavailable log directory and a log path conflicting with the budget file.
- The automatic backup tests covered 25 rapid saves, equal timestamps, a year boundary and a clock moving backwards. The retention limit is 20 automatic snapshots.
- The cancellation test compared all budget fields and list positions in Greek, Czech and English. The balance remained 8,170 CZK. Each of four history checks found six distinct entries across two pages on the runner’s 1024 × 728 work area.
- The publisher verified all internal files, the Windows ZIP and the downloaded release assets. The public download is 2,068,991 bytes.

**BudgetDesk_v2.26.2_Windows.zip SHA-256**

```text
81838d036255018db79041e5a9fa84e8146c55afb862aeedc81aaef445ed18b2
```

[Published checksum file](https://github.com/DimitrisLai/BudgetDesk/releases/download/v2.26.2/SHA256SUMS.txt) · [Current Greek test checklist](WINDOWS-CHECKLIST-EL.md) · [Current English test checklist](WINDOWS-CHECKLIST.md)

The online checklists correct the older test instructions included in the ZIP. The release executable and archive are unchanged.

## Historical records

### Validation — Budget Desk 1.0.1

Release preparation: 11 November 2026.

Follow-up review, 14 November 2026: all 11 existing native Windows suites passed, **195 checks with no failures**, against the unchanged published 1.0.1 application. See [the complete review record](Reviews/2026-11-14.md) and [Windows run 43581892081](https://github.com/DimitrisLai/BudgetDesk/actions/runs/43581892081). No application-source change or new executable was needed.

## Version selection and retained application

Compared the full 1.0.0 source with the full 1.0.1 review candidate. Domain.cs, Storage.cs, Layouts.cs, QuickEntry.cs and BudgetDesk.ico are byte-identical. Ui.cs changes only its displayed version. The remaining application changes update version identifiers and remove the optional developer screenshot path from Program.cs/StartupDiagnostics.cs. All budgeting behavior, five pages, data paths and schema 4 are retained. The five component-isolation builds are not release alternatives.

All application source and test files in this release match the previously checked 1.0.1 candidate. Release preparation changes documentation, manual-test launch instructions and the publishing process. The original executable SHA-256 is retained: `2b312bd79f3a835296d8f3f7b0386911a7c449e46f1b3106850de93c968fa7cd`.

## Native release checks

The Windows workflow retrieves the original successful candidate artifact, verifies its pinned ZIP hash and all internal file checksums, compares the complete application source/configuration/version file set, and stages its unchanged executable. It recompiles the accounting, UI, quick-entry and compatibility/startup test programs against the checksum-verified Microsoft Framework references, then runs the existing native suites. Any failure blocks package publication.

The prior candidate passed 100 native checks: 35 accounting/persistence, 17 UI, 42 quick-entry/payee/history, 3 executable compatibility/capability and 3 actual-executable startup checks. Fresh run-specific results, source commit, workflow URL and tested executable SHA-256 are generated into Tests/Windows-CI-*.txt in the final ZIP. The final ZIP, all internal checksums, source, license and uploaded downloads are verified before release.

The Greek manual acceptance steps are in WINDOWS-CHECKLIST-EL.md. Test-Sandbox.cmd uses a separate Manual-Tests-1.0.1 data folder. Owner antivirus retests and the vendor response are recorded in ANTIVIRUS-STATUS.md.

The following sections preserve earlier verification records and distinguish historical runs from current release evidence.

---

# Historical checks — Budget Desk 1.0.1 review candidate

Prepared 7 November 2026 from public v1.0.0 commit aad8fde148c37866155041c50c418d0fc9d135ed.

## Change scope

Removed the optional production screenshot command and its capture-only exception behavior. Normal startup diagnostics and UI error reporting remain. Financial logic and schema 4 are unchanged; application version identifiers are 1.0.1.

UI screenshots remain only in separate test programs. FrameworkCompatibilityTests checks the actual executable for screen-capture calls and native imports in every method body, including compiler-generated helpers. StartupSmokeTests opens/closes the actual executable with isolated empty/demo budgets, checks the retired screenshot flag has no capture effect, and verifies an unusable log destination does not prevent startup or alter the occupied file.

## Candidate checks

Local checks compiled against the Microsoft .NET Framework 4.5 references with warnings as errors and passed 35 accounting/persistence, 17 general UI, 42 quick-entry/payee/history and 3 executable compatibility/capability checks. As a negative control, the new capability check rejected the original v1.0.0 executable at its actual screen-capture call. These local executions used Mono with an isolated virtual display; native startup checks are performed separately on Windows.

The build-only candidate workflow compiles on Windows using the pinned Microsoft .NET Framework 4.5 reference package, with C# 5 and warnings as errors. It runs accounting/persistence, actual-executable compatibility/capability checks, general UI, quick-entry/search and actual-executable startup checks. Results are generated into Tests/Windows-CI-*.txt in the candidate ZIP; a failed check prevents artifact creation.

The candidate is retained as a workflow artifact, without publishing a stable release. The tested executable is staged once and its SHA-256 is included in the generated evidence. Package checks reject additional executables, runtime data and reference DLLs.

Functional and capability checks do not establish antivirus clearance. See SECURITY-REVIEW.md for vendor status. The historical 1.0.0 results below describe that released version, not a rerun of all historical suites for 1.0.1.

---

# Validation — Budget Desk 1.0.0

Build date: 3 November 2026.

## Release basis

The user confirmed version 0.1.9 working on Windows and requested promotion to version 1. The 1.0.0 application keeps that confirmed feature set. Comparing every C# source file against the delivered 0.1.9 archive shows identical code after normalizing the version strings. Assembly/file versions, window title, diagnostics, launch/build labels and the manifest are updated. Financial logic, data paths and schema 4 are unchanged.

Release packaging adds a clean README, release notes, GitHub publishing guidance and a project ignore file. The MIT license selected by the repository owner is included unchanged in the source and Windows package. The backlog retains its 29 unfinished ideas. Current mock screenshots show the 1.0.0 build. The automatic publishing setup changes build and packaging files; application source remains unchanged.

## Checks rerun for 1.0.0

| Check | Result |
| --- | --- |
| Source comparison with confirmed 0.1.9 | Passed: version strings only |
| Microsoft .NET Framework 4.5 reference build, C# 5, warnings as errors | Passed |
| Accounting and persistence | 35 passed |
| General UI and all five pages | 17 passed |
| Templates, payees and all-history search | 42 passed |
| Actual-executable startup/integration | 10 passed, including fresh empty/demo page captures and startup-error/fallback checks |
| Executable API/target compatibility | 2 passed |

The release was also visually reviewed using current screenshots of the dashboard and all-history results. The executable in the packaged ZIP is byte-identical to the tested executable. ZIP integrity and all packaged SHA-256 checksums were verified.

## Confirmed 0.1.9 regression baseline

The unchanged source also retains the earlier completed regression coverage. Included result files identify their original suites:

- 5 compact-account layout checks, covering 42 count/window combinations.
- 8 live-refresh checks, including 40 additions through the real account editor.
- 7 scroll-free/restore checks, including ten actual minimize/restore cycles.
- 12 bank-order and category checks.
- 28 yearly-overview and one-off-plan checks.
- 35 savings-goal and split-purchase checks.
- A separate physical mouse drag test across account-card rows with persistence verification.

These baseline suites were completed for 0.1.9; they are not presented as additional reruns of the version-only 1.0.0 change. Complete model/UI test source remains in Tests.

## Automatic Windows release

The GitHub release workflow builds the same source on Windows with the Microsoft C# compiler and the checksum-verified .NET Framework 4.5 references below. It runs the accounting/persistence suite, executable compatibility checks, general UI suite, quick-entry/search suite, and actual-executable empty/demo startup across all five tabs. All generated sample data and screenshots stay outside the package. A failing check prevents publication.

Each Windows ZIP includes its native results in Tests/Windows-CI-*.txt, including the workflow run, source commit and actual executable hash. The build stages the tested executable once, creates and verifies every internal file checksum, then the publishing job checks the ZIP, source and license again. It uploads a draft release, downloads its assets and verifies their SHA-256 values before publishing. Existing releases are not overwritten.

## Build and platform

The executable is compiled against Microsoft's .NET Framework 4.5 reference assemblies with implicit Mono references disabled (`-noconfig -nostdlib+`). It retains the original Windows startup fix for String.TrimEnd(Char[]): a compatibility test checks that signature and the Framework 4.5 target. The reference package is [Microsoft.NETFramework.ReferenceAssemblies.net45 1.0.3](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net45/1.0.3), SHA-256 `23a9f94ea3e2cb88cd8341af75b811c6fb5cb82516fc696e95ed4620279128e3`.

The original release execution checks used Mono 6.8 on Linux with Openbox and a virtual display. The user's 0.1.9 Windows test remains the manual confirmation; automated native Windows results accompany the GitHub-built package. Version 1.0.0 makes no application-logic changes. Source/QuickEntry.cs is included in the application and optional Windows rebuild command. Linux dependencies and reference DLLs are not bundled as runtime requirements.

WINDOWS-CHECKLIST.md remains available for later smoke checks. Start-BudgetDesk.cmd creates a startup report if needed.

#!/usr/bin/env python3
"""Parse adb logcat output from UI Performance Test and emit CSV / Open XLSX results.

Filters performance-tagged lines only (DOTNET, flutter, Performance, System.out, ReactNativeJS).
Groups attempts by App + Scenario (page title) + Test name,
appending later runs even when tests are interleaved or re-run out of order.

State (app name, open page, in-flight test) is tracked per logcat PID so concurrent
app processes do not overwrite each other.

Recognized log events (human-readable):
  Starting application: <app name>
  Opening test page: <page title>
  Starting test <title>: <description>
  Test completed in <ms>ms
  "<label>" execution completed in <ms>ms   — nested microbenchmark step

Under a "Run All" on Language / Framework pages, nested execution-completed lines
are promoted to their own test rows (canonicalized label without size suffixes) so
results are comparable across apps. Aggregate Run All Test completed is kept when
it matches the sum of nested steps; Compose's per-child Test completed wrappers are
ignored, and a Run All total is synthesized from nested steps when needed.

Legacy app start without the "application:" prefix is still recognized:
  Starting <app name>

Supported logcat tags (case-insensitive):
  DOTNET       — .NET MAUI / Avalonia (Console → logcat)
  flutter      — Flutter print()
  Performance  — native Android (Kotlin / Java Log.d)
  ReactNativeJS — React Native console.log
  System.out   — legacy println (still accepted)

Outputs:
  CSV  — flat table
  XLSX — same data with:
    - bold header row
    - merged App Name / Scenario cells for consecutive duplicates
    - cell comments on attempt columns with in-test execution notes
      (e.g. "… execution completed in N ms", "UI rendering: Nms")
  MD   — GitHub-flavored Markdown table (same columns as CSV)
  Summary (optional) — pivoted averages:
    Scenario | Test | Description | <app> [ms] | …
    (XLSX: app name and [ms] on separate header lines)
    Equivalent cross-platform tests (e.g. File write / File.writeBytes /
    File.WriteAllBytesAsync) are merged onto one summary row.

Requires openpyxl for XLSX output:
  pip3 install openpyxl
"""

from __future__ import annotations

import argparse
import csv
import re
import sys
from collections import OrderedDict
from dataclasses import dataclass, field
from pathlib import Path
from typing import Iterable


# Tags emitted by the performance-test apps across frameworks.
PERF_LOG_TAGS = (
    "DOTNET",
    "flutter",
    "Performance",
    "System.out",
    "ReactNativeJS",
)
_PERF_TAG_PATTERN = "|".join(re.escape(tag) for tag in PERF_LOG_TAGS)

PERF_ENTRY_RE = re.compile(
    rf"""
    ^\S+\s+\S+\s+                 # date time
    (?P<pid>\d+)\s+               # process id
    \d+\s+                        # thread id
    \w\s+
    (?P<tag>{_PERF_TAG_PATTERN})\s*:\s*
    (?P<message>.*)$
    """,
    re.VERBOSE | re.IGNORECASE,
)

PERF_MESSAGE_FALLBACK_RE = re.compile(
    rf"\b(?:{_PERF_TAG_PATTERN})\b\s*:\s*(?P<message>.*)$",
    re.IGNORECASE,
)

APP_START_RE = re.compile(
    r"^[\u25ac\u2588\s]*Starting application:\s*(?P<app>.+?)\s*$"
)
PAGE_OPEN_RE = re.compile(
    r"^[\u25ac\u2588\s]*Opening test page:\s*(?P<title>.+?)\s*$"
)
TEST_START_RE = re.compile(
    r"^[\u25ac\u2588\s]*Starting test\s+(?P<title>.+?):\s*(?P<description>.+?)\s*$"
)
TEST_END_RE = re.compile(
    r"^[\u25ac\u2588\s]*Test completed in\s+(?P<ms>\d+)\s*ms\s*$"
)

LEGACY_APP_START_RE = re.compile(
    r"^[\u25ac\u2588\s]*Starting\s+(?P<app>.+?)\s*$"
)
LEGACY_APP_START_EXCLUSIONS = (
    "test ",
    "application:",
)

# Notes kept on attempt cells (comments).
NOTE_LINE_RE = re.compile(
    r"""^(?:
        .*execution\ completed\ in\ \d+\s*ms.*
      | UI\ rendering:\s*\d+\s*ms
      | .*EXCEPTION.*
      | Approx\ allocated:.*
      | Process\ RSS\ delta:.*
      | Stores:.*
    )$""",
    re.IGNORECASE | re.VERBOSE,
)

# Nested microbenchmark timings emitted by logExecutionTime / LogExecutionTime
# under a "Run All" (and sometimes beside a single-test wrapper).
EXECUTION_COMPLETED_RE = re.compile(
    r'^[\u25ac\u2588\s]*"(?P<label>[^"]+)"\s+execution completed in\s+(?P<ms>\d+)\s*ms\s*$',
    re.IGNORECASE,
)

RUN_ALL_TITLE = "Run All"

DECORATIVE_LINE_RE = re.compile(r"^[\u25ac\u2588\s]*$")


@dataclass
class Attempt:
    """One timed run of a test, with optional in-test log notes."""

    elapsed_ms: int
    notes: list[str] = field(default_factory=list)


@dataclass
class ProcessState:
    app_name: str = ""
    scenario: str = ""
    pending_key: tuple[str, str, str] | None = None
    pending_notes: list[str] = field(default_factory=list)
    # "Run All" batch tracking (language / framework pages).
    in_run_all: bool = False
    run_all_key: tuple[str, str, str] | None = None
    run_all_batch_ms: list[int] = field(default_factory=list)
    run_all_batch_recorded: bool = False
    last_execution_ms: int | None = None
    last_execution_test: str | None = None


@dataclass
class TestResult:
    app_name: str
    scenario: str
    test: str
    description: str
    attempts: list[Attempt] = field(default_factory=list)

    @property
    def key(self) -> tuple[str, str, str]:
        return (self.app_name, self.scenario, self.test)

    @property
    def attempts_ms(self) -> list[int]:
        return [a.elapsed_ms for a in self.attempts]

    @property
    def first_attempt(self) -> Attempt | None:
        return self.attempts[0] if self.attempts else None

    @property
    def subsequent_attempts(self) -> list[Attempt]:
        return self.attempts[1:]

    @property
    def average_time(self) -> int | None:
        subsequent = self.subsequent_attempts
        if not subsequent:
            return None
        return round(sum(a.elapsed_ms for a in subsequent) / len(subsequent))


def canonicalize_execution_label(label: str) -> str:
    """Normalize microbenchmark labels so locale number formats still match.

    Examples:
      "Integer for-loop (50,000,000 iterations)" -> "Integer for-loop"
      "Buffer reuse (200 000 × 512)" -> "Buffer reuse"
      "Memory fill and copy (2000000 ints)" -> "Memory fill and copy"
    """
    text = (
        label.replace("\u00a0", " ")
        .replace("\u202f", " ")
        .replace("\u00d7", "x")
        .replace("×", "x")
    )
    text = re.sub(r"\s+", " ", text).strip()
    text = re.sub(r"\s*\([^)]*\)\s*$", "", text).strip()
    return text


def extract_perf_entries(line: str) -> list[tuple[str, str]]:
    """Return (pid, message) pairs for a performance log line.

    Android/logcat may embed carriage returns inside a single payload
    (progress rewrite). Those segments share the same pid. Open the input with
    ``newline='\\n'`` so embedded ``\\r`` is not treated as a line break.
    """
    raw = line.rstrip("\n")
    match = PERF_ENTRY_RE.search(raw)
    if match:
        pid = match.group("pid")
        message = match.group("message")
    else:
        fallback = PERF_MESSAGE_FALLBACK_RE.search(raw)
        if not fallback:
            return []
        pid = "0"
        message = fallback.group("message")

    entries: list[tuple[str, str]] = []
    for part in message.split("\r"):
        part = part.strip()
        if part:
            entries.append((pid, part))
    return entries


def iter_perf_entries(lines: Iterable[str]) -> Iterable[tuple[str, str]]:
    for line in lines:
        yield from extract_perf_entries(line)


# Backwards-compatible aliases used by older call sites / tests.
extract_dotnet_entries = extract_perf_entries
iter_dotnet_entries = iter_perf_entries


def clean_log_message(message: str) -> str:
    """Strip decorative prefix characters from a DOTNET payload."""
    return re.sub(r"^[\u25ac\u2588\s]+", "", message).strip()


def note_from_message(message: str) -> str | None:
    """Return a cleaned note line when the message is worth keeping on an attempt cell."""
    cleaned = clean_log_message(message)
    if not cleaned or DECORATIVE_LINE_RE.match(cleaned):
        return None
    if TEST_START_RE.match(message) or TEST_END_RE.match(message):
        return None
    if cleaned.lower().startswith("executing "):
        return None
    # Promoted to their own test rows when under Run All; keep as notes otherwise.
    if EXECUTION_COMPLETED_RE.match(message):
        return cleaned
    if NOTE_LINE_RE.match(cleaned):
        return cleaned
    return None


def _ensure_result(
    results: OrderedDict[tuple[str, str, str], TestResult],
    app_name: str,
    scenario: str,
    test: str,
    description: str = "",
) -> TestResult:
    key = (app_name, scenario, test)
    if key not in results:
        results[key] = TestResult(
            app_name=app_name,
            scenario=scenario,
            test=test,
            description=description,
        )
    elif description and not results[key].description:
        results[key].description = description
    return results[key]


def _looks_like_run_all_aggregate(ms: int, batch_ms: list[int]) -> bool:
    """True when Test completed matches the sum of nested Run All steps.

    Java / Flutter / Avalonia / MAUI emit one aggregate Test completed after all
    nested logExecutionTime lines. Compose instead emits Test completed per child
    (close to each step, not to the batch sum).
    """
    if len(batch_ms) < 2:
        return False
    batch_sum = sum(batch_ms)
    tolerance = max(25, int(batch_sum * 0.12))
    return abs(ms - batch_sum) <= tolerance


def _finalize_run_all_batch(
    results: OrderedDict[tuple[str, str, str], TestResult],
    state: ProcessState,
) -> None:
    """If a Compose-style Run All never got an aggregate Test completed, synthesize one."""
    if (
        not state.in_run_all
        or state.run_all_key is None
        or state.run_all_batch_recorded
        or not state.run_all_batch_ms
    ):
        state.in_run_all = False
        state.run_all_key = None
        state.run_all_batch_ms = []
        state.run_all_batch_recorded = False
        return

    total = sum(state.run_all_batch_ms)
    result = _ensure_result(
        results,
        state.run_all_key[0],
        state.run_all_key[1],
        RUN_ALL_TITLE,
        description="Runs every microbenchmark in sequence",
    )
    result.attempts.append(Attempt(elapsed_ms=total, notes=[]))
    state.in_run_all = False
    state.run_all_key = None
    state.run_all_batch_ms = []
    state.run_all_batch_recorded = False


def parse_results(lines: Iterable[str]) -> list[TestResult]:
    results: OrderedDict[tuple[str, str, str], TestResult] = OrderedDict()
    processes: dict[str, ProcessState] = {}

    for pid, message in iter_perf_entries(lines):
        state = processes.setdefault(pid, ProcessState())

        app_start = APP_START_RE.match(message) or _match_legacy_app_start(message)
        if app_start:
            _finalize_run_all_batch(results, state)
            state.app_name = app_start.group("app").strip()
            state.pending_key = None
            state.pending_notes = []
            state.last_execution_ms = None
            state.last_execution_test = None
            continue

        page_open = PAGE_OPEN_RE.match(message)
        if page_open:
            _finalize_run_all_batch(results, state)
            state.scenario = page_open.group("title").strip()
            state.pending_key = None
            state.pending_notes = []
            state.last_execution_ms = None
            state.last_execution_test = None
            continue

        test_start = TEST_START_RE.match(message)
        if test_start:
            _finalize_run_all_batch(results, state)
            title = test_start.group("title").strip()
            description = test_start.group("description").strip()
            key = (state.app_name, state.scenario, title)
            _ensure_result(results, state.app_name, state.scenario, title, description)
            state.pending_key = key
            state.pending_notes = []
            state.last_execution_ms = None
            state.last_execution_test = None
            state.in_run_all = title == RUN_ALL_TITLE
            state.run_all_key = key if state.in_run_all else None
            state.run_all_batch_ms = []
            state.run_all_batch_recorded = False
            continue

        execution = EXECUTION_COMPLETED_RE.match(message)
        if execution:
            label = execution.group("label").strip()
            ms = int(execution.group("ms"))
            canonical = canonicalize_execution_label(label)
            state.last_execution_ms = ms
            state.last_execution_test = canonical

            # Under Run All, nested logExecutionTime lines are the real per-test
            # timings (button titles like "Integer Loop" never get their own
            # Starting test / Test completed pair).
            if state.in_run_all:
                child = _ensure_result(
                    results,
                    state.app_name,
                    state.scenario,
                    canonical,
                    description=label,
                )
                child.attempts.append(Attempt(elapsed_ms=ms, notes=[]))
                state.run_all_batch_ms.append(ms)

            if state.pending_key is not None:
                note = note_from_message(message)
                if note is not None:
                    state.pending_notes.append(note)
            continue

        test_end = TEST_END_RE.match(message)
        if test_end and state.pending_key is not None:
            ms = int(test_end.group("ms"))
            pending_title = state.pending_key[2]

            if pending_title == RUN_ALL_TITLE and state.in_run_all:
                if _looks_like_run_all_aggregate(ms, state.run_all_batch_ms):
                    results[state.pending_key].attempts.append(
                        Attempt(elapsed_ms=ms, notes=list(state.pending_notes))
                    )
                    state.run_all_batch_recorded = True
                    state.in_run_all = False
                    state.run_all_key = None
                    state.run_all_batch_ms = []
                    state.pending_key = None
                    state.pending_notes = []
                # else: Compose per-child Test completed — ignore; keep Run All open.
                continue

            results[state.pending_key].attempts.append(
                Attempt(elapsed_ms=ms, notes=list(state.pending_notes))
            )
            state.pending_key = None
            state.pending_notes = []
            continue

        if state.pending_key is not None:
            note = note_from_message(message)
            if note is not None:
                state.pending_notes.append(note)
                # Attach info notes to the last nested microbenchmark attempt.
                if (
                    state.in_run_all
                    and state.last_execution_test is not None
                    and state.app_name
                    and state.scenario
                ):
                    child_key = (state.app_name, state.scenario, state.last_execution_test)
                    child = results.get(child_key)
                    if child is not None and child.attempts:
                        if not EXECUTION_COMPLETED_RE.search(note):
                            child.attempts[-1].notes.append(note)

    for state in processes.values():
        _finalize_run_all_batch(results, state)

    return list(results.values())


def _match_legacy_app_start(message: str) -> re.Match[str] | None:
    match = LEGACY_APP_START_RE.match(message)
    if not match:
        return None
    app = match.group("app")
    lowered = app.lower()
    if any(lowered.startswith(prefix) for prefix in LEGACY_APP_START_EXCLUSIONS):
        return None
    return match


def format_average(value: int | None) -> str:
    return "" if value is None else str(value)


def max_subsequent_attempts(results: list[TestResult]) -> int:
    return max((len(r.subsequent_attempts) for r in results), default=0)


def result_headers(max_subsequent: int) -> list[str]:
    attempt_headers = [f"Attempt{i} [ms]" for i in range(1, max_subsequent + 1)]
    return [
        "App Name",
        "Scenario",
        "Test",
        "Description",
        "Average Time [ms]",
        "First Attempt [ms]",
        *attempt_headers,
    ]


def write_csv(results: list[TestResult], output_path: Path) -> None:
    max_subsequent = max_subsequent_attempts(results)
    headers = result_headers(max_subsequent)

    output_path.parent.mkdir(parents=True, exist_ok=True)
    with output_path.open("w", newline="", encoding="utf-8") as csv_file:
        writer = csv.writer(csv_file)
        writer.writerow(headers)
        for result in results:
            row = [
                result.app_name,
                result.scenario,
                result.test,
                result.description,
                format_average(result.average_time),
                "" if result.first_attempt is None else str(result.first_attempt.elapsed_ms),
            ]
            row.extend(str(a.elapsed_ms) for a in result.subsequent_attempts)
            row.extend([""] * (max_subsequent - len(result.subsequent_attempts)))
            writer.writerow(row)


def _md_escape_cell(value: str) -> str:
    """Escape pipe characters and collapse newlines for a Markdown table cell."""
    return value.replace("|", "\\|").replace("\r\n", " ").replace("\n", " ").replace("\r", " ")


def write_md(results: list[TestResult], output_path: Path) -> None:
    """Write results as a GitHub-flavored Markdown table (same columns as CSV)."""
    max_subsequent = max_subsequent_attempts(results)
    headers = result_headers(max_subsequent)

    def row_cells(values: list[str]) -> str:
        return "| " + " | ".join(_md_escape_cell(v) for v in values) + " |"

    lines = [
        "# UI Performance Test Results",
        "",
        row_cells(headers),
        "| " + " | ".join("---" for _ in headers) + " |",
    ]

    for result in results:
        cells = [
            result.app_name,
            result.scenario,
            result.test,
            result.description,
            format_average(result.average_time),
            "" if result.first_attempt is None else str(result.first_attempt.elapsed_ms),
        ]
        cells.extend(str(a.elapsed_ms) for a in result.subsequent_attempts)
        cells.extend([""] * (max_subsequent - len(result.subsequent_attempts)))
        lines.append(row_cells(cells))

    lines.append("")
    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text("\n".join(lines), encoding="utf-8")


@dataclass
class SummaryRow:
    """One pivoted summary row: scenario/test with per-app average times."""

    scenario: str
    test: str
    description: str
    averages_ms: dict[str, int | None] = field(default_factory=dict)


def summary_scenario_label(scenario: str) -> str:
    """Collapse runtime-specific scenario suffixes for cross-app comparison.

    ``Language Benchmarks (JVM)`` / ``(C# / CLR)`` / ``(Dart / VM)`` all become
    ``Language Benchmarks`` so the same microbenchmark lines up across apps.
    """
    label = re.sub(r"\s*\([^)]*\)\s*$", "", scenario).strip()
    return label or scenario


# Framework file I/O benches use each platform's native API name in the detail
# log; the summary pivots them onto shared rows for cross-app comparison.
_SUMMARY_TEST_ALIASES: dict[str, str] = {
    "File write": "File write",
    "File.writeBytes": "File write",
    "File.writeAsBytes": "File write",
    "File.WriteAllBytesAsync": "File write",
    "RNFS.writeFile": "File write",
    "File read": "File read",
    "File.readBytes": "File read",
    "File.readAsBytes": "File read",
    "File.ReadAllBytesAsync": "File read",
    "RNFS.readFile": "File read",
}

_SUMMARY_TEST_DESCRIPTIONS: dict[str, str] = {
    "File write": "Write bytes to a temporary file",
    "File read": "Read bytes from a temporary file",
}


def summary_test_label(test: str) -> str:
    """Map platform-specific test titles to a shared summary label when equivalent."""
    return _SUMMARY_TEST_ALIASES.get(test, test)


def build_summary(results: list[TestResult]) -> tuple[list[str], list[SummaryRow]]:
    """Pivot results to Scenario/Test rows with one average column per app.

    App columns follow first-seen order in ``results``. Average is the mean of
    attempts after the first (same as detail ``Average Time``); blank when absent.

    Equivalent tests that only differ by platform API name (e.g. ``File write`` /
    ``File.writeBytes`` / ``File.WriteAllBytesAsync``) are merged onto one row.
    """
    apps: list[str] = []
    seen_apps: set[str] = set()
    for result in results:
        if result.app_name and result.app_name not in seen_apps:
            seen_apps.add(result.app_name)
            apps.append(result.app_name)

    # Preserve first-seen scenario/test order (after aliasing).
    rows_map: OrderedDict[tuple[str, str], SummaryRow] = OrderedDict()
    for result in results:
        scenario = summary_scenario_label(result.scenario)
        test = summary_test_label(result.test)
        key = (scenario, test)
        if key not in rows_map:
            description = _SUMMARY_TEST_DESCRIPTIONS.get(test, result.description)
            rows_map[key] = SummaryRow(
                scenario=scenario,
                test=test,
                description=description,
                averages_ms={app: None for app in apps},
            )
        row = rows_map[key]
        if test not in _SUMMARY_TEST_DESCRIPTIONS and result.description and (
            not row.description or len(result.description) > len(row.description)
        ):
            row.description = result.description
        if result.app_name:
            row.averages_ms[result.app_name] = result.average_time

    return apps, list(rows_map.values())


def summary_headers(apps: list[str], *, newline_before_unit: bool = False) -> list[str]:
    """Build summary column headers; XLSX may put ``[ms]`` on a second line."""
    sep = "\n" if newline_before_unit else " "
    return ["Scenario", "Test", "Description", *[f"{app}{sep}[ms]" for app in apps]]


def write_summary_csv(
    apps: list[str],
    rows: list[SummaryRow],
    output_path: Path,
) -> None:
    headers = summary_headers(apps)
    output_path.parent.mkdir(parents=True, exist_ok=True)
    with output_path.open("w", newline="", encoding="utf-8") as csv_file:
        writer = csv.writer(csv_file)
        writer.writerow(headers)
        for row in rows:
            writer.writerow(
                [
                    row.scenario,
                    row.test,
                    row.description,
                    *[format_average(row.averages_ms.get(app)) for app in apps],
                ]
            )


def write_summary_md(
    apps: list[str],
    rows: list[SummaryRow],
    output_path: Path,
) -> None:
    headers = summary_headers(apps)

    def row_cells(values: list[str]) -> str:
        return "| " + " | ".join(_md_escape_cell(v) for v in values) + " |"

    lines = [
        "# UI Performance Test Summary (average ms)",
        "",
        row_cells(headers),
        "| " + " | ".join("---" for _ in headers) + " |",
    ]
    for row in rows:
        cells = [
            row.scenario,
            row.test,
            row.description,
            *[format_average(row.averages_ms.get(app)) for app in apps],
        ]
        lines.append(row_cells(cells))
    lines.append("")
    output_path.parent.mkdir(parents=True, exist_ok=True)
    output_path.write_text("\n".join(lines), encoding="utf-8")


def write_summary_xlsx(
    apps: list[str],
    rows: list[SummaryRow],
    output_path: Path,
) -> None:
    try:
        from openpyxl import Workbook
        from openpyxl.styles import Alignment, Font
        from openpyxl.utils import get_column_letter
    except ImportError as exc:
        raise SystemExit(
            "XLSX output requires openpyxl. Install with: pip3 install openpyxl"
        ) from exc

    headers = summary_headers(apps, newline_before_unit=True)
    wb = Workbook()
    ws = wb.active
    ws.title = "Summary"

    header_font = Font(bold=True, size=12, name="Calibri")
    header_align = Alignment(horizontal="center", vertical="center", wrap_text=True)
    merge_align_left = Alignment(horizontal="left", vertical="center", wrap_text=True)
    wrap_align = Alignment(vertical="center", wrap_text=True)
    center_align = Alignment(horizontal="center", vertical="center")

    for col, header in enumerate(headers, start=1):
        cell = ws.cell(row=1, column=col, value=header)
        cell.font = header_font
        cell.alignment = header_align
    ws.row_dimensions[1].height = 32

    for row_idx, row in enumerate(rows, start=2):
        ws.cell(row=row_idx, column=1, value=row.scenario)
        ws.cell(row=row_idx, column=2, value=row.test)
        ws.cell(row=row_idx, column=3, value=row.description).alignment = wrap_align
        for app_idx, app in enumerate(apps):
            avg = row.averages_ms.get(app)
            if avg is None:
                continue
            cell = ws.cell(row=row_idx, column=4 + app_idx, value=avg)
            cell.number_format = "0"
            cell.alignment = center_align

    for merge_ref in _merge_ranges_for_column([r.scenario for r in rows], column_index=1):
        ws.merge_cells(merge_ref)
        ws[merge_ref.split(":")[0]].alignment = merge_align_left

    widths = {1: 24, 2: 36, 3: 56}
    for col in range(1, len(headers) + 1):
        ws.column_dimensions[get_column_letter(col)].width = widths.get(col, 18)

    ws.freeze_panes = "D2"
    ws.auto_filter.ref = ws.dimensions

    output_path.parent.mkdir(parents=True, exist_ok=True)
    wb.save(output_path)


def _filter_by_format(
    csv_path: Path,
    xlsx_path: Path,
    md_path: Path,
    fmt: str,
) -> tuple[Path | None, Path | None, Path | None]:
    """Keep only the paths selected by ``--format``."""
    if fmt == "csv":
        return csv_path, None, None
    if fmt == "xlsx":
        return None, xlsx_path, None
    if fmt == "md":
        return None, None, md_path
    if fmt == "both":
        return csv_path, xlsx_path, None
    return csv_path, xlsx_path, md_path


def resolve_summary_outputs(
    detail_csv: Path | None,
    detail_xlsx: Path | None,
    detail_md: Path | None,
    output_arg: Path | None,
    input_path: Path,
    fmt: str,
) -> tuple[Path | None, Path | None, Path | None]:
    """Derive ``*-summary.{csv,xlsx,md}`` paths beside the detail outputs."""

    def summary_beside(path: Path) -> Path:
        return path.with_name(f"{path.stem}-summary{path.suffix}")

    if detail_csv is not None or detail_xlsx is not None or detail_md is not None:
        base = detail_csv or detail_xlsx or detail_md
        assert base is not None
        csv_path = summary_beside(detail_csv) if detail_csv else summary_beside(base.with_suffix(".csv"))
        xlsx_path = summary_beside(detail_xlsx) if detail_xlsx else summary_beside(base.with_suffix(".xlsx"))
        md_path = summary_beside(detail_md) if detail_md else summary_beside(base.with_suffix(".md"))
    elif output_arg is None:
        stem = input_path.with_name(f"{input_path.stem}-results-summary")
        csv_path = stem.with_suffix(".csv")
        xlsx_path = stem.with_suffix(".xlsx")
        md_path = stem.with_suffix(".md")
    else:
        suffix = output_arg.suffix.lower()
        # --summary-only with an explicit file: write to that path for its format.
        if suffix in {".csv", ".xlsx", ".xlsm", ".md"}:
            stem = output_arg.with_suffix("")
            csv_path = stem.with_suffix(".csv")
            xlsx_path = stem.with_suffix(".xlsx" if suffix != ".xlsm" else ".xlsm")
            md_path = stem.with_suffix(".md")
            if suffix == ".csv":
                csv_path = output_arg
            elif suffix in {".xlsx", ".xlsm"}:
                xlsx_path = output_arg
            else:
                md_path = output_arg
        else:
            stem = output_arg.with_name(f"{output_arg.name}-summary")
            csv_path = stem.with_suffix(".csv")
            xlsx_path = stem.with_suffix(".xlsx")
            md_path = stem.with_suffix(".md")

    # Mirror detail: -o file.md with default --format both → md only.
    if (
        output_arg is not None
        and output_arg.suffix.lower() == ".md"
        and fmt == "both"
        and detail_csv is None
        and detail_xlsx is None
        and detail_md is None
    ):
        return None, None, md_path

    return _filter_by_format(csv_path, xlsx_path, md_path, fmt)


def _merge_ranges_for_column(
    values: list[str],
    column_index: int,
    start_row: int = 2,
) -> list[str]:
    """Build Excel merge refs for consecutive equal non-empty values in a column."""
    merges: list[str] = []
    if not values:
        return merges

    from openpyxl.utils import get_column_letter

    letter = get_column_letter(column_index)
    run_start = 0
    current = values[0]

    def flush(end_inclusive: int) -> None:
        nonlocal run_start, current
        length = end_inclusive - run_start + 1
        if current and length > 1:
            first = start_row + run_start
            last = start_row + end_inclusive
            merges.append(f"{letter}{first}:{letter}{last}")

    for i in range(1, len(values)):
        if values[i] != current:
            flush(i - 1)
            run_start = i
            current = values[i]
    flush(len(values) - 1)
    return merges


def write_xlsx(results: list[TestResult], output_path: Path) -> None:
    try:
        from openpyxl import Workbook
        from openpyxl.comments import Comment
        from openpyxl.styles import Alignment, Font
        from openpyxl.utils import get_column_letter
    except ImportError as exc:
        raise SystemExit(
            "XLSX output requires openpyxl. Install with: pip3 install openpyxl"
        ) from exc

    max_subsequent = max_subsequent_attempts(results)
    headers = result_headers(max_subsequent)

    wb = Workbook()
    ws = wb.active
    ws.title = "Results"

    header_font = Font(bold=True, size=12, name="Calibri")
    merge_align_center = Alignment(horizontal="center", vertical="center", wrap_text=True)
    merge_align_left = Alignment(horizontal="left", vertical="center", wrap_text=True)
    wrap_align = Alignment(vertical="center", wrap_text=True)

    for col, header in enumerate(headers, start=1):
        cell = ws.cell(row=1, column=col, value=header)
        cell.font = header_font

    for row_idx, result in enumerate(results, start=2):
        ws.cell(row=row_idx, column=1, value=result.app_name)
        ws.cell(row=row_idx, column=2, value=result.scenario)
        ws.cell(row=row_idx, column=3, value=result.test)
        ws.cell(row=row_idx, column=4, value=result.description).alignment = wrap_align

        avg = result.average_time
        if avg is not None:
            avg_cell = ws.cell(row=row_idx, column=5, value=avg)
            avg_cell.number_format = "0"

        # Attempt columns: First Attempt [ms] = col 6, Attempt1 = col 7, ...
        for attempt_idx, attempt in enumerate(result.attempts):
            col = 6 + attempt_idx
            cell = ws.cell(row=row_idx, column=col, value=attempt.elapsed_ms)
            cell.number_format = "0"
            if attempt.notes:
                text = "\n".join(attempt.notes)
                # Rough comment box size from content.
                width = min(60, max(24, max(len(line) for line in attempt.notes)))
                height = min(120, max(40, 14 * (len(attempt.notes) + 1)))
                cell.comment = Comment(text, "perf-logcat", width=width * 7, height=height)

    # Merge App Name (col A) and Scenario (col B) for consecutive duplicates.
    app_values = [r.app_name for r in results]
    scenario_values = [r.scenario for r in results]
    # Scenario merges only within the same app run of consecutive equal scenarios.
    # Build scenario keys scoped by app so different apps with same scenario don't merge across.
    scoped_scenario = [
        f"{r.app_name}\0{r.scenario}" if r.scenario else ""
        for r in results
    ]

    for merge_ref in _merge_ranges_for_column(app_values, column_index=1):
        ws.merge_cells(merge_ref)
        ws[merge_ref.split(":")[0]].alignment = merge_align_center

    for merge_ref in _merge_ranges_for_column(scoped_scenario, column_index=2):
        ws.merge_cells(merge_ref)
        top_left = merge_ref.split(":")[0]
        ws[top_left].alignment = merge_align_left

    for row_idx in range(2, len(results) + 2):
        cell = ws.cell(row=row_idx, column=2)
        if cell.alignment is None or cell.alignment.vertical != "center":
            cell.alignment = merge_align_left

    # Column widths similar to the hand-tuned sample workbook.
    widths = {
        1: 18,
        2: 28,
        3: 32,
        4: 62,
        5: 16,
    }
    for col in range(1, len(headers) + 1):
        ws.column_dimensions[get_column_letter(col)].width = widths.get(col, 12)

    ws.freeze_panes = "A2"
    ws.auto_filter.ref = ws.dimensions

    output_path.parent.mkdir(parents=True, exist_ok=True)
    wb.save(output_path)


def build_arg_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description="Parse UI Performance Test adb logcat (DOTNET / flutter / Performance / ReactNativeJS tags) and write CSV / XLSX / Markdown results.",
    )
    parser.add_argument(
        "input",
        type=Path,
        help="Path to an adb logcat dump (filtered or unfiltered).",
    )
    parser.add_argument(
        "-o",
        "--output",
        type=Path,
        default=None,
        help="Output path stem or file. "
        "If it ends with .csv/.xlsx/.md that format is written; "
        "otherwise <stem>.csv / .xlsx / .md are created as selected by --format. "
        "Default: <input-stem>-results next to the input file.",
    )
    parser.add_argument(
        "--format",
        choices=("csv", "xlsx", "md", "both", "all"),
        default="both",
        help="Which output document(s) to write: "
        "csv, xlsx, md, both (csv+xlsx, default), or all (csv+xlsx+md).",
    )
    parser.add_argument(
        "--summary",
        action="store_true",
        help="Also write a pivoted summary (Scenario | Test | Description | "
        "<app> [ms] | …) as *-summary.csv/.xlsx/.md beside the detail outputs.",
    )
    parser.add_argument(
        "--summary-only",
        action="store_true",
        help="Write only the pivoted summary (no detail tables).",
    )
    return parser


def resolve_outputs(
    output_arg: Path | None,
    input_path: Path,
    fmt: str,
) -> tuple[Path | None, Path | None, Path | None]:
    """Return (csv_path, xlsx_path, md_path) based on -o and --format."""
    if output_arg is None:
        stem = input_path.with_name(f"{input_path.stem}-results")
        csv_path = stem.with_suffix(".csv")
        xlsx_path = stem.with_suffix(".xlsx")
        md_path = stem.with_suffix(".md")
    else:
        suffix = output_arg.suffix.lower()
        if suffix == ".csv":
            csv_path = output_arg
            xlsx_path = output_arg.with_suffix(".xlsx")
            md_path = output_arg.with_suffix(".md")
        elif suffix in {".xlsx", ".xlsm"}:
            csv_path = output_arg.with_suffix(".csv")
            xlsx_path = output_arg
            md_path = output_arg.with_suffix(".md")
        elif suffix == ".md":
            csv_path = output_arg.with_suffix(".csv")
            xlsx_path = output_arg.with_suffix(".xlsx")
            md_path = output_arg
        else:
            csv_path = output_arg.with_suffix(".csv")
            xlsx_path = output_arg.with_suffix(".xlsx")
            md_path = output_arg.with_suffix(".md")

    return _filter_by_format(csv_path, xlsx_path, md_path, fmt)


def main(argv: list[str] | None = None) -> int:
    args = build_arg_parser().parse_args(argv)
    input_path: Path = args.input
    if not input_path.is_file():
        print(f"Error: input file not found: {input_path}", file=sys.stderr)
        return 1

    write_summary = args.summary or args.summary_only
    write_detail = not args.summary_only

    csv_path, xlsx_path, md_path = resolve_outputs(args.output, input_path, args.format)

    # If the user passed -o something.md with default --format both, still honor .md.
    if args.output is not None and args.output.suffix.lower() == ".md" and args.format == "both":
        csv_path, xlsx_path, md_path = None, None, args.output

    with input_path.open("r", encoding="utf-8", errors="replace", newline="\n") as log_file:
        results = parse_results(log_file)

    if not results:
        print(
            f"Warning: no test results found in {input_path}.",
            file=sys.stderr,
        )

    written: list[str] = []
    if write_detail:
        if csv_path is not None:
            write_csv(results, csv_path)
            written.append(str(csv_path))
        if xlsx_path is not None:
            write_xlsx(results, xlsx_path)
            written.append(str(xlsx_path))
        if md_path is not None:
            write_md(results, md_path)
            written.append(str(md_path))

    if write_summary:
        apps, summary_rows = build_summary(results)
        sum_csv, sum_xlsx, sum_md = resolve_summary_outputs(
            csv_path if write_detail else None,
            xlsx_path if write_detail else None,
            md_path if write_detail else None,
            args.output,
            input_path,
            args.format,
        )

        if sum_csv is not None:
            write_summary_csv(apps, summary_rows, sum_csv)
            written.append(str(sum_csv))
        if sum_xlsx is not None:
            write_summary_xlsx(apps, summary_rows, sum_xlsx)
            written.append(str(sum_xlsx))
        if sum_md is not None:
            write_summary_md(apps, summary_rows, sum_md)
            written.append(str(sum_md))

    total_attempts = sum(len(r.attempts) for r in results)
    notes_count = sum(1 for r in results for a in r.attempts if a.notes)
    print(
        f"Wrote {len(results)} test row(s), {total_attempts} attempt(s), "
        f"{notes_count} attempt(s) with notes -> {', '.join(written) if written else '(nothing)'}"
    )
    return 0


if __name__ == "__main__":
    raise SystemExit(main())

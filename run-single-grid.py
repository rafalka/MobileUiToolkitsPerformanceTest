#!/usr/bin/env python3
"""Run the Single Grid comparison tests on a connected Android device and record the times.

Each (app, page) is opened in a freshly launched app; every test button is tapped N times in a row and the
"Test completed in <ms>ms" logcat lines are collected. Avalonia ignores `adb input tap`, so it is driven with
Tab / Enter keys.
"""

from __future__ import annotations

import argparse
import json
import re
import statistics
import subprocess
import sys
import time
import xml.etree.ElementTree as ET
from pathlib import Path

COMPLETED_RE = re.compile(r"Test completed in\s+(\d+)\s*ms")
AREA_RE = re.compile(r"Test area:\s*([\d.]+\s*x\s*[\d.]+)")
BOUNDS_RE = re.compile(r"\[(\d+),(\d+)\]\[(\d+),(\d+)\]")

MAUI_SKIAUI = [
    "Generate Single Grid",
    "Generate Single Grid (Core)",
    "Generate Single Grid (Core, Shaped)",
    "Generate Single Grid (Core, Simple)",
    "Generate Single Table (Core)",
]


def maui(version: int) -> list[dict]:
    pkg = f"com.companyname.uiperformancetestmaui{version}"
    return [
        {"subject": f"MAUI {version}", "pkg": pkg, "page": "Location Grid (MAUI Controls)", "tests": ["Generate Single Grid"]},
        {"subject": f"MAUI {version} DrawnUi", "pkg": pkg, "page": "Location Grid (DrawnUi)", "tests": ["Generate Single Grid"]},
        {"subject": f"MAUI {version} SkiaSharp", "pkg": pkg, "page": "Location Grid (SkiaSharp)", "tests": ["Generate Single Grid"]},
        {"subject": f"MAUI {version} SkiaUi", "pkg": pkg, "page": "Location Grid (SkiaUi.Maui)", "tests": MAUI_SKIAUI},
    ]


SUITES = {
    "java": [{"subject": "Java", "pkg": "com.example.uiperformancetestdroidjava", "page": "LOCATION GRID (JAVA)", "tests": ["GENERATE SINGLE GRID"]}],
    "compose": [{"subject": "Compose", "pkg": "com.example.uiperformancetestdroid", "page": "Location Grid (Compose)", "tests": ["Generate Single Grid"]}],
    "flutter": [{"subject": "Flutter", "pkg": "com.example.ui_performance_test", "page": "Open LocationGridTestPage", "tests": ["Generate Single Grid"]}],
    "rn": [{"subject": "React Native", "pkg": "com.example.uiperformancetestreactnative", "page": "Open LocationGridTestPage", "tests": ["Generate Single Grid"]}],
    "avalonia": [{"subject": "Avalonia", "pkg": "com.CompanyName.UiPerformanceTestAvalonia", "page": "Location Grid (Avalonia)", "tests": ["Generate Single Grid"], "keys": True}],
    "maui10": maui(10),
    "maui11": maui(11),
}


def adb(*args: str, check: bool = True) -> str:
    return subprocess.run(["adb", *args], check=check, capture_output=True, text=True).stdout


def dump() -> list[tuple[str, tuple[int, int]]]:
    for attempt in range(5):
        try:
            adb("shell", "uiautomator", "dump", "/sdcard/u.xml")
            root = ET.fromstring(adb("exec-out", "cat", "/sdcard/u.xml"))
            break
        except (subprocess.CalledProcessError, ET.ParseError):
            time.sleep(0.5 + attempt * 0.3)
    else:
        raise RuntimeError("uiautomator dump failed")
    out = []
    for n in root.iter("node"):
        text = (n.get("text") or n.get("content-desc") or "").strip()
        m = BOUNDS_RE.match(n.get("bounds", ""))
        if text and m:
            x1, y1, x2, y2 = map(int, m.groups())
            out.append((text, ((x1 + x2) // 2, (y1 + y2) // 2)))
    return out


def find_and_tap(label: str, tries: int = 8) -> None:
    for attempt in range(tries):
        for text, (x, y) in dump():
            if text.casefold() == label.casefold():
                adb("shell", "input", "tap", str(x), str(y))
                return
        # Button rows can scroll horizontally (MAUI) and menus vertically.
        if attempt % 2 == 0:
            adb("shell", "input", "swipe", "1100", "600", "300", "600", "300")
        else:
            adb("shell", "input", "swipe", "720", "2200", "720", "900", "300")
        time.sleep(0.6)
    raise RuntimeError(f"Button not found: {label!r}")


def completions() -> list[int]:
    return [int(m.group(1)) for m in COMPLETED_RE.finditer(adb("logcat", "-d", "-v", "brief"))]


def wait_completion(count_before: int, timeout: float = 60.0) -> int:
    deadline = time.time() + timeout
    while time.time() < deadline:
        values = completions()
        if len(values) > count_before:
            return values[-1]
        time.sleep(0.25)
    raise TimeoutError("No 'Test completed' line")


def launch(pkg: str) -> None:
    adb("shell", "am", "force-stop", pkg)
    time.sleep(0.8)
    adb("shell", "monkey", "-p", pkg, "-c", "android.intent.category.LAUNCHER", "1")
    time.sleep(5)


def run_spec(spec: dict, runs: int, log_dir: Path) -> dict:
    keys = spec.get("keys", False)
    launch(spec["pkg"])
    adb("logcat", "-c")
    if keys:
        adb("shell", "input", "keyevent", "KEYCODE_TAB")
        time.sleep(0.4)
        adb("shell", "input", "keyevent", "KEYCODE_ENTER")
    else:
        find_and_tap(spec["page"])
    time.sleep(2.5)
    results = {}
    log_parts = [adb("logcat", "-d", "-v", "time")]
    for ti, test in enumerate(spec["tests"]):
        times = []
        for i in range(runs):
            # Clear before each run: a chatty app can roll the logcat buffer over and break a line count.
            adb("logcat", "-c")
            before = 0
            if keys:
                if i == 0:
                    # Page focus order: Back, Generate Single Grid, …; focus then stays on the button.
                    adb("shell", "input", "keyevent", "KEYCODE_TAB")
                    time.sleep(0.3)
                    adb("shell", "input", "keyevent", "KEYCODE_TAB")
                    time.sleep(0.3)
                adb("shell", "input", "keyevent", "KEYCODE_ENTER")
            else:
                find_and_tap(test)
            ms = wait_completion(before)
            times.append(ms)
            print(f"  {spec['subject']} | {test} #{i + 1}: {ms} ms", flush=True)
            time.sleep(1.5)
            log_parts.append(adb("logcat", "-d", "-v", "time"))
        results[test] = times
    log = "\n".join(log_parts)
    safe = re.sub(r"[^A-Za-z0-9]+", "_", spec["subject"]).strip("_")
    (log_dir / f"{safe}.log").write_text(
        "\n".join(l for l in log.splitlines() if re.search(r"DOTNET|flutter|Performance|ReactNativeJS|System\.out", l)))
    areas = AREA_RE.findall(log)  # MAUI logs an intermediate layout first; keep the final size
    adb("shell", "am", "force-stop", spec["pkg"])
    return {"subject": spec["subject"], "area": areas[-1] if areas else None, "results": results}


def summarize(entry: dict) -> list[dict]:
    rows = []
    for test, times in entry["results"].items():
        timed = times[1:]
        rows.append({
            "subject": entry["subject"], "test": test, "first": times[0],
            "avg": round(statistics.mean(timed)), "median": round(statistics.median(timed)),
            "min": min(timed), "max": max(timed), "times": times,
        })
    return rows


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("suites", nargs="*", default=list(SUITES))
    ap.add_argument("-n", "--runs", type=int, default=11)
    ap.add_argument("-o", "--out", default=str(Path(__file__).parent / "binaries" / "single-grid"),
                    help="Output folder for results.jsonl and logs/ (default: binaries/single-grid)")
    args = ap.parse_args()
    out = Path(args.out)
    (out / "logs").mkdir(parents=True, exist_ok=True)
    print("Display:", adb("shell", "wm", "size").strip().replace("\n", "; "), "|",
          adb("shell", "wm", "density").strip().replace("\n", "; "), flush=True)
    for suite in args.suites:
        for spec in SUITES[suite]:
            try:
                entry = run_spec(spec, args.runs, out / "logs")
            except Exception as exc:  # keep going with other subjects
                print(f"ERROR {spec['subject']}: {exc}", file=sys.stderr, flush=True)
                continue
            rows = summarize(entry)
            with (out / "results.jsonl").open("a") as f:
                for r in rows:
                    r["area"] = entry["area"]
                    f.write(json.dumps(r) + "\n")
                    print(f"== {r['subject']} | {r['test']}: avg {r['avg']} median {r['median']} first {r['first']} "
                          f"(range {r['min']}–{r['max']}) area {r['area']}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())

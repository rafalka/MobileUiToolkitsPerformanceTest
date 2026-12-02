#!/usr/bin/env bash
# Install all UI performance test APKs from binaries/ onto a connected Android device.
set -euo pipefail

print_usage() {
    cat <<'USAGE'
Usage: install_all.sh [options]

Installs Release APKs from binaries/ onto a connected Android device/emulator
using adb install -r (replace existing).

Options:
  --dry-run, -n          Print install commands without running them
  --continue-on-error    Keep installing remaining APKs after a failure
  --serial, -s SERIAL    Target a specific adb device (passed to adb -s)
  --binaries DIR         APK directory (default: <repo>/binaries)
  --help, -h             Show this help

By default installs every UI_perf_test-*.apk present under binaries/:
  UI_perf_test-Maui10.apk, UI_perf_test-Maui11.apk,
  UI_perf_test-Avalonia.apk, UI_perf_test-Flutter.apk,
  UI_perf_test-Compose.apk, UI_perf_test-Java.apk,
  UI_perf_test-ReactNative.apk

Examples:
  ./install_all.sh
  ./install_all.sh --dry-run
  ./install_all.sh -s emulator-5554
  ./install_all.sh --continue-on-error
USAGE
}

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BINARIES_DIR="$SCRIPT_DIR/binaries"
DRY_RUN=false
CONTINUE_ON_ERROR=false
ADB_SERIAL=""

while [[ $# -gt 0 ]]; do
    case "$1" in
        --dry-run|-n)
            DRY_RUN=true
            shift
            ;;
        --continue-on-error)
            CONTINUE_ON_ERROR=true
            shift
            ;;
        --serial|-s)
            if [[ $# -lt 2 ]]; then
                echo "Error: $1 requires a device serial."
                exit 1
            fi
            ADB_SERIAL="$2"
            shift 2
            ;;
        --binaries)
            if [[ $# -lt 2 ]]; then
                echo "Error: --binaries requires a directory."
                exit 1
            fi
            BINARIES_DIR="$2"
            shift 2
            ;;
        --help|-h)
            print_usage
            exit 0
            ;;
        *)
            echo "Error: unknown argument '$1'."
            print_usage
            exit 1
            ;;
    esac
done

adb_cmd() {
    if [[ -n "$ADB_SERIAL" ]]; then
        adb -s "$ADB_SERIAL" "$@"
    else
        adb "$@"
    fi
}

if ! command -v adb >/dev/null 2>&1; then
    echo "Error: adb is not on PATH."
    exit 1
fi

if [[ ! -d "$BINARIES_DIR" ]]; then
    echo "Error: binaries directory not found: $BINARIES_DIR"
    echo "Build APKs first with ./build_all.sh"
    exit 1
fi

shopt -s nullglob
APKS=("$BINARIES_DIR"/UI_perf_test-*.apk)
shopt -u nullglob

# Stable install order (MAUI majors numeric, then known names, then any extras).
preferred_order=(
    UI_perf_test-Maui10.apk
    UI_perf_test-Maui11.apk
    UI_perf_test-Avalonia.apk
    UI_perf_test-Flutter.apk
    UI_perf_test-Compose.apk
    UI_perf_test-Java.apk
    UI_perf_test-ReactNative.apk
)

ORDERED=()
for name in "${preferred_order[@]}"; do
    path="$BINARIES_DIR/$name"
    if [[ -f "$path" ]]; then
        ORDERED+=("$path")
    fi
done

for apk in "${APKS[@]}"; do
    base="$(basename "$apk")"
    already=false
    for ordered in "${ORDERED[@]+"${ORDERED[@]}"}"; do
        if [[ "$(basename "$ordered")" == "$base" ]]; then
            already=true
            break
        fi
    done
    if [[ "$already" == false ]]; then
        ORDERED+=("$apk")
    fi
done

if [[ ${#ORDERED[@]} -eq 0 ]]; then
    echo "Error: no UI_perf_test-*.apk files found in $BINARIES_DIR"
    echo "Build APKs first with ./build_all.sh"
    exit 1
fi

echo "Binaries: $BINARIES_DIR"
echo "APKs to install (${#ORDERED[@]}):"
for apk in "${ORDERED[@]}"; do
    echo "  - $(basename "$apk")"
done

if [[ "$DRY_RUN" != true ]]; then
    echo
    echo "Checking adb device..."
    if [[ -n "$ADB_SERIAL" ]]; then
        if ! adb_cmd get-state >/dev/null 2>&1; then
            echo "Error: device '$ADB_SERIAL' is not available."
            adb devices
            exit 1
        fi
        echo "Device: $ADB_SERIAL ($(adb_cmd get-state))"
    else
        device_count="$(adb devices | awk 'NR>1 && $2=="device" {count++} END {print count+0}')"
        if [[ "$device_count" -eq 0 ]]; then
            echo "Error: no adb device in 'device' state."
            adb devices
            exit 1
        fi
        if [[ "$device_count" -gt 1 ]]; then
            echo "Error: multiple adb devices connected; pass --serial <id>."
            adb devices
            exit 1
        fi
        echo "Device: $(adb devices | awk 'NR>1 && $2=="device" {print $1; exit}')"
    fi
fi

FAILED=()
SUCCEEDED=()

for apk in "${ORDERED[@]}"; do
    label="$(basename "$apk")"
    echo
    echo "════════════════════════════════════════════════════════════"
    echo " Installing: $label"
    echo "════════════════════════════════════════════════════════════"

    if [[ "$DRY_RUN" == true ]]; then
        if [[ -n "$ADB_SERIAL" ]]; then
            echo "Command: adb -s $ADB_SERIAL install -r \"$apk\""
        else
            echo "Command: adb install -r \"$apk\""
        fi
        echo "OK (dry-run): $label"
        SUCCEEDED+=("$label")
        continue
    fi

    set +e
    adb_cmd install -r "$apk"
    status=$?
    set -e

    if [[ $status -eq 0 ]]; then
        echo "OK: $label"
        SUCCEEDED+=("$label")
    else
        echo "FAILED: $label"
        FAILED+=("$label")
        if [[ "$CONTINUE_ON_ERROR" != true ]]; then
            echo
            echo "Stopping after failure (use --continue-on-error to keep going)."
            exit 1
        fi
    fi
done

echo
echo "════════════════════════════════════════════════════════════"
echo " Install summary"
echo "════════════════════════════════════════════════════════════"
if [[ ${#SUCCEEDED[@]} -gt 0 ]]; then
    echo "Succeeded (${#SUCCEEDED[@]}):"
    for label in "${SUCCEEDED[@]}"; do
        echo "  - $label"
    done
fi
if [[ ${#FAILED[@]} -gt 0 ]]; then
    echo "Failed (${#FAILED[@]}):"
    for label in "${FAILED[@]}"; do
        echo "  - $label"
    done
    exit 1
fi

echo "All APKs installed."

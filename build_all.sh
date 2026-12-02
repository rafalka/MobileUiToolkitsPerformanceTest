#!/usr/bin/env bash
# Build Release Android APKs for every framework in this suite.
# Delegates to each project's build-android-apk.sh; outputs land in binaries/.
set -euo pipefail

print_usage() {
    cat <<'USAGE'
Usage: build_all.sh [options] [maui-major ...] [-p:Name=Value ...]

Builds all UI performance test Android APKs by calling each project's
build-android-apk.sh. APKs are written under binaries/.

Options:
  --dry-run, -n     Pass --dry-run to each project script (plan only)
  --continue-on-error
                    Keep building remaining projects after a failure
  --help, -h        Show this help
  -p:Name=Value / /p:Name=Value
                    Forward MSBuild properties to MAUI and Avalonia builds only

Maui majors:
  Optional numeric args (e.g. 10 11). Default: 10 11
  Each major runs UiPerformanceTestMaui/build-android-apk.sh <major>

Examples:
  ./build_all.sh
  ./build_all.sh 10
  ./build_all.sh 10 11 --dry-run
  ./build_all.sh --continue-on-error
  ./build_all.sh -p:Profiling=true
USAGE
}

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DRY_RUN=false
CONTINUE_ON_ERROR=false
MAUI_MAJORS=()
FORWARD_ARGS=()
MSBUILD_ARGS=()

for arg in "$@"; do
    case "$arg" in
        --dry-run|-n)
            DRY_RUN=true
            FORWARD_ARGS+=(--dry-run)
            ;;
        --continue-on-error)
            CONTINUE_ON_ERROR=true
            ;;
        --help|-h)
            print_usage
            exit 0
            ;;
        -p:*|/p:*)
            MSBUILD_ARGS+=("$arg")
            ;;
        *)
            if [[ "$arg" =~ ^[0-9]+$ ]]; then
                MAUI_MAJORS+=("$arg")
            else
                echo "Error: unknown argument '$arg'."
                print_usage
                exit 1
            fi
            ;;
    esac
done

if [[ ${#MAUI_MAJORS[@]} -eq 0 ]]; then
    MAUI_MAJORS=(10 11)
fi

run_build() {
    local label="$1"
    shift
    echo
    echo "════════════════════════════════════════════════════════════"
    echo " Building: $label"
    echo " Command: $*"
    echo "════════════════════════════════════════════════════════════"
    if "$@"; then
        echo "OK: $label"
        return 0
    fi
    echo "FAILED: $label"
    return 1
}

FAILED=()
SUCCEEDED=()

try_build() {
    local label="$1"
    shift
    set +e
    run_build "$label" "$@"
    local status=$?
    set -e
    if [[ $status -eq 0 ]]; then
        SUCCEEDED+=("$label")
    else
        FAILED+=("$label")
        if [[ "$CONTINUE_ON_ERROR" != true ]]; then
            echo
            echo "Stopping after failure (use --continue-on-error to keep going)."
            exit 1
        fi
    fi
}

echo "Repo root: $SCRIPT_DIR"
echo "MAUI majors: ${MAUI_MAJORS[*]}"
if [[ "$DRY_RUN" == true ]]; then
    echo "Mode: dry-run"
fi

for major in "${MAUI_MAJORS[@]}"; do
    try_build "MAUI $major" \
        "$SCRIPT_DIR/UiPerformanceTestMaui/build-android-apk.sh" "$major" \
        ${FORWARD_ARGS[@]+"${FORWARD_ARGS[@]}"} \
        ${MSBUILD_ARGS[@]+"${MSBUILD_ARGS[@]}"}
done

try_build "Avalonia" \
    "$SCRIPT_DIR/UiPerformanceTestAvalonia/build-android-apk.sh" \
    ${FORWARD_ARGS[@]+"${FORWARD_ARGS[@]}"} \
    ${MSBUILD_ARGS[@]+"${MSBUILD_ARGS[@]}"}

try_build "Flutter" \
    "$SCRIPT_DIR/UiPerformanceTestFlutter/build-android-apk.sh" ${FORWARD_ARGS[@]+"${FORWARD_ARGS[@]}"}

try_build "Compose" \
    "$SCRIPT_DIR/UiPerformanceTestDroid/build-android-apk.sh" ${FORWARD_ARGS[@]+"${FORWARD_ARGS[@]}"}

try_build "Java" \
    "$SCRIPT_DIR/UiPerformanceTestDroidJava/build-android-apk.sh" ${FORWARD_ARGS[@]+"${FORWARD_ARGS[@]}"}

try_build "React Native" \
    "$SCRIPT_DIR/UiPerformanceTestReactNative/build-android-apk.sh" ${FORWARD_ARGS[@]+"${FORWARD_ARGS[@]}"}

echo
echo "════════════════════════════════════════════════════════════"
echo " Build summary"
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

echo "All requested builds completed."
echo "APKs: $SCRIPT_DIR/binaries/"

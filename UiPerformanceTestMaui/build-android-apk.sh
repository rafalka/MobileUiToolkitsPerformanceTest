#!/usr/bin/env bash
set -euo pipefail

print_usage() {
    echo "Usage: $0 <maui-major-version> [--dry-run] [-p:Name=Value ...]"
    echo
    echo "Examples:"
    echo "  $0 10"
    echo "  $0 11"
    echo "  $0 12 --dry-run"
    echo "  $0 10 -p:Profiling=true"
    echo
    echo "Extra -p: / /p: arguments are forwarded to dotnet publish as MSBuild properties."
}

if [[ $# -lt 1 ]]; then
    print_usage
    exit 1
fi

DRY_RUN=false
MAUI_MAJOR=""
MSBUILD_ARGS=()

for arg in "$@"; do
    case "$arg" in
        --dry-run|-n)
            DRY_RUN=true
            ;;
        --help|-h)
            print_usage
            exit 0
            ;;
        -p:*|/p:*)
            MSBUILD_ARGS+=("$arg")
            ;;
        *)
            if [[ -n "$MAUI_MAJOR" ]]; then
                echo "Error: unexpected argument '$arg'."
                print_usage
                exit 1
            fi
            MAUI_MAJOR="$arg"
            ;;
    esac
done

if [[ ! "$MAUI_MAJOR" =~ ^[0-9]+$ ]]; then
    echo "Error: MAUI major version must be a number (e.g. 10, 11)."
    exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_PATH="$SCRIPT_DIR/UiPerformanceTestMaui/UiPerformanceTestMaui.csproj"
PROJECT_DIR="$SCRIPT_DIR/UiPerformanceTestMaui"
TARGET_FRAMEWORK="net${MAUI_MAJOR}.0-android"
BINARIES_DIR="$SCRIPT_DIR/../binaries"
OUTPUT_APK_PATH="$BINARIES_DIR/UI_perf_test-Maui${MAUI_MAJOR}.apk"

if [[ ! -f "$PROJECT_PATH" ]]; then
    echo "Error: project file not found at '$PROJECT_PATH'."
    exit 1
fi

# Highest released SDK of the major; a preview/rc only when none is installed. (`sort -V` alone ranks
# 11.0.100-preview.7 above 11.0.100.)
INSTALLED_SDKS="$(dotnet --list-sdks | awk -v major="$MAUI_MAJOR" '$1 ~ ("^" major "\\.") {print $1}')"
SDK_VERSION="$(grep -v -- '-' <<< "$INSTALLED_SDKS" | sort -V | tail -n 1 || true)"
if [[ -z "$SDK_VERSION" ]]; then
    SDK_VERSION="$(sort -V <<< "$INSTALLED_SDKS" | tail -n 1)"
fi

if [[ -z "$SDK_VERSION" ]]; then
    echo "Error: no installed .NET SDK found for major version $MAUI_MAJOR."
    echo "Installed SDKs:"
    dotnet --list-sdks
    exit 1
fi

ALLOW_PRERELEASE=false
if [[ "$SDK_VERSION" == *-* ]]; then
    ALLOW_PRERELEASE=true
fi

TEMP_WORK_DIR="$(mktemp -d)"
cleanup() {
    rm -rf "$TEMP_WORK_DIR"
}
trap cleanup EXIT

cat > "$TEMP_WORK_DIR/global.json" <<EOF
{
  "sdk": {
    "version": "$SDK_VERSION",
    "rollForward": "latestFeature",
    "allowPrerelease": $ALLOW_PRERELEASE
  }
}
EOF

BUILD_ARGS=("-p:UseMauiVersion=$MAUI_MAJOR")

PUBLISH_CMD=(
    dotnet publish "$PROJECT_PATH"
    -f "$TARGET_FRAMEWORK"
    -c Release
    -p:AndroidPackageFormats=apk
    "${BUILD_ARGS[@]}"
    ${MSBUILD_ARGS[@]+"${MSBUILD_ARGS[@]}"}
)

echo "Selected SDK version: $SDK_VERSION"
echo "Target framework: $TARGET_FRAMEWORK"
echo "Output APK: $OUTPUT_APK_PATH"
echo "Temporary SDK resolver folder: $TEMP_WORK_DIR"
echo "Command: ${PUBLISH_CMD[*]}"

if [[ "$DRY_RUN" == true ]]; then
    echo "Dry run enabled; build skipped."
    exit 0
fi

(
    cd "$TEMP_WORK_DIR"
    "${PUBLISH_CMD[@]}"
)

shopt -s nullglob globstar
apk_candidates=("$PROJECT_DIR/bin/Release/$TARGET_FRAMEWORK"/**/*.apk)
shopt -u globstar

APK_SOURCE_PATH=""
if [[ ${#apk_candidates[@]} -gt 0 ]]; then
    latest_mtime=0
    for apk_path in "${apk_candidates[@]}"; do
        apk_mtime="$(stat -f %m "$apk_path")"
        if [[ "$apk_mtime" -gt "$latest_mtime" ]]; then
            latest_mtime="$apk_mtime"
            APK_SOURCE_PATH="$apk_path"
        fi
    done
fi

if [[ -z "$APK_SOURCE_PATH" ]]; then
    echo "Error: no APK was produced under '$PROJECT_DIR/bin/Release/$TARGET_FRAMEWORK'."
    exit 1
fi

mkdir -p "$BINARIES_DIR"
rm -f "$OUTPUT_APK_PATH"
mv "$APK_SOURCE_PATH" "$OUTPUT_APK_PATH"

echo "APK moved to: $OUTPUT_APK_PATH"

#!/usr/bin/env bash
set -euo pipefail

print_usage() {
    echo "Usage: $0 [--dry-run] [-p:Name=Value ...]"
    echo
    echo "Builds a Release Android APK for Avalonia and copies it to:"
    echo "  ../binaries/UI_perf_test-Avalonia.apk"
    echo
    echo "Extra -p: / /p: arguments are forwarded to dotnet publish as MSBuild properties."
    echo "Example: $0 -p:Profiling=true"
}

DRY_RUN=false
MSBUILD_ARGS=()
for arg in "$@"; do
    case "$arg" in
        --dry-run|-n) DRY_RUN=true ;;
        --help|-h) print_usage; exit 0 ;;
        -p:*|/p:*) MSBUILD_ARGS+=("$arg") ;;
        *)
            echo "Error: unknown argument '$arg'."
            print_usage
            exit 1
            ;;
    esac
done

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_PATH="$SCRIPT_DIR/UiPerformanceTestAvalonia.Android/UiPerformanceTestAvalonia.Android.csproj"
PROJECT_DIR="$SCRIPT_DIR/UiPerformanceTestAvalonia.Android"
TARGET_FRAMEWORK="net10.0-android"
BINARIES_DIR="$SCRIPT_DIR/../binaries"
OUTPUT_APK_PATH="$BINARIES_DIR/UI_perf_test-Avalonia.apk"

if [[ ! -f "$PROJECT_PATH" ]]; then
    echo "Error: project file not found at '$PROJECT_PATH'."
    exit 1
fi

# Prefer a standard OpenJDK for .NET Android packaging. GraalVM's jlink is incompatible
# with AGP/Xamarin Android tooling (same policy as Compose/Java/Flutter build scripts).
select_android_jdk() {
    local candidate=""
    local jvm_root="/Library/Java/JavaVirtualMachines"
    local preferred=(
        "microsoft-21.jdk"
        "temurin-21.jdk"
        "zulu-21.jdk"
        "microsoft-17.jdk"
        "temurin-17.jdk"
        "zulu-17.jdk"
        "openjdk-21.jdk"
        "openjdk-17.jdk"
    )

    is_usable_jdk() {
        local home="$1"
        [[ -x "$home/bin/java" && -x "$home/bin/jlink" ]] || return 1
        case "$(basename "$(dirname "$(dirname "$home")")")" in
            *graalvm*|*GraalVM*) return 1 ;;
        esac
        return 0
    }

    if [[ -n "${JAVA_HOME:-}" ]] && is_usable_jdk "$JAVA_HOME"; then
        echo "$JAVA_HOME"
        return 0
    fi

    for name in "${preferred[@]}"; do
        candidate="$jvm_root/$name/Contents/Home"
        if is_usable_jdk "$candidate"; then
            echo "$candidate"
            return 0
        fi
    done

    if command -v /usr/libexec/java_home >/dev/null 2>&1; then
        for ver in 21 17; do
            candidate="$(/usr/libexec/java_home -v "$ver" 2>/dev/null || true)"
            if [[ -n "$candidate" ]] && is_usable_jdk "$candidate"; then
                echo "$candidate"
                return 0
            fi
        done
    fi

    return 1
}

ANDROID_JDK="$(select_android_jdk || true)"
if [[ -z "$ANDROID_JDK" ]]; then
    echo "Error: no compatible JDK found (need OpenJDK/Temurin/Microsoft/Zulu 17+ with jlink)."
    echo "GraalVM cannot be used for Android packaging."
    exit 1
fi
export JAVA_HOME="$ANDROID_JDK"
export PATH="$JAVA_HOME/bin:$PATH"

SDK_VERSION="$(
    dotnet --list-sdks \
        | awk '$1 ~ /^10\./ {print $1}' \
        | sort -V \
        | tail -n 1
)"

if [[ -z "$SDK_VERSION" ]]; then
    echo "Error: no installed .NET 10 SDK found."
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

PUBLISH_CMD=(
    dotnet publish "$PROJECT_PATH"
    -f "$TARGET_FRAMEWORK"
    -c Release
    -p:AndroidPackageFormats=apk
    -p:JavaSdkDirectory="$JAVA_HOME"
    ${MSBUILD_ARGS[@]+"${MSBUILD_ARGS[@]}"}
)

echo "Selected SDK version: $SDK_VERSION"
echo "JAVA_HOME: $JAVA_HOME"
echo "Target framework: $TARGET_FRAMEWORK"
echo "Output APK: $OUTPUT_APK_PATH"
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
latest_mtime=0
for apk_path in "${apk_candidates[@]}"; do
    apk_mtime="$(stat -f %m "$apk_path")"
    if [[ "$apk_mtime" -gt "$latest_mtime" ]]; then
        latest_mtime="$apk_mtime"
        APK_SOURCE_PATH="$apk_path"
    fi
done

if [[ -z "$APK_SOURCE_PATH" ]]; then
    echo "Error: no APK was produced under '$PROJECT_DIR/bin/Release/$TARGET_FRAMEWORK'."
    exit 1
fi

mkdir -p "$BINARIES_DIR"
rm -f "$OUTPUT_APK_PATH"
mv "$APK_SOURCE_PATH" "$OUTPUT_APK_PATH"

echo "APK moved to: $OUTPUT_APK_PATH"

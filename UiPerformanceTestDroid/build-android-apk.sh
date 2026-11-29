#!/usr/bin/env bash
set -euo pipefail

print_usage() {
    echo "Usage: $0 [--dry-run]"
    echo
    echo "Builds a Release Android APK for Compose and copies it to:"
    echo "  ../binaries/UI_perf_test-Compose.apk"
}

DRY_RUN=false
for arg in "$@"; do
    case "$arg" in
        --dry-run|-n) DRY_RUN=true ;;
        --help|-h) print_usage; exit 0 ;;
        *)
            echo "Error: unknown argument '$arg'."
            print_usage
            exit 1
            ;;
    esac
done

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BINARIES_DIR="$SCRIPT_DIR/../binaries"
OUTPUT_APK_PATH="$BINARIES_DIR/UI_perf_test-Compose.apk"
RELEASE_DIR="$SCRIPT_DIR/app/build/outputs/apk/release"

# Android Gradle Plugin's JdkImageTransform uses jlink. GraalVM's jlink is incompatible
# with core-for-system-modules.jar, so prefer a standard OpenJDK when GraalVM is active.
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

if [[ ! -x "$SCRIPT_DIR/gradlew" ]]; then
    echo "Error: gradlew not found or not executable in '$SCRIPT_DIR'."
    exit 1
fi

ANDROID_JDK="$(select_android_jdk || true)"
if [[ -z "$ANDROID_JDK" ]]; then
    echo "Error: no compatible JDK found (need OpenJDK/Temurin/Microsoft/Zulu 17+ with jlink)."
    echo "GraalVM cannot be used: AGP JdkImageTransform fails with its jlink."
    exit 1
fi
export JAVA_HOME="$ANDROID_JDK"
export PATH="$JAVA_HOME/bin:$PATH"

BUILD_CMD=(./gradlew :app:assembleRelease)

echo "Project: $SCRIPT_DIR"
echo "JAVA_HOME: $JAVA_HOME"
echo "Output APK: $OUTPUT_APK_PATH"
echo "Command: ${BUILD_CMD[*]}"

if [[ "$DRY_RUN" == true ]]; then
    echo "Dry run enabled; build skipped."
    exit 0
fi

(
    cd "$SCRIPT_DIR"
    "${BUILD_CMD[@]}"
)

shopt -s nullglob
apk_candidates=("$RELEASE_DIR"/app-release*.apk)
shopt -u nullglob

APK_SOURCE_PATH=""
latest_mtime=0
for apk_path in "${apk_candidates[@]}"; do
    # Prefer signed release APK over -unsigned when both exist.
    case "$apk_path" in
        *-unsigned.apk) continue ;;
    esac
    apk_mtime="$(stat -f %m "$apk_path")"
    if [[ "$apk_mtime" -gt "$latest_mtime" ]]; then
        latest_mtime="$apk_mtime"
        APK_SOURCE_PATH="$apk_path"
    fi
done

if [[ -z "$APK_SOURCE_PATH" && ${#apk_candidates[@]} -gt 0 ]]; then
    APK_SOURCE_PATH="${apk_candidates[0]}"
fi

if [[ -z "$APK_SOURCE_PATH" || ! -f "$APK_SOURCE_PATH" ]]; then
    echo "Error: no APK was produced under '$RELEASE_DIR'."
    exit 1
fi

mkdir -p "$BINARIES_DIR"
rm -f "$OUTPUT_APK_PATH"
mv "$APK_SOURCE_PATH" "$OUTPUT_APK_PATH"

echo "APK moved to: $OUTPUT_APK_PATH"

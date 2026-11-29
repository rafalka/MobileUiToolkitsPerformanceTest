#!/usr/bin/env bash
set -euo pipefail

print_usage() {
    echo "Usage: $0 [--dry-run]"
    echo
    echo "Builds a Release Android APK for Flutter and copies it to:"
    echo "  ../binaries/UI_perf_test-Flutter.apk"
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
PROJECT_DIR="$SCRIPT_DIR/ui_performance_test"
BINARIES_DIR="$SCRIPT_DIR/../binaries"
OUTPUT_APK_PATH="$BINARIES_DIR/UI_perf_test-Flutter.apk"
APK_SOURCE_PATH="$PROJECT_DIR/build/app/outputs/flutter-apk/app-release.apk"

# Flutter prefers Android Studio's bundled JDK over JAVA_HOME. Recent Studio JBRs
# (Java 25+) are incompatible with the Gradle 8.x wrapper Flutter ships with.
# Prefer a standard OpenJDK 17–21 (same policy as the Compose/Java build scripts).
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
        # Gradle 8.14 (Flutter Android) supports up through Java 24; keep to LTS 17/21.
        local ver
        ver="$("$home/bin/java" -version 2>&1 | awk -F[\".] '/version/ {print $2; exit}')"
        [[ "$ver" == "17" || "$ver" == "21" ]] || return 1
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

if [[ ! -d "$PROJECT_DIR" ]]; then
    echo "Error: Flutter project not found at '$PROJECT_DIR'."
    exit 1
fi

if ! command -v flutter >/dev/null 2>&1; then
    echo "Error: flutter is not on PATH."
    exit 1
fi

ANDROID_JDK="$(select_android_jdk || true)"
if [[ -z "$ANDROID_JDK" ]]; then
    echo "Error: no compatible JDK found (need OpenJDK/Temurin/Microsoft/Zulu 17 or 21)."
    echo "Android Studio's bundled JDK (e.g. Java 25) is not compatible with Flutter's Gradle 8.x."
    exit 1
fi
export JAVA_HOME="$ANDROID_JDK"
export PATH="$JAVA_HOME/bin:$PATH"

# Pin Flutter's JDK lookup (otherwise Android Studio's JBR wins over JAVA_HOME).
flutter config --jdk-dir="$JAVA_HOME" >/dev/null

BUILD_CMD=(flutter build apk --release)

echo "Flutter: $(flutter --version 2>/dev/null | head -n 1 || echo unknown)"
echo "Project: $PROJECT_DIR"
echo "JAVA_HOME: $JAVA_HOME"
echo "Output APK: $OUTPUT_APK_PATH"
echo "Command: ${BUILD_CMD[*]}"

if [[ "$DRY_RUN" == true ]]; then
    echo "Dry run enabled; build skipped."
    exit 0
fi

(
    cd "$PROJECT_DIR"
    "${BUILD_CMD[@]}"
)

if [[ ! -f "$APK_SOURCE_PATH" ]]; then
    echo "Error: expected APK not found at '$APK_SOURCE_PATH'."
    exit 1
fi

mkdir -p "$BINARIES_DIR"
rm -f "$OUTPUT_APK_PATH"
mv "$APK_SOURCE_PATH" "$OUTPUT_APK_PATH"

echo "APK moved to: $OUTPUT_APK_PATH"

#!/usr/bin/env bash
set -euo pipefail

# Installs the pre-built device-test APK on the booted emulator, launches it, and scrapes the
# harness's result lines from logcat.
#
# Consent, the SDK start, the banner and the ads requested before consent are the hard gates. On the hosted
# runner's google_apis image the full-screen formats load too, but native/native-video do not
# (they need a Play Store image for market:// click resolution), so the full set (SUMMARY_ALL) is
# only enforced when REQUIRE_ALL=true — i.e. against a google_apis_playstore AVD on a self-hosted
# runner.

PKG="com.plugin.admob.devicetests"
TAG="AdMobHarness"
REQUIRE_ALL="${REQUIRE_ALL:-false}"
APK="${APK:?APK env var not set}"
DIAG_DIR="${RUNNER_TEMP:-/tmp}/android-diagnostics"

app_pids() {
  adb logcat -d -b events 2>/dev/null | awk -v pkg="$PKG" '
    / am_proc_start: / { s = $0; sub(/.* am_proc_start: \[/, "", s); split(s, f, ","); if (f[4] == pkg) print f[2] }' | sort -u || true
}

# Dumped whenever the harness produces no usable result. Without this a startup crash is
# invisible: the tag-filtered log below is simply empty and says nothing about why.
dump_diagnostics() {
  echo "===== app process ====="
  adb shell pidof "$PKG" || echo "(app is not running)"
  echo "===== crash buffer ====="
  adb logcat -d -b crash 2>/dev/null || true
  echo "===== app lifecycle events ====="
  adb logcat -d -b events 2>/dev/null | grep -E "am_(proc_start|proc_died|kill|crash|anr|low_memory)|wm_relaunch|configuration_changed|$PKG" | tail -150 || true
  echo "===== app exit info ====="
  adb shell dumpsys activity exit-info "$PKG" 2>/dev/null | head -60 || true
  for pid in $(app_pids); do
    echo "===== app process $pid log ====="
    adb logcat -d -b main,system,crash 2>/dev/null | awk -v pid="$pid" '$3 == pid' | tail -400 || true
  done
  echo "===== last 120 log lines (unfiltered) ====="
  adb logcat -d 2>/dev/null | tail -120 || true
  mkdir -p "$DIAG_DIR"
  adb logcat -d -b all > "$DIAG_DIR/logcat.txt" 2>/dev/null || true
  for tag in data_app_native_crash data_app_crash SYSTEM_TOMBSTONE; do
    adb shell dumpsys -t 60 dropbox --print "$tag" > "$DIAG_DIR/dropbox-$tag.txt" 2>/dev/null || true
  done
  echo "The full logcat and DropBox's crash entries are in the android-diagnostics artifact."
}

echo "Installing $APK"
adb install -r "$APK"

echo "Device: $(adb shell getprop ro.build.fingerprint | tr -d '\r')"
adb shell dumpsys webviewupdate 2>/dev/null | grep -F "Current WebView package" || true

settling=$SECONDS
if out=$(timeout 120 adb shell am wait-for-broadcast-barrier --flush-broadcast-loopers --flush-application-threads 2>&1); then
  echo "Broadcast barrier passed after $((SECONDS - settling))s: $(printf '%s' "$out" | tr -d '\r' | tail -1)"
else
  echo "::notice::Broadcast barrier stopped after $((SECONDS - settling))s: $(printf '%s' "$out" | tr -d '\r' | tail -1)"
fi
if adb shell dumpsys package android 2>/dev/null | grep -F "overlay paths:" >/dev/null; then
  overlays=$SECONDS
  until adb shell dumpsys package "$PKG" 2>/dev/null | grep -F "overlay paths:" >/dev/null; do
    if [ $((SECONDS - overlays)) -ge 60 ]; then
      echo "::notice::$PKG still had no overlay paths $((SECONDS - overlays))s after the broadcast barrier."
      break
    fi
    sleep 1
  done
fi
echo "Settled for $((SECONDS - settling))s after the install."

adb logcat -G 16M || true
adb logcat -c
echo "Launching $PKG"
adb shell monkey -p "$PKG" -c android.intent.category.LAUNCHER 1 >/dev/null

launched=$SECONDS
seen=false
missing=0
while [ "$SECONDS" -lt $((launched + 600)) ]; do
  if adb logcat -d -s "${TAG}:I" | grep -qF "SUMMARY_ALL"; then break; fi
  case "$(adb shell "pidof $PKG >/dev/null && echo up || echo down" 2>/dev/null | tr -d '\r' || true)" in
    up) seen=true; missing=0 ;;
    down) missing=$((missing + 1)) ;;
  esac
  if [ "$missing" -ge 3 ] && { $seen || [ $((SECONDS - launched)) -ge 60 ]; }; then
    echo "$PKG stopped running $((SECONDS - launched))s after launch."
    break
  fi
  sleep 5
done

echo "===== activity relaunches ====="
adb logcat -d -b events 2>/dev/null | grep -F "wm_relaunch" | grep -F "$PKG" || echo "(none)"

echo "===== harness log ====="
adb logcat -d -s "${TAG}:I" || true
echo "======================="

if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
  {
    echo "### Android device-test results"
    echo '```'
    adb logcat -d -s "${TAG}:I" | grep -E "RESULT|SUMMARY" || echo "(no harness output captured)"
    echo '```'
  } >> "$GITHUB_STEP_SUMMARY"
fi

banner=$(adb logcat -d -s "${TAG}:I" | grep -F "SUMMARY_BANNER" | tail -1 || true)
allline=$(adb logcat -d -s "${TAG}:I" | grep -F "SUMMARY_ALL" | tail -1 || true)

echo "banner:  ${banner:-<none>}"
echo "all:     ${allline:-<none>}"

consent=$(adb logcat -d -s "${TAG}:I" | grep -F "format=consent" | tail -1 || true)
if [ -n "$consent" ] && ! echo "$consent" | grep -q "status=PASS"; then
  echo "::error::Automatic consent never completed, so no consent-gated ad can load."
  dump_diagnostics
  exit 1
fi

if [ -z "$banner" ]; then
  echo "::error::Harness did not report a banner result (app crashed or never finished loading)."
  dump_diagnostics
  exit 1
fi

if ! echo "$banner" | grep -q "status=PASS"; then
  echo "::error::Banner ad failed to load against Google's test ad unit."
  dump_diagnostics
  exit 1
fi

sdk=$(adb logcat -d -s "${TAG}:I" | grep -F "format=sdk-initialization " | tail -1 || true)
if ! echo "$sdk" | grep -q "status=PASS"; then
  echo "::error::IMobileAdsService.Initialization didn't complete after consent (sdk-initialization)."
  dump_diagnostics
  exit 1
fi

for check in load-waits-for-consent prepare-before-consent; do
  line=$(adb logcat -d -s "${TAG}:I" | grep -F "format=$check " | tail -1 || true)
  if ! echo "$line" | grep -q "status=PASS"; then
    echo "::error::An ad requested before consent didn't load once consent allowed it ($check)."
    dump_diagnostics
    exit 1
  fi
done

if [ "$REQUIRE_ALL" = "true" ]; then
  if ! echo "$allline" | grep -q "status=PASS"; then
    echo "::error::Not every ad format loaded (require_all_formats=true)."
    exit 1
  fi
fi

echo "Device-test gate passed (banner and ads requested before consent loaded; require_all_formats=$REQUIRE_ALL)."

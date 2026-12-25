#!/usr/bin/env bash
# The iOS export: the game in the iOS simulator, which must pass the smoke runs, and an unsigned .ipa for an iPhone.
# Writes exports/WaitingSimulator.ipa and exports/ios-simulator.png. A phone refuses an unsigned app; whoever
# installs it signs it with their own Apple ID first (README.md).
# Needs a Mac with Xcode, an iOS simulator and the .NET SDK global.json names: Godot exports C# for iOS only on macOS,
# so this one cannot run in the gate image.
set -euo pipefail
cd "$(dirname "$0")"

root=$PWD
work=$(mktemp -d)
simulator=
finish() {
    if [[ -n "$simulator" ]]; then
        xcrun simctl delete "$simulator"
    fi
    rm -rf "$work"
}
trap finish EXIT
mkdir -p exports

# The game's project file names the Godot version, and the gate image the checksum of its export templates. The
# editor's is the one Godot's SHA512-SUMS.txt lists.
version=$(sed -nE 's/.*Sdk="Godot\.NET\.Sdk\/([^"]+)".*/\1/p' game/WaitingSimulator.Game.csproj)
templates_sum=$(grep -oE '[0-9a-f]{128}  /tmp/templates\.tpz' ci/gate.Dockerfile | cut -d ' ' -f 1)
editor_sum=0862c53d7158c7a67f745e2e46f90b68cf5343cbe8b95d6d4333c469e42ca104af9c121d1746a50e5d221a99d09d82ef7016495f8e0d09255842884ed0502795
release=https://github.com/godotengine/godot/releases/download/$version-stable/Godot_v$version-stable_mono

fetch() {
    curl --fail --silent --show-error --location --retry 3 --output "$2" "$1"
    echo "$3  $2" | shasum -a 512 --check --quiet
}

fetch "${release}_macos.universal.zip" "$work/editor.zip" "$editor_sum"
unzip -q "$work/editor.zip" -d "$work"
godot=$work/Godot_mono.app/Contents/MacOS/Godot

templates="$HOME/Library/Application Support/Godot/export_templates/$version.stable.mono"
if [[ ! -f "$templates/ios.zip" ]]; then
    fetch "${release}_export_templates.tpz" "$work/templates.tpz" "$templates_sum"
    mkdir -p "$templates"
    unzip -q -o -j "$work/templates.tpz" templates/ios.zip templates/version.txt -d "$templates"
    rm "$work/templates.tpz"
fi

# Like the other exports (ci/export-in-container.sh): from a copy, restored unlocked, with data/ packed from inside
# the project and a solution beside it.
unset CI
mkdir "$work/src"
rsync -a --exclude bin --exclude obj --exclude .godot --exclude exports ./ "$work/src/"
cd "$work/src"
cp -r data game/data
dotnet new sln --format sln --name WaitingSimulator.Game --output game
dotnet sln game/WaitingSimulator.Game.sln add game/WaitingSimulator.Game.csproj

"$godot" --headless --path game --import

# The preset stops at the Xcode project, since Godot would go on to sign it. Godot reports a failed export in its log
# and still exits 0, so the export is checked by the file it should write.
mkdir "$work/xcode"
"$godot" --headless --path game --export-debug iOS "$work/xcode/WaitingSimulator.ipa"
test -d "$work/xcode/WaitingSimulator.xcodeproj"

build() {
    xcodebuild -quiet -project "$work/xcode/WaitingSimulator.xcodeproj" -scheme WaitingSimulator -configuration Debug \
        -sdk "$1" -destination "generic/platform=$2" -derivedDataPath "$work/build" CODE_SIGNING_ALLOWED=NO build
}

build iphonesimulator "iOS Simulator"
app=$work/build/Build/Products/Debug-iphonesimulator/WaitingSimulator.app
bundle=$(plutil -extract CFBundleIdentifier raw "$app/Info.plist")
simulator=$(xcrun simctl create waitingsim-export "iPhone 17")
xcrun simctl bootstatus "$simulator" -b
xcrun simctl install "$simulator" "$app"

# An iOS app does not quit itself, so a smoke run passes when the client logs that it is ready, before the deadline.
smoke() {
    local log=$work/smoke.log
    xcrun simctl launch --console-pty --terminate-running-process "$simulator" "$bundle" -- --smoke "$@" > "$log" 2>&1 &
    local launch=$!
    for _ in $(seq 120); do
        if grep -q "Client ready" "$log"; then
            break
        fi
        sleep 1
    done
    xcrun simctl terminate "$simulator" "$bundle" || true
    wait "$launch" || true
    cat "$log"
    grep -q "Client ready" "$log"
}

smoke
smoke --level deli-counter
xcrun simctl launch "$simulator" "$bundle" -- --level post-office
sleep 15
xcrun simctl io "$simulator" screenshot "$root/exports/ios-simulator.png"

build iphoneos iOS
mkdir "$work/Payload"
cp -R "$work/build/Build/Products/Debug-iphoneos/WaitingSimulator.app" "$work/Payload/"
rm -f "$root/exports/WaitingSimulator.ipa"
(cd "$work" && zip -q -r -y "$root/exports/WaitingSimulator.ipa" Payload)
echo "export: wrote exports/WaitingSimulator.ipa"

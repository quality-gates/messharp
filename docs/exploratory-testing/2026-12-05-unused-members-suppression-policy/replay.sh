#!/bin/sh
# Replays the pass. Run from the repository root after:
#   scripts/dotnet.sh restore --locked-mode
#   scripts/dotnet.sh build -c Release --no-restore
# Writes <name>.out (stdout and stderr) and <name>.exit into the directory given
# as $1 (default: .explore-replay).
root=$(pwd)
here=docs/exploratory-testing/2026-12-05-unused-members-suppression-policy
out=${1:-.explore-replay}
mkdir -p "$out"
run() {
    name=$1
    shift
    "$root/scripts/dotnet.sh" src/MessSharp/bin/Release/net8.0/messharp.dll "$@" >"$out/$name.out" 2>&1
    echo $? >"$out/$name.exit"
}
f=$here/fixtures
run generic "$f/generic" text unusedcode --only UnusedPrivateMethod
run entry "$f/entry" text unusedcode --only UnusedPrivateMethod
run control "$f/control" text unusedcode --only UnusedPrivateMethod
run gaps "$f/gaps" text cleancode,unusedcode --strict
run idioms "$f/idioms" text csharp,opinionated
run suppression "$f/suppression" text csharp,opinionated
run suppression-strict "$f/suppression" text csharp,opinionated --strict
run policy "$f/policy/src" text "$f/policy/team.xml"
run policy-two "$f/policy/src" text "$f/policy/team.xml,$f/policy/second.xml"
run policy-warn "$f/policy/src/A & B.cs" text "csharp,$f/policy/team.xml" --verbose
run policy-bad-value "$f/policy/src/A & B.cs" text "$f/policy/bad-value.xml"
run policy-only-typo "$f/policy/src/Z.cs" text "$f/policy/team.xml" --only NoSuchRule
run policy-ignore-exits "$f/policy/src" text "$f/policy/team.xml" --ignore-errors-on-exit --ignore-violations-on-exit
run policy-property-typo "$f/policy/src/A & B.cs" text "$f/policy/property-typo.xml"
run policy-exclude-typo "$f/policy/src/A & B.cs" text "$f/policy/exclude-typo.xml"
run policy-bad-priority "$f/policy/src/Z.cs" text "$f/policy/team.xml" --minimumpriority abc
run policy-missing-path "$f/policy/missing" text "$f/policy/team.xml"
run policy-duplicate-path "$f/policy/src/Z.cs,$f/policy/src/Z.cs" text "$f/policy/team.xml"
run policy-reportfile-dir "$f/policy/src/Z.cs" text "$f/policy/team.xml" --reportfile "$f/policy/src"
for fmt in json xml html checkstyle sarif gitlab github ansi; do
    run "reportfile-$fmt-log" "$f/policy/src" "$fmt" "$f/policy/team.xml" --reportfile "$out/reportfile-$fmt.report"
done
for fmt in json xml html checkstyle sarif gitlab github ansi; do
    run "report-$fmt" "$f/policy/src" "$fmt" "$f/policy/team.xml"
done

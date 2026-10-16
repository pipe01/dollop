#!/usr/bin/env bash
# add_derive.sh - add derive trait(s) to every enum in a Rust file.
#
# Usage:
#   add_derive.sh [-i] TRAIT[,TRAIT...] FILE...
#
# Examples:
#   add_derive.sh Debug src/model.rs              # print result to stdout
#   add_derive.sh -i Debug,Clone src/model.rs     # edit the file in place
#   add_derive.sh -i serde::Serialize src/*.rs
#
# Behavior:
#   - If the enum already has a derive that includes the trait, it is left alone.
#   - If it has a single-line #[derive(...)], the missing traits are appended to it.
#   - Otherwise a new #[derive(...)] line is inserted directly above the enum.
#   - Works with pub / pub(crate) enums, indentation, doc comments and other
#     attributes above the enum, and multi-line derives.

set -euo pipefail

usage() {
    echo "Usage: ${0##*/} [-i] TRAIT[,TRAIT...] FILE..." >&2
    exit 1
}

inplace=0
if [[ "${1:-}" == "-i" ]]; then
    inplace=1
    shift
fi

[[ $# -ge 2 ]] || usage
traits="$1"
shift

AWK_PROG='
function cnt(s, ch,    c, i) {
    c = 0
    for (i = 1; i <= length(s); i++) if (substr(s, i, 1) == ch) c++
    return c
}

function flush(    i) {
    for (i = 1; i <= n; i++) print buf[i]
    n = 0
}

function process_enum(line,    i, k, joined, miss, re, found, ind) {
    joined = ""
    for (i = 1; i <= n; i++) joined = joined " " buf[i]

    miss = ""
    for (k = 1; k <= nt; k++) {
        re = "derive\\((|[^)]*[^A-Za-z0-9_])" T[k] "([^A-Za-z0-9_]|$)"
        if (joined !~ re) miss = (miss == "" ? T[k] : miss ", " T[k])
    }

    if (miss == "") { flush(); print line; return }

    found = 0
    for (i = 1; i <= n; i++) {
        if (buf[i] ~ /#\[derive\(.*\)\]/) { found = i; break }
    }

    if (found) {
        if (buf[found] ~ /derive\([ \t]*\)\]/)
            sub(/\([ \t]*\)\]/, "(" miss ")]", buf[found])
        else if (buf[found] ~ /,[ \t]*\)\]/)
            sub(/,[ \t]*\)\]/, ", " miss ")]", buf[found])
        else
            sub(/\)\]/, ", " miss ")]", buf[found])
        flush()
        print line
    } else {
        match(line, /^[ \t]*/)
        ind = substr(line, 1, RLENGTH)
        flush()
        print ind "#[derive(" miss ")]"
        print line
    }
}

BEGIN {
    nt = split(traits, T, ",")
    for (k = 1; k <= nt; k++) gsub(/[ \t]/, "", T[k])
    n = 0
    depth = 0
}

{
    line = $0

    # continuation of a multi-line attribute
    if (depth > 0) {
        buf[++n] = line
        depth += cnt(line, "[") - cnt(line, "]")
        next
    }

    # start of an outer attribute: #[...]
    if (line ~ /^[ \t]*#\[/) {
        buf[++n] = line
        depth = cnt(line, "[") - cnt(line, "]")
        next
    }

    # comments / doc comments directly above an item
    if (line ~ /^[ \t]*\/\//) {
        buf[++n] = line
        next
    }

    # the enum itself
    if (line ~ /^[ \t]*(pub(\([^)]*\))?[ \t]+)?enum[ \t]+[A-Za-z_]/) {
        process_enum(line)
        next
    }

    flush()
    print line
}

END { flush() }
'

for f in "$@"; do
    if [[ ! -f "$f" && "$f" != /dev/stdin ]]; then
        echo "error: not a file: $f" >&2
        exit 1
    fi

    if [[ $inplace -eq 1 ]]; then
        tmp="$(mktemp)"
        trap 'rm -f "$tmp"' EXIT
        awk -v traits="$traits" "$AWK_PROG" "$f" > "$tmp"
        cat "$tmp" > "$f"   # keeps the original file's permissions
        rm -f "$tmp"
    else
        awk -v traits="$traits" "$AWK_PROG" "$f"
    fi
done

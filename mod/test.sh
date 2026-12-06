#!/bin/sh
# Run the tests (tests/): exports the shipped tree first, since the tests solve it.
set -e
cd "$(dirname "$0")"
(cd ../tools && uv run -q export_mod.py ../mod/unlocktree.json)
dotnet test tests -nologo -v q "$@"

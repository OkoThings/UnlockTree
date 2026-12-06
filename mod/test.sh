#!/bin/sh
# Run the tests (tests/). The tree they check is tests/fixtures/tree.json, a tree built in game: with DevMode on,
# the mod writes it to BepInEx/config/unlocktree.tree.json (names stripped by tests/fixtures/strip.py).
set -e
cd "$(dirname "$0")"
dotnet test tests -nologo -v q "$@"

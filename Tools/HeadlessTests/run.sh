#!/usr/bin/env bash
# Runs the game rules against stub Unity types. Needs PowerShell 7, which ships the compiler.
exec pwsh -NoProfile -File "$(dirname "${BASH_SOURCE[0]}")/run.ps1"

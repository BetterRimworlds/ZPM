# Performance Fix Plan: zpm-stargate-on-grid-per-tick-scan

- **Target Mod:** Archotech ZPM (`HopeSeekr.BetterRimworlds.ZPM`)
- **Git Branch:** `autonomo-zpm-stargate-on-grid-per-tick-scan`
- **Severity:** MEDIUM
- **Detected At (UTC):** 2026-12-17 20:42:26
- **Capture Tier:** 30s/10k
- **Measured Impact:** ~1.2% main-thread (510.0ms incl, 507.0ms self), 0.03% all-threads, 20058 calls
- **Code Location:** `Source/Comp_ZPMBattery.cs:L98-L121`

## Problem Summary

CompZPMBattery.CompTick() calls StargateOnGrid() twice every tick, and each call linearly scans PowerNet.transmitters, batteryComps, and powerComps for a Stargate defName, costing 507ms self time across 20,058 calls.

## Proposed Optimization

Cache the StargateOnGrid() result per PowerNet/periodic interval (e.g., every 60-250 ticks or until PowerNet changes) and pass the cached bool into HandleDarkEnergyMechanics() instead of re-scanning all PowerNet lists twice per tick.

## Verification Criteria

1. Minimal, safe code change adhering to repository conventions (`AGENTS.md` if present).
2. `./build.sh` succeeds with 0 errors and stages updated assemblies into `/rimworld/1.7-steam/Mods/`.
3. No behavioral regressions; measurable reduction in CPU time and/or GC allocations on the test savegame.

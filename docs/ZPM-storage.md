# ZPM storage and Dark Energy

How the Archotech ZPM stores grid surplus, scales charge efficiency, and converts Dark Energy into electricity.

## Why this changed

The old model made power too easy:

| Piece | Old | New |
|---|---|---|
| Charge efficiency | Flat **150%** (1 Wd in → 1.5 Wd stored) | XML **100%** (1 Wd in → 1 Wd stored). Inspect still shows Dark Energy fill as 0.1%–100%. |
| Dark Energy cap | `storedEnergyMax × 1.25` → **31,250** | `storedEnergyMax × 2` → **50,000** |
| Dark Energy gain | `+100` every rare tick while the grid had surplus | **10× each whole Wd kept** (2% of incoming, integer steps) |
| DE → electricity | While battery **&lt; 75%** (~18,750 Wd) | While battery **&lt; 50%** (stops at 12,500 Wd) |

The 75% auto-convert is what filled the battery for free below ~18,000 Wd. That path no longer runs above 50%.

## Formulas

Battery capacity is `storedEnergyMax` (25,000 Wd on `ArchotechZPM`).

```
maxDarkEnergy = ceil(storedEnergyMax * 2)          // 50,000
t             = clamp(darkEnergyReserve / maxDarkEnergy, 0, 1)
efficiency    = lerp(0.001, 1.0, t)                // 0.1% empty → 100% full
```

XML `<efficiency>` is **1.0** so `AmountCanAccept` is remaining capacity. `CompPowerBattery.AddEnergy` is **not virtual**, so `CompTick` reverts the vanilla dump, keeps 2% in a pending buffer, and commits whole Wd (+ 10× Dark Energy) when the buffer crosses 1. `CompProperties.efficiency` is never written at runtime (the def is shared by every ZPM).

The building uses `tickerType` **Normal** so `CompTick` actually runs (Rare-ticked buildings never call `CompTick`). Dark Energy → electricity runs continuously each tick; only the unroofed-discharge check runs every 250 ticks via `IsHashIntervalTick(250)`.

Starting Dark Energy is **7,500**.

## Lore-depleted ZPMs

`CompPowerBattery.SetStoredEnergyPct(0)` zeros stored watt-days only. It leaves `darkEnergyReserve` at its current value (7,500 on a fresh spawn), so the cell immediately starts converting Dark Energy into stored watts and is **not** lore-depleted.

Call `CompZPMBattery.SetFullyDepleted()` to zero stored energy, `darkEnergyReserve`, and `pendingStoredEnergy`. Default spawn behavior is unchanged: new ZPMs still start at 7,500 Dark Energy unless a caller depletes them.

`darkEnergyReserve` is a `float`. Power-net charges are ~`watts / 60,000` Wd per tick; an `int` would truncate Dark Energy gain to zero.

## Charging (grid surplus)

Each tick, the power net may deliver `gained` Wd into **this** ZPM. Vanilla would keep all of it (a 25,000 Wd bar fills in minutes on a large surplus). Instead:

```
pending     += gained * 0.02          // keep 2% of incoming
DrawPower(gained)                     // undo the vanilla 1:1 dump
when pending >= 1:
    battery    += floor(pending)      // whole Wd only
    darkEnergy += floor(pending) * 10 // whole DE, 10× the battery step
```

Inspect shows integers (`F0`). The two bars jump together: `+1 Wd` and `+10` Dark Energy.

| Power into this ZPM | Time per +1 Wd / +10 DE | Battery to 25,000 | DE to 50,000 |
|---|---|---|---|
| 1,000 W | ~50 s | ~14 days | ~7 days from empty |
| 10,000 W | ~5 s | ~1.4 days | ~17 hours from empty |

If the ZPM is full, `gained` is 0 and both hold. Consumption (`DrawPower` to the colony) is 1:1, no extra Dark Energy.

## Converting Dark Energy to electricity

Each normal tick:

- Only if the grid has **no surplus** (otherwise DE would be drained faster than it can accumulate)
- Only if `StoredEnergy < 50%` of `storedEnergyMax`
- Consume up to **4** Dark Energy → **40** Wd, at **10 Wd per DE**
- Never overshoot the 50% line (consume `min(4, room-to-50% / 10, remaining DE)`)
- Uses a raw add: **no** efficiency multiply, **no** extra Dark Energy from the convert

This is emergency top-up when the grid is hungry, not a free path through the old 18 kW band.

## Saves

On spawn (including load), `maxDarkEnergy` is always recomputed as `2 × storedEnergyMax`. Older saves that stored 31,250 keep their absolute Dark Energy (31,250 / 50,000 → ~62.5% efficiency). Values above the new cap are clamped.

## Implementation notes

- **Raw add** (`AddEnergyRaw`) is used for Stargate short-circuit refunds and for DE → electricity. Both must restore exact watt-days, and they run so that `ApplyIncomingDarkEnergy` does not treat them as grid surplus.
- DE discharge is handled from the normal per-tick path at up to 4 DE (40 Wd) per tick; it is bounded by remaining DE and room to the 50% stored-energy line.
- Inspect pane shows live efficiency (one decimal) plus `Dark Energy Reserve: current / max`. It does not print XML 100%.
- A low-Dark-Energy ZPM fills slowly and can keep eating grid surplus (vanilla batteries already fill in list order). Disconnect it if other batteries need the charge first.

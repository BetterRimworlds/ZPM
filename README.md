# Rimworld ZPM (Zero-Point Module)

The Archotech ZPM slowly converts Dark Energy into electricity, for free, but has an outsided capacity of 20,000 Watts.
It also steadily draws power from the Zero-Point Energy Field and stores it a highly charged pocket of subspace.

It is capable of powering an entire settlement for days on end..

![Archotech ZPM](https://raw.githubusercontent.com/BetterRimworlds/ZPM/master/ZPM/About/Preview.png)

**ALERT: The transdimensional conduits of the ZPM can have *devastating* consequences for all higher lifeforms on the map!** 
        
It is highly recommended that you do not allow it to get above 75% full capacity.

Non Steam Downloads and GitHub Repositories of this mod is available at: https://github.com/BetterRimworlds/Archotech-ZPM/

If you already have the BetterRimworld's Stargate mod, you will be able to research how to build your own ZPMs, at a considerable
cost. See https://github.com/BetterRimworlds/Rimworld-Stargate

Want your pawns to live forever young and healthy? Check out BetterRimworld's Cryogenesis:
https://github.com/BetterRimworlds/CryoRegenesis

---

**Warning:** The ZPM manipulates the very fundamental basis of the space/time reality construct. Use it at your own risk!

Because of this there may be adverse effects. The main danger that you *will* experience, at about once every 3-5 years, 
is that if the Dark Energy Reserve gets above 80%, you are at risk for a huge *explosion* anywhere along the connected grid.
If the explosion occurs inside, it will usually instantly kill any pawn within 5-6 tiles and, at full 25,000+25,000 capacitance,
ignite a fireball of about 10-15 tiles in diameter, instantly raising indoor tempatures to > 2,000 F and igniting everything --
and everyone -- in the vicinity. Fire poppers are mandatory.

When used in conjunction with the Stargate, you will NOT need to wait to charge the Stargate (~20,000 kW), and in the future,
it will also allow intergalactic wormhole travel (e.g., across our Internet).

## Dangers of Unroofed ZPMs

An unroofed ZPM will **catastrophically discharge** vast amounts of electricity at random intervals.

The ZPM’s delicate Zero-Point Field quantum matrix depends on a sealed, low‑pressure environment.
Exposing it to atmospheric gases and charged particles destabilizes the resonance patterns that confine
the Dark Energy, causing the field to flicker and fail.

The Ancients housed ZPMs deep within shielded vaults to maintain vacuum integrity, block ionizing radiation,
and prevent air‑borne contaminants from degrading the containment field — ensuring stable, long‑term operation.

### Risks of Open Atmospheric Exposure

* High chance of induced flashstorm incidence.
* Medium chance of induced intense and long-lasting solar flares (Mininum: 8 hours || Maxium: 1,048 hours (43.7 days) || Mean: 22 days).
* Low chance of catastrophic electrical discharges. 

---

This mod also adds an Artifacts Orbital Trade Ship, which specializes in Archotech of all kinds, including previously 
non-buyable
artifacts, such as the Venometric Battery (which also sucks 1,000 w from the Zero-Point Field).

---

The Zero-Point Energy Field is very real. Please see https://en.wikipedia.org/wiki/Zero-point_energy for more.

## Better Rimworlds Stargate Mods

1. [**Stargate**](https://github.com/BetterRimworlds/Stargate) — Send Pawns and Items to other Savegames on the same computer.
2. [**DeMaterializer**](https://github.com/BetterRimworlds/DeMaterializer) — Teleport and Store pawns and things in quantum storage.
3. [**CryoRegenesis**](https://github.com/BetterRimworlds/CryoRegenesis) — Forever Young Glittertech (a Rimworld take on the Goa'uld Sarcophagus).
4. [**ZPM**](https://github.com/BetterRimworlds/ZPM) — Build your own or buy an Archotech Zero-Point Module (Stargate Atlantis).
5. [**ZatGun**](https://github.com/BetterRimworlds/ZatGun) — An actual Zat'nik'tel, from the Stargate Universe. One shot stuns. Two shots kills.

## Other Better Rimworlds Mods

1. [**WakeUp Implant**](https://github.com/BetterRimworlds/WakeUpImplant) — Installs a brain implant that gives the effects of a permanent wakeup high.
2. [**Uplifted Animals**](https://github.com/BetterRimworlds/UpliftedAnimals) — Upgrade animals to sentience and they can help more around the base.
3. [**Savegame Shrinker**]() — Cleans up unnecessary data from long-running Savegames.

## Change Log

### v2.3.0

* **[2026-12-23 08:33:12 -05]** Fixed NullReferenceException and invisible sprite on minified ZPMs.
* **[2026-12-21 19:42:00 -05]** Added project agent notes in AGENTS.md adapted from PoluxKeeper.
* **[2026-12-21 19:13:00 -05]** Removed CompProperties_Flickable from ArchotechZPM.
* **[2026-12-21 18:59:00 -05]** Suppressed ShortCircuit incidents only on Stargate-stabilized ZPM grids.
* **[2026-12-17 15:58:46 -05]** Cache StargateOnGrid result to avoid per-tick PowerNet scans
* **[2026-10-26 04:45:45 -05]** Synchronize ZPM reserves with accelerating power depletion
* **[2026-10-26 04:38:57 -05]** Add RimWorld 1.7 build target and simplify build script
* **[2026-09-06 08:12:01 -05]** Restore 100% ZPM charge efficiency with normal ticking and document storage model


### v2.2.0

* **[2026-07-03 13:37:09 COT]** Disable the huge ZPM explosions if a Stargate is on the same power grid.

### v2.1.0

* **[2026COT-22 07:33:26 COT]** Fixed a bug in the calculation of induced solar flare duration.
* **[2025-07-28 19:16:30 COT]** Improved all of the language translations.

### v2.0.0

* **[2025-07-26 05:12:29 CDT]** Added a field manual notice of the dangers of unroofed ZPMs. HEAD -> v2.x
* **[2025-07-26 04:39:40 CDT]** An unroofed ZPM will now induce flashstorms.
* **[2025-07-25 07:46:34 CDT]** An unroofed ZPM will now induce intense solar flares.
* **[2025-07-25 07:08:35 CDT]** An unroofed ZPM now will **catastrophically discharge** vast amounts of electricity at random intervals.
* **[2025-07-24 19:26:16 CDT]** Moved all of the dark energy code to Comp_ZPMBattery.
* **[2025-07-24 13:17:39 CDT]** Removed some XML interferring with other mods.
* **[2025-07-23 06:15:32 CDT]** Ported to C# v10.
* **[2025-07-26 07:09:24 CDT]** Added translations for Dutch, French, German, Italian, Spanish, and Spanish (Latin America).
* **[2025-07-26 07:16:20 CDT]** Added translations for Danish, Polish, Greek, Romanian, and Turkish.
* **[2025-07-26 07:23:14 CDT]** Added translations for Ukrainian and Russian.
* **[2025-07-26 07:29:00 CDT]** Added translations for Chinese (Simplified), Chinese (Traditional), Korean, Japanese, and Vietnamese.
* **[2025-07-26 07:35:45 CDT]** Added translations for Czech, Slovak, Estonian, and Hungarian.
* **[2025-07-26 07:38:05 CDT]** Added translations for Finnish, Norwegian, and Swedish

Older can be found inside the [CHANGELOG.md](CHANGELOG.md).

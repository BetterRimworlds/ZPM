// ==== Source/Comp_ZPMBattery.cs ====
/*
 * This file is part of ZPM, a Better Rimworlds Project.
 *
 * Copyright © 2025 Theodore R. Smith
 * Author: Theodore R. Smith <hopeseekr@gmail.com>
 *   GPG Fingerprint: D8EA 6E4D 5952 159D 7759  2BB4 EEB6 CE72 F441 EC41
 *   https://github.com/BetterRimworlds/ZPM
 *
 * This file is licensed under the Creative Commons No-Derivations v4.0 License.
 * Most rights are reserved.
 */

using RimWorld;
using UnityEngine;
using Verse;

namespace BetterRimworlds.ZPM;

// Custom CompProperties for the ZPM battery
public class CompProperties_ZPMBattery : CompProperties_Battery
{
    public float exposedDischargeMultiplier = 22f;

    public CompProperties_ZPMBattery()
    {
        compClass = typeof(CompZPMBattery);
    }
}

// Custom battery component for ZPM
public class CompZPMBattery : CompPowerBattery
{
    private CompProperties_ZPMBattery ZPMProps => (CompProperties_ZPMBattery)props;
    private int lastUnroofWarningTick;

    private const float MinEfficiency = 0.001f; // 0.1% when Dark Energy is empty
    private const float DarkEnergyToWattRatio = 10f; // 1 DE converts into 10 Wd
    // At 25,000 Wd, idle drain rises from 25 W to 475 W over 100 days.
    private const float InitialIdleDrainWatts = 25f;
    private const float FinalIdleDrainWatts = 475f;

    private float darkEnergyReserve = 7500f; // Starting dark energy reserve
    private int maxDarkEnergy = -1; // Recalculated from storedEnergyMax on spawn
    private float pendingStoredEnergy;

    // Tracks StoredEnergy across ticks so a vanilla ShortCircuit drain can be
    // refunded while a Stargate stabilizes the grid. -1 = uninitialized.
    private float lastStoredEnergy = -1f;

    // Cache for StargateOnGrid() to avoid scanning all PowerNet lists every tick.
    private const int StargateCacheIntervalTicks = 250;
    private PowerNet? cachedStargateNet;
    private int cachedTransmitterCount = -1;
    private int cachedBatteryCount = -1;
    private int cachedPowerCompCount = -1;
    private int cachedStargateTick = -1;
    private bool cachedStargateOnGrid;

    public float CurrentEfficiency
    {
        get
        {
            if (maxDarkEnergy <= 0)
            {
                return MinEfficiency;
            }

            float t = Mathf.Clamp01(darkEnergyReserve / maxDarkEnergy);
            return Mathf.Lerp(MinEfficiency, 1f, t);
        }
    }

    public override void Initialize(CompProperties props)
    {
        base.Initialize(props);
        RecalculateMaxDarkEnergy();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        RecalculateMaxDarkEnergy();
    }

    private void RecalculateMaxDarkEnergy()
    {
        // Dark Energy cap is 2× battery watt-days (25,000 → 50,000). Always
        // recompute so older saves that stored 1.25× (31,250) pick up the new max,
        // and unspawned/minified ZPMs have a valid cap before SpawnSetup runs.
        maxDarkEnergy = (int)Math.Ceiling(Props.storedEnergyMax * 2f);
        if (darkEnergyReserve > maxDarkEnergy)
        {
            darkEnergyReserve = maxDarkEnergy;
        }
    }

    // Zeros stored watt-days AND the Dark Energy reserve. CompPowerBattery.SetStoredEnergyPct(0)
    // only empties the battery bar; the default 7,500 DE would immediately start converting
    // into stored watts, so that call is not lore-depleted. Spawn defaults are unchanged.
    public void SetFullyDepleted()
    {
        if (StoredEnergy > 0f)
        {
            DrawPower(StoredEnergy);
        }

        darkEnergyReserve = 0f;
        pendingStoredEnergy = 0f;
        // CompTick refunds large StoredEnergy drops while a Stargate is on the grid.
        // Pin the snapshot so this drain is not treated as a short-circuit.
        lastStoredEnergy = StoredEnergy;
    }

    internal static bool HasStargateOnNet(PowerNet net)
    {
        for (int i = 0; i < net.transmitters.Count; i++)
        {
            if (net.transmitters[i]?.parent?.def?.defName == "Stargate")
            {
                return true;
            }
        }

        for (int i = 0; i < net.batteryComps.Count; i++)
        {
            if (net.batteryComps[i]?.parent?.def?.defName == "Stargate")
            {
                return true;
            }
        }

        for (int i = 0; i < net.powerComps.Count; i++)
        {
            if (net.powerComps[i]?.parent?.def?.defName == "Stargate")
            {
                return true;
            }
        }

        return false;
    }

    // A Stargate anywhere on the same PowerNet stabilizes the ZPM.
    // It suppresses the dark-energy mechanics and the normal battery
    // short-circuit discharge, but NOT the exposed-to-air discharge.
    private bool StargateOnGrid()
    {
        PowerNet net = PowerNet;
        if (net == null)
        {
            cachedStargateNet = null;
            cachedStargateOnGrid = false;
            return false;
        }

        int now = Find.TickManager.TicksGame;
        int transmitterCount = net.transmitters.Count;
        int batteryCount = net.batteryComps.Count;
        int powerCompCount = net.powerComps.Count;

        if (ReferenceEquals(net, cachedStargateNet)
            && transmitterCount == cachedTransmitterCount
            && batteryCount == cachedBatteryCount
            && powerCompCount == cachedPowerCompCount
            && cachedStargateTick >= 0
            && now - cachedStargateTick < StargateCacheIntervalTicks)
        {
            return cachedStargateOnGrid;
        }

        bool found = HasStargateOnNet(net);

        cachedStargateNet = net;
        cachedTransmitterCount = transmitterCount;
        cachedBatteryCount = batteryCount;
        cachedPowerCompCount = powerCompCount;
        cachedStargateTick = now;
        cachedStargateOnGrid = found;
        return found;
    }

    private bool detectSolarFlare()
    {
        var solarFlareDef = IncidentDefOf.SolarFlare.gameCondition;
        bool isSolarFlare = Find.World.GameConditionManager.ConditionIsActive(solarFlareDef);

        return isSolarFlare;
    }

    public override void CompTick()
    {
        base.CompTick();

        // Refund guard: RimWorld's vanilla ShortCircuit incident drains battery
        // energy externally and we can't cancel it without Harmony. Instead, while
        // a Stargate stabilizes the grid, we detect an unexplained large drop in
        // StoredEnergy between ticks and refund it — so the ZPM can't be drained
        // (and therefore can't feed a meaningful short-circuit explosion).
        //
        // NOTE: this deliberately does NOT run when the ZPM is exposed to the sky,
        // so the exposed-to-air discharge (which legitimately drains the battery)
        // is never refunded.
        if (lastStoredEnergy < 0f)
        {
            lastStoredEnergy = StoredEnergy;
            return;
        }

        bool isRoofed = parent.Spawned && parent.Map != null && parent.Map.roofGrid.Roofed(parent.Position);
        bool stargateOnGrid = StargateOnGrid();

        if (stargateOnGrid && isRoofed)
        {
            float drop = lastStoredEnergy - StoredEnergy;

            // Only refund sudden, large drops (short-circuit / external drain),
            // not the small ordinary tick-to-tick consumption of the grid.
            // A vanilla short-circuit zeroes the battery, so anything above a
            // modest threshold is treated as an external drain to reverse.
            float threshold = Props.storedEnergyMax * 0.10f;
            if (drop > threshold)
            {
                AddEnergyRaw(drop);
                lastStoredEnergy = StoredEnergy;
            }
        }

        // CompPowerBattery.AddEnergy is not virtual; PowerNet already stored the
        // incoming watt-days at XML efficiency 1.0. Re-scale that dump to
        // CurrentEfficiency (vanilla battery rules) and bank 10× as Dark Energy.
        ApplyIncomingDarkEnergy();

        // Both reserves discharge together; exposure retains its 250-tick cadence.
        HandleDarkEnergyMechanics(1, stargateOnGrid);

        if (parent.IsHashIntervalTick(250))
        {
            CheckExposedDischarge();
        }

        lastStoredEnergy = StoredEnergy;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();

        // Fallback if the def is still Rare-ticked.
        if (lastStoredEnergy < 0f) lastStoredEnergy = StoredEnergy;
        HandleDarkEnergyMechanics(250);
        CheckExposedDischarge();
        lastStoredEnergy = StoredEnergy;
    }

    // Adds watt-days to the battery without applying CurrentEfficiency or
    // siphoning Dark Energy. Used for DE conversion and short-circuit refunds.
    private void AddEnergyRaw(float wattDays)
    {
        if (wattDays <= 0f)
        {
            return;
        }

        float xmlEfficiency = Props.efficiency;
        if (xmlEfficiency <= 0f)
        {
            xmlEfficiency = 1f;
        }

        // AddEnergy multiplies by XML efficiency; divide first so the stored
        // amount is exactly wattDays when XML efficiency is 1.0.
        AddEnergy(wattDays / xmlEfficiency);
    }

    private void ApplyIncomingDarkEnergy()
    {
        float gained = StoredEnergy - lastStoredEnergy;
        if (gained <= 0f)
        {
            return;
        }

        // PowerNet already dumped `gained` at XML efficiency 1.0. A normal
        // battery would have stored gained × efficiency, so draw back the
        // wasted slice. At 100% this is a no-op and the bar ticks like vanilla.
        float keep = gained * CurrentEfficiency;
        float waste = gained - keep;
        if (waste > 0f)
        {
            DrawPower(Mathf.Min(waste, StoredEnergy));
        }

        AddDarkEnergy(keep * DarkEnergyToWattRatio);
    }

    private void AddDarkEnergy(float amount)
    {
        if (amount <= 0f || maxDarkEnergy <= 0)
        {
            return;
        }

        darkEnergyReserve = Mathf.Min(maxDarkEnergy, darkEnergyReserve + amount);
    }

    private void HandleDarkEnergyMechanics(int elapsedTicks = 1, bool? stargateOnGrid = null)
    {
        if (darkEnergyReserve > maxDarkEnergy)
        {
            darkEnergyReserve = maxDarkEnergy;
        }

        if (stargateOnGrid ?? StargateOnGrid()) return;

        float beforeDrain = Mathf.Max(StoredEnergy, lastStoredEnergy);
        float surplusWd = PowerNet != null ? PowerNet.CurrentEnergyGainRate() : 0f;
        if (surplusWd <= 0f && StoredEnergy > 0f && Props.storedEnergyMax > 0f)
        {
            float consumedFraction = 1f - Mathf.Clamp01(StoredEnergy / Props.storedEnergyMax);
            float rateSquaredRange = FinalIdleDrainWatts * FinalIdleDrainWatts
                - InitialIdleDrainWatts * InitialIdleDrainWatts;
            double watts = Math.Sqrt(InitialIdleDrainWatts * InitialIdleDrainWatts
                + rateSquaredRange * consumedFraction);
            double days = elapsedTicks / 60000.0;
            float loss = (float)(watts * days
                + rateSquaredRange * days * days / (4.0 * Props.storedEnergyMax));
            // Accumulate sub-float-resolution losses at high stored energy.
            pendingStoredEnergy += loss;
            if (pendingStoredEnergy >= 0.01f || pendingStoredEnergy >= StoredEnergy)
            {
                DrawPower(Mathf.Min(pendingStoredEnergy, StoredEnergy));
                pendingStoredEnergy = 0f;
            }
        }

        // Match the fractional electrical loss, including ordinary grid consumption.
        // Never refill the electrical reserve from DE or force old saves to full DE.
        if (beforeDrain > 0f && StoredEnergy < beforeDrain)
        {
            darkEnergyReserve *= Mathf.Clamp01(StoredEnergy / beforeDrain);
        }
    }

    private void CheckExposedDischarge()
    {
        // Only check if spawned on a map, charged, and can potentially discharge.
        // Minified/carried ZPMs are unspawned (parent.Map is null).
        if (!parent.Spawned || parent.Map == null || StoredEnergy <= 0f) return;

        bool isRoofed = parent.Map.roofGrid.Roofed(parent.Position);

        if (!isRoofed)
        {
            // Calculate base discharge chance (you may need to adjust this value)
            float baseDischargeChance = 0.00005f;
            float exposedDischargeChance = baseDischargeChance * ZPMProps.exposedDischargeMultiplier;
            float inducedSolarFlareChance = 0.00025f;
            float inducedFlashStormChance = 0.0025f;

            if (Find.TickManager.TicksGame - this.lastUnroofWarningTick >= 2500 * 6)
            {
                Messages.Message("BRW.ZPM.Discharge.Warning".Translate(parent.LabelShort), MessageTypeDefOf.NeutralEvent);
                this.lastUnroofWarningTick = Find.TickManager.TicksGame;
            }

            if (Rand.Chance(exposedDischargeChance))
            {
                TriggerZPMDischargeIncident();
                TriggerDischarge();
                TriggerZPMInducedSolarFlare();

                return;
            }

            if (this.detectSolarFlare() == false && Rand.Chance(inducedSolarFlareChance))
            {
                TriggerZPMInducedSolarFlare();
                TriggerZPMInducedFlashStorm();

                return;
            }

            if (Rand.Chance(inducedFlashStormChance))
            {
                TriggerZPMInducedFlashStorm();
            }
        }
    }

    private void TriggerZPMInducedFlashStorm()
    {
        var flashstorm = DefDatabase<IncidentDef>.GetNamed("Flashstorm");
        // Skip if this version of Rimowrld doesn't have flashstorms (v1.2).
        if (flashstorm == null)
        {
            return;
        }

        int duration = BetterRandom.pick(1111, 5555);
        string message = "BRW.ZPM.InducedFlashstorm.Title".Translate(duration.ToStringTicksToPeriod());
        Log.Message(message);

        GameCondition flare = GameConditionMaker.MakeCondition(
            flashstorm.gameCondition,
            duration
        );

        parent.Map.gameConditionManager.RegisterCondition(flare);

        Find.LetterStack.ReceiveLetter(
            "BRW.ZPM.InducedFlashstorm.Title".Translate(),
            "BRW.ZPM.InducedFlashstorm".Translate(duration.ToStringTicksToPeriod()),
            LetterDefOf.ThreatBig,
            parent
        );
    }

    private void TriggerZPMInducedSolarFlare()
    {
        // 1. Cause the flare
        // 2,500 Ticks per Hour.
        // Mininum: 8 hours || Maxium: 1,048 hours (43.7 days) || Mean: 22 days
        int duration = BetterRandom.pick(8 * 2500, 48 * 2500) + (BetterRandom.pick(0, 1000) * 2500);
        GameCondition flare = GameConditionMaker.MakeCondition(
            IncidentDefOf.SolarFlare.gameCondition,
            duration
        );
        Find.World.GameConditionManager.RegisterCondition(flare);


        // 2. Custom explanation letter
        Find.LetterStack.ReceiveLetter(
            "BRW.ZPM.InducedSolarFlare.Title".Translate(),
            "BRW.ZPM.InducedSolarFlare".Translate(duration.ToStringTicksToPeriod()),
            LetterDefOf.ThreatBig,
            parent
        );
    }

    private void TriggerZPMDischargeIncident()
    {
        // Create and trigger the major disaster incident
        string message = "BRW.ZPMDischarge.Letter".Translate();
        IncidentParms parms = new IncidentParms
        {
            target = parent.Map,
            forced = true,
            spawnCenter = parent.Position,
            customLetterText = message,
        };


        IncidentDef incidentDef = DefDatabase<IncidentDef>.GetNamed("BRW_ZPMDischarge");
        if (incidentDef.Worker.TryExecute(parms))
        {
            Messages.Message("BRW.ZPM.Meltdown".Translate(), parent, MessageTypeDefOf.ThreatBig);
            Find.WindowStack.Add(new Dialog_MessageBox(message, null, null, null, null, null, true));
        }
    }

    private void TriggerDischarge()
    {
        // Find all connected power conduits and select random discharge location
        IntVec3 dischargeLocation = GetRandomPowerGridLocation();

        // Calculate explosion radius based on dark energy reserve
        float baseRadius = 20f;
        float bonusRadius = darkEnergyReserve / 5000f;
        float totalRadius = baseRadius + bonusRadius;

        // Use the existing battery discharge mechanism
        if (StoredEnergy > 0f)
        {
            // Create the explosion effect at the random grid location
            GenExplosion.DoExplosion(
                center: dischargeLocation,
                map: parent.Map,
                radius: totalRadius,
                damType: DamageDefOf.Bomb,
                instigator: parent,
                damAmount: Mathf.RoundToInt(StoredEnergy / 100f), // Scale damage with stored energy
                armorPenetration: 0.5f,
                weapon: null,
                projectile: null,
                intendedTarget: null,
                postExplosionSpawnThingDef: null,
                postExplosionSpawnChance: 0f,
                postExplosionSpawnThingCount: 0,
                applyDamageToExplosionCellsNeighbors: true,
                preExplosionSpawnThingDef: null,
                preExplosionSpawnChance: 0f,
                preExplosionSpawnThingCount: 0,
                chanceToStartFire: 1f,
                damageFalloff: true
            );

            // Completely drain the battery
            DrawPower(StoredEnergy);

            // Damage the ZPM instead of destroying it (20-95% damage)
            float damagePercent = Rand.Range(0.20f, 0.95f);
            int damageAmount = Mathf.RoundToInt(parent.MaxHitPoints * damagePercent);

            // Apply the damage to the ZPM
            var damageInfo = new DamageInfo(
                DamageDefOf.Bomb,
                damageAmount,
                0f, // armor penetration
                -1f, // angle
                parent, // instigator
                null, // hit part
                null, // weapon
                DamageInfo.SourceCategory.ThingOrUnknown,
                parent
            );

            parent.TakeDamage(damageInfo);

            // Reset dark energy reserve after discharge
            darkEnergyReserve = 0;
        }
    }

    private IntVec3 GetRandomPowerGridLocation()
    {
        // Check if PowerNet exists
        if (PowerNet == null)
        {
            return parent.Position;
        }

        // Collect all transmitter positions (conduits, power sources, etc.)
        List<IntVec3> powerGridPositions = new List<IntVec3>();

        // Add all power transmitters (conduits)
        foreach (var compPower in PowerNet.transmitters)
        {
            if (compPower?.parent?.Position != null)
            {
                powerGridPositions.Add(compPower.parent.Position);
            }
        }

        // Add all power batteries
        foreach (var battery in PowerNet.batteryComps)
        {
            if (battery?.parent?.Position != null)
            {
                powerGridPositions.Add(battery.parent.Position);
            }
        }

        // Add all power generators
        foreach (var generator in PowerNet.powerComps)
        {
            if (generator?.parent?.Position != null && generator.PowerOutput > 0)
            {
                powerGridPositions.Add(generator.parent.Position);
            }
        }

        // Return random position from the power grid, or ZPM position as fallback
        if (powerGridPositions.Count > 0)
        {
            return powerGridPositions.RandomElement();
        }

        return parent.Position;
    }

    // Save/Load the dark energy reserve
    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref darkEnergyReserve, "darkEnergyReserve", 7500f);
        Scribe_Values.Look(ref maxDarkEnergy, "maxDarkEnergy", -1);
        Scribe_Values.Look(ref lastStoredEnergy, "lastStoredEnergy", -1f);
        Scribe_Values.Look(ref pendingStoredEnergy, "pendingStoredEnergy", 0f);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            RecalculateMaxDarkEnergy();
        }
    }

    public override string CompInspectStringExtra()
    {
        // Rebuild instead of calling base: vanilla prints XML efficiency (1.0),
        // not the live Dark Energy–scaled value.
        string text = "PowerBatteryStored".Translate() + ": " + StoredEnergy.ToString("F0") + " / " + Props.storedEnergyMax.ToString("F0") + " Wd";
        text += "\n" + "PowerBatteryEfficiency".Translate() + ": " + (CurrentEfficiency * 100f).ToString("F0") + "%";
        text += "\n" + "BRW.ZPM.DarkEnergyReserve".Translate() + ": " + darkEnergyReserve.ToString("F0") + " / " + maxDarkEnergy;

        float surplusW = 0f;
        if (PowerNet != null)
        {
            surplusW = PowerNet.CurrentEnergyGainRate() / CompPower.WattsToWattDaysPerTick;
        }
        text += "\n" + "BRW.ZPM.GridExcess".Translate(surplusW.ToString("F0"), StoredEnergy.ToString("F0"));
        return text;
    }
}

// Custom Incident Worker for ZPM Discharge
public class IncidentWorker_ZPMDischarge : IncidentWorker
{
    protected override bool CanFireNowSub(IncidentParms parms)
    {
        return true; // Always can fire when called
    }

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        Map map = (Map)parms.target;

        string letterText = parms.customLetterText;

        Find.LetterStack.ReceiveLetter(
            "BRW.ZPMDischarge.Title".Translate(),
            letterText,
            LetterDefOf.ThreatBig
        );

        return true;
    }
}

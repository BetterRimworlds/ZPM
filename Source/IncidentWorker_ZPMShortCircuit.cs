/*
 * This file is part of ZPM, a Better Rimworlds Project.
 *
 * Copyright © 2025-2026 Theodore R. Smith
 * Author: Theodore R. Smith <hopeseekr@gmail.com>
 *   GPG Fingerprint: D8EA 6E4D 5952 159D 7759  2BB4 EEB6 CE72 F441 EC41
 *   https://github.com/BetterRimworlds/ZPM
 *
 * This file is licensed under the Creative Commons No-Derivations v4.0 License.
 * Most rights are reserved.
 */

using RimWorld;
using Verse;

namespace BetterRimworlds.ZPM;

/// <summary>
/// Subclasses vanilla IncidentWorker_ShortCircuit via XML patch (no Harmony) to
/// exclude conduits on PowerNets stabilized by a Stargate + ZPM, while leaving
/// vanilla "Zzztt..." behavior intact for all other power grids.
/// Note: rain-triggered short circuits on unroofed electronics bypass the
/// IncidentWorker and are not affected by this override.
/// </summary>
public class IncidentWorker_ZPMShortCircuit : IncidentWorker_ShortCircuit
{
    private static bool IsGridStabilizedByStargateZPM(PowerNet? net)
    {
        if (net == null)
        {
            return false;
        }

        bool hasZpm = false;
        for (int i = 0; i < net.batteryComps.Count; i++)
        {
            if (net.batteryComps[i] is CompZPMBattery)
            {
                hasZpm = true;
                break;
            }
        }

        return hasZpm && CompZPMBattery.HasStargateOnNet(net);
    }

    private static IEnumerable<Building> GetEligiblePowerConduits(Map map)
    {
        Dictionary<PowerNet, bool>? stabilizedCache = null;

        foreach (Building conduit in ShortCircuitUtility.GetShortCircuitablePowerConduits(map))
        {
            PowerNet? net = conduit.PowerComp?.PowerNet;
            if (net != null)
            {
                stabilizedCache ??= new Dictionary<PowerNet, bool>();
                if (!stabilizedCache.TryGetValue(net, out bool stabilized))
                {
                    stabilized = IsGridStabilizedByStargateZPM(net);
                    stabilizedCache[net] = stabilized;
                }

                if (stabilized)
                {
                    continue;
                }
            }

            yield return conduit;
        }
    }

    protected override bool CanFireNowSub(IncidentParms parms)
    {
        if (!base.CanFireNowSub(parms))
        {
            return false;
        }

        return parms.target is Map map && GetEligiblePowerConduits(map).Any();
    }

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        if (parms.target is not Map map)
        {
            return false;
        }

        if (!GetEligiblePowerConduits(map).TryRandomElement(out Building culprit))
        {
            return false;
        }

        ShortCircuitUtility.DoShortCircuit(culprit);
        return true;
    }
}

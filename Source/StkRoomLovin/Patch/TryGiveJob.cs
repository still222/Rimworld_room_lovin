using HarmonyLib;
using RimWorld;
using Verse.AI;

namespace StkRoomLovin.Patch;

[HarmonyPatch(typeof(JobGiver_DoLovin), nameof(JobGiver_DoLovin.TryGiveJob))]
public static class Patch_JobGiver_DoLovin_TryGiveJob
{
	[HarmonyPostfix]
	public static void Postfix(ref Job __result)
	{
		if (__result == null || __result.def != JobDefOf.Lovin)
			return;

		__result.def = SrlDefOf.SrlLovinInitiator;
	}

}

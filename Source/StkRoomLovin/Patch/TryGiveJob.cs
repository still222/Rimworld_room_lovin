using HarmonyLib;
using RimWorld;
using Verse;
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

		// We need to retarget bed to the partner's one
		Pawn partner = __result.targetA.Thing as Pawn;
		Building_Bed partnerBed = partner?.CurrentBed();
		if (partnerBed == null)
		{
			__result = null;
			Log.ErrorOnce($"[StKRoomLovin] Couldn't find a partner's bed", 853290150);
			return;
		}

		__result.targetB = partnerBed;
		__result.def = SrlDefOf.SrlLovinInitiator;
	}

}

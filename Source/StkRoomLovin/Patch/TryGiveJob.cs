using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace StkRoomLovin.Patch;

[HarmonyPatch(typeof(JobGiver_DoLovin), nameof(JobGiver_DoLovin.TryGiveJob))]
public static class Patch_JobGiver_DoLovin_TryGiveJob
{
	[HarmonyPostfix]
	public static void Postfix(Pawn pawn, ref Job __result)
	{
		if (__result == null || __result.def != JobDefOf.Lovin)
			return;

		// Getting already reserved by Vanilla partner and the bed
		LocalTargetInfo validPartner = __result.targetA;
		LocalTargetInfo bed = __result.targetB;
		__result = JobMaker.MakeJob(SrlDefOf.SrlLovinInitiator, validPartner, bed);
	}

}

using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace StkRoomLovin.Patch;

[HarmonyPatch(typeof(JobGiver_DoLovin), nameof(JobGiver_DoLovin.TryGiveJob))]
public static class Patch_JobGiver_DoLovin_TryGiveJob
{
	static List<Pawn> MassLovinEligibleList(Pawn pawn)
	{
		int groupChance = SRL_Settings.groupChance;
		if (!Rand.Chance(groupChance / 100f))
			return null;

		// TODO: Ideology/traits?

		List<Pawn> harem = [.. RelationUtility.GetAllPartnersInRoom(pawn)];

		return harem.Count >= 2 ? harem : null;
	}

	[HarmonyPostfix]
	public static void Postfix(Pawn pawn, ref Job __result)
	{
		if (__result == null || __result.def != JobDefOf.Lovin)
			return;

		// Getting already reserved by Vanilla partner
		LocalTargetInfo validPartner = __result.targetA;

		var massEligibleList = MassLovinEligibleList(pawn);
		__result = JobMaker.MakeJob(
			massEligibleList != null
				? SrlDefOf.SRL_LovinGroupInitiator
				: SrlDefOf.SRL_LovinDuoInitiator,
			validPartner);

		return;
	}
}

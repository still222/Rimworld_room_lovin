using HarmonyLib;
using Verse;

namespace StkRoomLovin.Patch;

[HarmonyPatch(typeof(PawnRenderNodeWorker_Apparel_Body), nameof(PawnRenderNodeWorker_Apparel_Body.CanDrawNow))]
public static class Patch_PawnRenderNodeWorker_Apparel_Body_CanDrawNow
{
	public static void Postfix(PawnRenderNode node, PawnDrawParms parms, ref bool __result)
	{
		if (!__result) return;

		Pawn pawn = parms.pawn;
		if (pawn?.CurJob != null)
		{
			JobDef def = pawn.CurJob.def;
			if (def == SrlDefOf.SRL_LovinGroupInitiator ||
				def == SrlDefOf.SRL_LovinGroupPartner ||
				def == SrlDefOf.SRL_LovinGroupSupport ||
				def == SrlDefOf.SRL_LovinDuoInitiator ||
				def == SrlDefOf.SRL_LovinDuoPartner)
			{
				__result = false;
			}
		}
	}
}

[HarmonyPatch(typeof(PawnRenderNodeWorker_Apparel_Head), nameof(PawnRenderNodeWorker_Apparel_Head.HeadgearVisible))]
public static class Patch_PawnRenderNodeWorker_Apparel_Head_HeadgearVisible
{
	public static void Postfix(PawnDrawParms parms, ref bool __result)
	{
		if (!__result) return;

		Pawn pawn = parms.pawn;
		if (pawn?.CurJob != null)
		{
			JobDef def = pawn.CurJob.def;
			if (def == SrlDefOf.SRL_LovinGroupInitiator ||
				def == SrlDefOf.SRL_LovinGroupPartner ||
				def == SrlDefOf.SRL_LovinGroupSupport ||
				def == SrlDefOf.SRL_LovinDuoInitiator ||
				def == SrlDefOf.SRL_LovinDuoPartner)
			{
				__result = false;
			}
		}
	}
}

// Render body of a pawn in bed
[HarmonyPatch(typeof(PawnRenderNodeWorker_Body), nameof(PawnRenderNodeWorker_Body.CanDrawNow))]
public static class Patch_PawnRenderNodeWorker_Body_CanDrawNow
{
	public static void Postfix(PawnDrawParms parms, ref bool __result)
	{
		if (__result || parms.bed == null || !parms.pawn.RaceProps.Humanlike)
			return;

		// I hope that pawn in bed with a lovin job doesnt have any breaking mindstate,
		// as it could cause a graphical bug. Low priority though.
		Pawn pawn = parms.pawn;
		if (pawn?.CurJob != null)
		{
			JobDef def = pawn.CurJob.def;
			if (def == SrlDefOf.SRL_LovinGroupPartner || def == SrlDefOf.SRL_LovinDuoPartner)
				__result = true;
		}

	}

}

using HarmonyLib;
using Verse;

namespace StkRoomLovin.Patch;

// Visually strip all apparel
[HarmonyPatch(typeof(PawnRenderNodeWorker_Apparel_Body), nameof(PawnRenderNodeWorker_Apparel_Body.CanDrawNow))]
public static class Patch_PawnRenderNodeWorker_Apparel_Body_CanDrawNow
{
	[HarmonyPostfix]
	public static void Postfix(PawnDrawParms parms, ref bool __result)
	{
		if (!__result) return;

		Pawn pawn = parms.pawn;
		if (pawn?.CurJobDef != null && pawn.CurJobDef.IsLovinJob())
			__result = false;
	}

}

// Visually strip all headgear
[HarmonyPatch(typeof(PawnRenderNodeWorker_Apparel_Head), nameof(PawnRenderNodeWorker_Apparel_Head.HeadgearVisible))]
public static class Patch_PawnRenderNodeWorker_Apparel_Head_HeadgearVisible
{
	[HarmonyPostfix]
	public static void Postfix(PawnDrawParms parms, ref bool __result)
	{
		if (!__result) return;

		Pawn pawn = parms.pawn;
		if (pawn?.CurJobDef != null && pawn.CurJobDef.IsLovinJob())
			__result = false;
	}

}

// Render body of a pawn in bed (unblanket)
[HarmonyPatch(typeof(PawnRenderNodeWorker_Body), nameof(PawnRenderNodeWorker_Body.CanDrawNow))]
public static class Patch_PawnRenderNodeWorker_Body_CanDrawNow
{
	[HarmonyPostfix]
	public static void Postfix(PawnDrawParms parms, ref bool __result)
	{
		if (__result || parms.bed == null || !parms.pawn.RaceProps.Humanlike)
			return;

		// I hope that pawn in bed with a lovin job doesnt have any breaking mindstate,
		// as it could cause a graphical bug. Low priority though.
		Pawn pawn = parms.pawn;
		if (pawn?.CurJobDef != null && pawn.CurJobDef.IsLovinJob())
			__result = true;
	}

}

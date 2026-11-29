using HarmonyLib;
using RimWorld;
using Verse;

namespace StkRoomLovin.Patch;

// Patch to check multiple partners across the room, not just in active bed.
[HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.GetPartnerInMyBed))]
public static class Patch_GetPartnerInMyBed
{
	[HarmonyPrefix]
	public static bool Prefix(Pawn pawn, ref Pawn __result)
	{
		__result = null;

		if (LovePartnerRelationUtility.HasAnyLovePartner(pawn))
			foreach (var partner in RelationUtility.GetMyPartnersInBeds(pawn))
			{
				__result = partner;
				break;
			}

		return false;
	}
}

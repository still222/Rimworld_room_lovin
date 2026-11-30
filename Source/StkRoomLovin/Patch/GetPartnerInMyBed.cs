using HarmonyLib;
using RimWorld;
using Verse;

namespace StkRoomLovin.Patch;

// Patch to check multiple partners across the room, not just in active bed.
// Note: occupants of other beds will only be checked if they are currently inside
[HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.GetPartnerInMyBed))]
public static class Patch_GetPartnerInMyBed
{
	[HarmonyPrefix]
	public static bool Prefix(Pawn pawn, ref Pawn __result)
	{
		__result = null;
		if (LovePartnerRelationUtility.HasAnyLovePartner(pawn))
		{
			foreach (Pawn p in pawn.GetPartnersInMyRoom())
			{
				__result = p;
				break;
			}

		}

		return false;
	}

}

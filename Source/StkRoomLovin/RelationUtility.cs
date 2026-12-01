using System.Collections.Generic;
using RimWorld;
using Verse;

namespace StkRoomLovin;
public static class RelationUtility
{
	public static bool HasLoveEnhancer(this Pawn p) => p.health?.hediffSet?.HasHediff(HediffDefOf.LoveEnhancer) == true;
	public static IEnumerable<Pawn> GetPartnersInMyRoom(this Pawn pawn)
	{
		Building_Bed bed = pawn.ownership.OwnedBed;
		if (bed == null) yield break;

		foreach (Pawn p in bed.CurOccupants)
			if (IsValidPartner(pawn, p)) yield return p;

		Room room = bed.GetRoom();
		if (room == null || room.PsychologicallyOutdoors)
			yield break;

		foreach (Building_Bed b in room.ContainedBeds)
		{
			if (b == bed) continue;
			foreach (Pawn p in b.CurOccupants)
			{
				if (IsValidPartner(pawn, p)) yield return p;
			}

		}

	}

	public static bool CanStartLovin(this Pawn pawn)
	{
		if (Find.TickManager.TicksGame < pawn.mindState.canLovinTick)
			return false;

		Building_Bed bed = pawn.CurrentBed();
		return bed != null && !bed.Medical && pawn.health.capacities.CanBeAwake;
	}

	// Dirty estimation, but should be fast and more than enough 90% of time
	public static bool IsMarital(Pawn pawn, Pawn partner)
	{
		var pawnSpouse = pawn.GetFirstSpouse();
		var partnerSpouse = partner.GetFirstSpouse();
		if (pawnSpouse == null || partnerSpouse == null)
			return false;

		// Most of spouse harems will exit here
		if (pawnSpouse == partnerSpouse || pawn == partnerSpouse || pawnSpouse == partner)
			return true;

		if (pawnSpouse.Map != null && partnerSpouse.Map != null)
			return pawnSpouse.Map == partnerSpouse.Map;

		return false;
	}

	static bool IsValidPartner(Pawn pawn, Pawn partner)
	{
		return partner != pawn
			&& partner.Spawned
			&& !partner.Downed
			&& partner.Map == pawn.Map
			&& LovePartnerRelationUtility.LovePartnerRelationExists(pawn, partner);
	}

}

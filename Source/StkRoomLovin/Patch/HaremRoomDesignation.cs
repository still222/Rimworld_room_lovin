#nullable enable
using HarmonyLib;
using RimWorld;
using Verse;

namespace StkRoomLovin.Patch;

[HarmonyPatch(typeof(Room), nameof(Room.GetRoomRoleLabel))]
public static class Patch_Room_GetRoomRoleLabel
{
	[HarmonyPostfix]
	public static void Postfix(Room __instance, ref string __result)
	{
		if (!SRL_Settings.srlHaremDesignation || __instance.Role != RoomRoleDefOf.Bedroom || __instance.Owners is not { } owners)
			return;
 
		Pawn? maleLeader = null, femaleLeader = null;
		int adults = 0, males = 0, females = 0;
		foreach (var p in owners)
		{
			// Check humanlike, if somehow animal sleeps in human bed
			if (!p.RaceProps.Humanlike || !p.DevelopmentalStage.Adult())
				continue;

			adults++;
			if (p.gender == Gender.Male && males++ == 0)
				maleLeader = p;
			else if (p.gender == Gender.Female && females++ == 0)
				femaleLeader = p;
		}

		if (adults <= 2) return;
		// Select the leader from solo gender. If all genders are multiple, return null
		Pawn? leader = (males, females) switch
		{
			(1, > 1) => maleLeader,
			(> 1, 1) => femaleLeader,
			_ => null
		};

		__result = leader is null
			? "StkHaremRoom".Translate(__instance.Role.label)
			: "StkSomeonesHaremRoom".Translate(__instance.Role.label, leader.Named("PAWN"));
	}

}

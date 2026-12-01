using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace StkRoomLovin.Toils;

public static class Lovin
{
	public static Toil GoToPartnerBed(TargetIndex bedIndex)
	{
		Toil toil = ToilMaker.MakeToil("GoToPartnerBed");
		toil.initAction = delegate
		{
			Pawn pawn = toil.actor;
			Building_Bed bed = (Building_Bed)pawn.CurJob.GetTarget(bedIndex).Thing;
			IntVec3 targetPos = bed.Position + bed.Rotation.FacingCell;
			pawn.pather.StartPath(targetPos, PathEndMode.OnCell);
		};

		toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
		return toil;
	}

	public static Toil MainLovinCycle(int endTick)
	{
		Pawn pawn;
		Toil toil = ToilMaker.MakeToil("MainLovinCycle");

		toil.initAction = () => {
			pawn = toil.actor;
			pawn.pather.StopDead();
		};

		toil.tickIntervalAction = delta =>
		{
			pawn = toil.actor;

			if (pawn.IsHashIntervalTick(JobDriver_Lovin.TicksBetweenHeartMotes, delta))
				FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);

			LovinUtility.HandleNeedsTick(pawn, delta, pawn.CurJob.count);

			if (Find.TickManager.TicksGame >= endTick || pawn.CurJob.count <= 1)
			{
				pawn.jobs.curDriver.ReadyForNextToil();
				return;
			}
		};

		toil.defaultCompleteMode = ToilCompleteMode.Never;
		toil.socialMode = RandomSocialMode.Off;
		return toil;
	}

}

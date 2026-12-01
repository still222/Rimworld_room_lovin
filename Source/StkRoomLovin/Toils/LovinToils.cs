using RimWorld;
using Verse;
using Verse.AI;

namespace StkRoomLovin.Toils;

public static class Lovin
{
	public static Toil GoToPartnerBed(Building_Bed bed, Pawn partner)
	{
		Toil toil = ToilMaker.MakeToil("GoToPartnerBed");
		toil.initAction = delegate
		{
			Pawn pawn = toil.actor;
			IntVec3 targetPos = partner.Position + bed.Rotation.FacingCell;
			pawn.pather.StartPath(targetPos, PathEndMode.OnCell);
		};

		toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
		return toil;
	}

	public static Toil MainLovinCycle(int endTick, bool loveEnhanced = false)
	{
		Toil toil = ToilMaker.MakeToil("MainLovinCycle");
		Pawn pawn;
		int ticksBetweenHeartMotes = JobDriver_Lovin.TicksBetweenHeartMotes;
		toil.initAction = () => {
			pawn = toil.actor;
			pawn.pather.StopDead();
			ticksBetweenHeartMotes += Rand.Range(0, JobDriver_Lovin.TicksBetweenHeartMotes);
		};

		toil.tickIntervalAction = delta =>
		{
			pawn = toil.actor;
			if (pawn.IsHashIntervalTick(ticksBetweenHeartMotes, delta))
				FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);

			// "pawn.CurJob.count" used to pass current participants number
			LovinUtility.HandleNeedsTick(pawn, delta, pawn.CurJob.count, loveEnhanced);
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

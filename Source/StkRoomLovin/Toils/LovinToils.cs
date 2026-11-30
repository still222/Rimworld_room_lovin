using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace StkRoomLovin.Toils;

public static class Lovin
{
	const int TicksBetweenCulling = 60;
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

	public static Toil MainLovinCycle(int ticksLeft, List<Pawn> participants)
	{
		int loveEnhancedPawns = 0;
		int activeParticipantsCount = participants.Count;
		Toil toil = ToilMaker.MakeToil("MainLovinCycle");
		Pawn pawn;

		toil.defaultDuration = ticksLeft;
		toil.FailOn(() => activeParticipantsCount <= 1);

		toil.initAction = () => {
			pawn = toil.actor;
			pawn.pather.StopDead();
			// Remove inactive partners from MyPartners
			participants.RemoveAll(p => p.CurJob == null || !LovinUtility.IsLovinJob(p.CurJobDef));
			activeParticipantsCount = participants.Count;

			// Assign history events to every harem member
			foreach (Pawn p in participants)
			{
				if (p.HasLoveEnhancer()) loveEnhancedPawns++;
				if (pawn.thingIDNumber < p.thingIDNumber)
					LovinUtility.HandleStart(pawn, p);
			}
		};

		toil.tickIntervalAction = delta =>
		{
			pawn = toil.actor;
			ticksLeft -= delta;
			if (pawn.IsHashIntervalTick(TicksBetweenCulling, delta))
			{
				if (ticksLeft >= 300)
				{
					// Remove inactive participants and reduce loveEnhanced counter
					participants.RemoveAll(p =>
					{
						bool remove = p.CurJob == null || !LovinUtility.IsLovinJob(p.CurJobDef);
						if (remove && p.HasLoveEnhancer()) loveEnhancedPawns--;
						return remove;
					});

					// Debug
					if (participants.Count <= 1)
						Log.Warning($"[StKRoomLovin] {pawn.LabelShort} will trigger <=1 participants");

					activeParticipantsCount = participants.Count;
				}

			}

			if (pawn.IsHashIntervalTick(JobDriver_Lovin.TicksBetweenHeartMotes, delta))
				FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);

			LovinUtility.HandleNeedsTick(pawn, delta, activeParticipantsCount);
			if (ticksLeft <= 0 || activeParticipantsCount <= 1)
			{
				if (activeParticipantsCount > 1)
					LovinUtility.HandleNeedsEnd(pawn, activeParticipantsCount);

				pawn.jobs.curDriver.ReadyForNextToil();
				return;
			}
		};

		toil.AddFinishAction(() =>
		{
			pawn = toil.actor;
			foreach (Pawn p in participants)
			{
				LovinUtility.HandleThoughts(pawn, p);
				if (pawn.thingIDNumber < p.thingIDNumber)
					LovinUtility.HandleFinish(pawn, p);
			}
		});

		toil.defaultCompleteMode = ToilCompleteMode.Never;
		toil.socialMode = RandomSocialMode.Off;
		return toil;
	}

}

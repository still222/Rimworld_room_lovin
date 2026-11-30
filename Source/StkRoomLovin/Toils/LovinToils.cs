using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace StkRoomLovin.Toils;

public static class Lovin
{
	const int TicksBetweenCulling = 120;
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

	public static Toil MainLovinCycle(int endTick, List<Pawn> participants)
	{
		Pawn pawn;
		int loveEnhancedPawns = 0;
		int activeParticipantsCount = participants.Count;
		Toil toil = ToilMaker.MakeToil("MainLovinCycle");

		toil.defaultDuration = endTick - Find.TickManager.TicksGame;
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
			if (pawn.IsHashIntervalTick(TicksBetweenCulling, delta))
			{
				// Remove inactive participants and reduce loveEnhanced counter
				participants.RemoveAll(p =>
				{
					bool remove = p.CurJob == null || !LovinUtility.IsLovinJob(p.CurJobDef);
					if (remove && p.HasLoveEnhancer()) loveEnhancedPawns--;
					return remove;
				});

				activeParticipantsCount = participants.Count;
			}

			if (pawn.IsHashIntervalTick(JobDriver_Lovin.TicksBetweenHeartMotes, delta))
				FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);

			LovinUtility.HandleNeedsTick(pawn, delta, activeParticipantsCount);
			if (Find.TickManager.TicksGame > endTick + 300 || activeParticipantsCount <= 1)
			{
				pawn.jobs.curDriver.ReadyForNextToil();
				return;
			}
		};

		toil.AddFinishAction(() =>
		{
			pawn = toil.actor;
			// Premature ending
			if (Find.TickManager.TicksGame < endTick - 300)
				return;

			if (activeParticipantsCount > 1)
				LovinUtility.HandleNeedsEnd(pawn, activeParticipantsCount);

			foreach (Pawn p in participants)
			{
				LovinUtility.HandleThoughts(pawn, p);
				if (pawn.thingIDNumber < p.thingIDNumber)
					LovinUtility.HandleFinish(pawn, p);
			}
		});

		toil.defaultCompleteMode = ToilCompleteMode.Delay;
		toil.socialMode = RandomSocialMode.Off;
		return toil;
	}

}

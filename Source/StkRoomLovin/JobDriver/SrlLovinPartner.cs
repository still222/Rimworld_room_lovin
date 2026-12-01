using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public class SrlLovinPartner : SrlLovin
{
	const int TicksBetweenCulling = 60;
	public override Vector3 ForcedBodyOffset => Vector3.zero;	// Cancel animation from Initiator/Partner
	protected override List<Pawn> TryGatherMore()
	{
		// Recieved as a queue from Initiator
		List<Pawn> result = [];
		List<LocalTargetInfo> queue = job.GetTargetQueue(TargetIndex.A);
		foreach (var target in queue)
		{
			if (target.Thing is Pawn p)
			{
				if (!loveEnhanced && p.HasLoveEnhancer()) loveEnhanced = true;
				result.Add(p);
			}

		}

		participantsCount = result.Count;
		job.targetQueueA.Clear();
		return result;
	}

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref endTick, "endTick", 0);
		Scribe_Values.Look(ref participantsCount, "participantsCount", 0);
		Scribe_Values.Look(ref loveEnhanced, "loveEnhanced", false);
	}

	public override bool TryMakePreToilReservations(bool errorOnFailed)
	{
		foreach (Pawn p in Participants)
		{
			if (p == pawn) continue;
			if (!pawn.Reserve(p, job, 1, -1, null, errorOnFailed)) return false;
		}
		return true;
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		this.FailOnDespawnedOrNull(BedInd);
		this.FailOnDespawnedOrNull(PartnerInd);
		this.FailOn(() => !Partner.health.capacities.CanBeAwake);
		this.FailOn(() => participantsCount <= 1);

		// Duration for lovin, recieved from Initiator
		endTick = job.count;
		ticksLeft = endTick - Find.TickManager.TicksGame;
		job.count = Participants.Count;

		// --- 1. Wait for initiator in bed and call other participants ---
		Toil waitForInitiator = Toils_LayDown.LayDown(BedInd, true, false, false);
		Action original = waitForInitiator.initAction;
		waitForInitiator.initAction = () =>
		{
			original();
			if (pawn.gender == Gender.Male)
				pawn.jobs.posture = PawnPosture.LayingInBedFaceUp;

			foreach (Pawn p in Participants)
			{
				if (p == pawn || p == Partner) continue;
				if (p.CurJob == null || p.CurJob.def != SrlDefOf.SrlLovinSupport)
				{
					Job supportJob = JobMaker.MakeJob(SrlDefOf.SrlLovinSupport, pawn, Bed);
					supportJob.count = endTick; // Passing duration
					foreach (Pawn participant in Participants)
						supportJob.AddQueuedTarget(TargetIndex.A, participant);
					p.jobs.StartJob(supportJob, JobCondition.InterruptForced);
				}

			}

		};
		waitForInitiator.AddEndCondition(() =>
		{
			if (!Partner.CurJobDef.IsLovinJob())
				return JobCondition.Incompletable;

			// Initiator should send signal for toil when ready
			return JobCondition.Ongoing;
		});
		waitForInitiator.defaultCompleteMode = ToilCompleteMode.Never;
		yield return waitForInitiator;
		
		// --- 2. Main action ---
		Toil mainLovinCycle = Toils.Lovin.MainLovinCycle(endTick, loveEnhanced);
		mainLovinCycle.AddPreTickIntervalAction((delta) =>
		{
			// Main culling cycle for all participants
			if (pawn.IsHashIntervalTick(TicksBetweenCulling, delta))
			{
				if (Find.TickManager.TicksGame >= endTick - LovinUtility.TicksBeforeEnd)
					return;

				foreach (Pawn p in Participants)
				{
					if (p.CurJob == null || !LovinUtility.IsLovinJob(p.CurJobDef))
						job.AddQueuedTarget(TargetIndex.B, p);
				}

				if (!job.targetQueueB.NullOrEmpty())
				{
					// First cull own participants list, then send info to rest
					CullPatricipants(out var cullList);
					foreach (Pawn p in Participants)
					{
						if (p == pawn) continue;
						foreach (Pawn c in cullList)
							p.CurJob.AddQueuedTarget(TargetIndex.B, c);
					}

				}

			}

		});
		mainLovinCycle.AddFinishAction(() =>
		{
			// Premature ending doesn't invoke any important effects
			if (Find.TickManager.TicksGame < endTick - LovinUtility.TicksBeforeEnd)
				return;

			LovinUtility.HandleNeedsEnd(pawn, job.count, loveEnhanced);
			foreach (Pawn p in Participants)
			{
				LovinUtility.HandleThoughts(pawn, p, loveEnhanced);
				if (pawn.thingIDNumber < p.thingIDNumber)
					LovinUtility.HandleFinish(pawn, p, loveEnhanced);
			}
		});
		yield return mainLovinCycle;

		pawn.mindState.canLovinTick = Find.TickManager.TicksGame + GenerateRandomMinTicksToNextLovin(pawn);
	}

}

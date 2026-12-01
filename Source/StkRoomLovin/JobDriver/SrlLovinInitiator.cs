using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public class SrlLovinInitiator : SrlLovin
{
	protected override List<Pawn> TryGatherMore()
	{
		// Gather possible valid partners in one list
		List<Pawn> result = [pawn, Partner];
		// Check primary partners for loveEnhancer, as they are not evaluated in AddUnique
		loveEnhanced = pawn.HasLoveEnhancer() || Partner.HasLoveEnhancer();
		AddUnique(result, pawn.GetPartnersInMyRoom());
		AddUnique(result, Partner.GetPartnersInMyRoom());

		return result;
	}

	protected void AddUnique(List<Pawn> list, IEnumerable<Pawn> source)
	{
		foreach (Pawn p in source)
		{
			if (list.Contains(p)) continue;
			if (!p.CanStartLovin()) continue;
			if (!Rand.Chance(SRL_Settings.groupChance / 100f)) continue;
			if (!loveEnhanced && p.HasLoveEnhancer()) loveEnhanced = true;
			list.Add(p);
		}

	}

	public override bool TryMakePreToilReservations(bool errorOnFailed)
	{
		return true;
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		this.FailOnDespawnedOrNull(BedInd);
		this.FailOnDespawnedOrNull(PartnerInd);
		this.FailOn(() => !Partner.health.capacities.CanBeAwake);
		
		// Duration for lovin initialization
		if (endTick == 0)
		{
			ticksLeft = (int)(2500f * Rand.Range(0.5f, 1.25f));
			endTick = Find.TickManager.TicksGame + ticksLeft;
		}
		// Rewrite job.count with participants count for use in Toils
		job.count = Participants.Count;

		// --- 1. Call main partner (bed owner) ---
		Toil assignMirrorJobs = ToilMaker.MakeToil("AssignMirrorJobs");
		assignMirrorJobs.initAction = () =>
		{
			if (Partner.CurJob == null || Partner.CurJob.def != SrlDefOf.SrlLovinPartner)
			{
				Job partnerJob = JobMaker.MakeJob(SrlDefOf.SrlLovinPartner, pawn, Bed);
				partnerJob.takeExtraIngestibles = endTick;	// Passing duration
				foreach (Pawn participant in Participants)	// Passing participants
					partnerJob.AddQueuedTarget(TargetIndex.A, participant);
				Partner.jobs.StartJob(partnerJob, JobCondition.InterruptForced);
				Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));
			}
			else
			{
				// Copy from vanilla, ideally I don't want to see it ever, but I'm too scared to remove it
				// But even if it triggers, it should insta-resolve from the next toil
				Log.Warning($"[StKRoomLovin] Vanilla ticks exception triggered for {pawn.LabelShort} lovin'");
				ticksLeft = 9999999;
			}

		};
		assignMirrorJobs.defaultCompleteMode = ToilCompleteMode.Instant;
		yield return assignMirrorJobs;

		// --- 2. Go to assigned bed ---
		Toil goToPartnerBed = Toils.Lovin.GoToPartnerBed(Bed, Partner);
		goToPartnerBed.FailOn(() => Partner.CurJob == null || !Partner.CurJobDef.IsLovinJob());
		goToPartnerBed.AddFinishAction(() =>
		{
			Partner.jobs.curDriver.ReadyForNextToil();

			// Animation
			Vector3 facingVector = Bed.Rotation.FacingCell.ToVector3();
			phaseOffset = Rand.Range(0, 60);
			drawOffset = -facingVector * 0.5f;
		});
		yield return goToPartnerBed;

		// --- 3. Main action ---
		Toil mainLovinCycle = Toils.Lovin.MainLovinCycle(endTick, loveEnhanced);
		mainLovinCycle.FailOn(() => Partner.CurJob == null || !Partner.CurJobDef.IsLovinJob());
		mainLovinCycle.AddPreTickAction(() =>
		{
			// Using PreTick instead of an Interval for better synchronization
			if (!job.targetQueueB.NullOrEmpty())
				CullPatricipants(out _);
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

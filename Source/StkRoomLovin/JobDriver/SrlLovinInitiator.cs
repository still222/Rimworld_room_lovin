using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public class SrlLovinInitiator : JobDriver_Lovin
{
	int endTick;

	// Harem handling
	int participantsCount;
	List<Pawn> _participants;
	List<Pawn> Participants => _participants ??= TryGatherMore();
	List<Pawn> TryGatherMore()
	{
		// Gather possible valid partners in one list
		List<Pawn> result = [pawn, Partner];
		AddUnique(result, pawn.GetPartnersInMyRoom());
		AddUnique(result, Partner.GetPartnersInMyRoom());

		participantsCount = result.Count;
		return result;
	}
	static void AddUnique(List<Pawn> list, IEnumerable<Pawn> source)
	{
		foreach (Pawn p in source)
		{
			if (list.Contains(p)) continue;
			if (!p.CanStartLovin()) continue;
			if (!Rand.Chance(SRL_Settings.groupChance / 100f)) continue;
			list.Add(p);
		}

	}
	void CullPatricipants(out List<Pawn> cullList)
	{
		// Recieved as a queue from Partner
		cullList = [];
		List<LocalTargetInfo> queue = job.GetTargetQueue(TargetIndex.B);
		foreach (var target in queue)
			if (target.Thing is Pawn p)
			{
				cullList.Add(p);
				participantsCount--;
			}

		Participants.RemoveAll(cullList.Contains);
		job.count = participantsCount;
		job.targetQueueB.Clear();
	}


	// Animation handling
	int phaseOffset;
	int AgeTicks => Find.TickManager.TicksGame - startTick;
	Vector3 drawOffset = Vector3.zero;
	public override Vector3 ForcedBodyOffset
	{
		get
		{
			if (SRL_Settings.srlAnimations && drawOffset != Vector3.zero)
			{
				float num = Mathf.Sin((AgeTicks + phaseOffset) / 60f * 8f);

				Vector3 forward = drawOffset.normalized;
				float forwardOffset = Mathf.Max(Mathf.Pow((num + 1f) * 0.5f, 2f) * 0.2f - 0.06f, 0f);
				return drawOffset + forward * forwardOffset;
			}

			return drawOffset;
		}

	}

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref endTick, "endTick", 0);
		Scribe_Values.Look(ref participantsCount, "participantsCount", 0);
	}

	public override bool TryMakePreToilReservations(bool errorOnFailed)
	{
		return pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed);
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		this.FailOnDespawnedOrNull(BedInd);
		this.FailOnDespawnedOrNull(PartnerInd);
		this.FailOn(() => !Partner.health.capacities.CanBeAwake);
		
		// Duration for lovin
		ticksLeft = (int)(2500f * Rand.Range(0.5f, 1.25f));
		endTick = Find.TickManager.TicksGame + ticksLeft;
		job.count = Participants.Count;

		// --- 1. Call main partner (bed owner) ---
		Toil assignMirrorJobs = ToilMaker.MakeToil("AssignMirrorJobs");
		assignMirrorJobs.initAction = () =>
		{
			if (Partner.CurJob == null || Partner.CurJob.def != SrlDefOf.SrlLovinPartner)
			{
				Job partnerJob = JobMaker.MakeJob(SrlDefOf.SrlLovinPartner, pawn, Bed);
				partnerJob.count = endTick;					// Passing duration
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
		Toil mainLovinCycle = Toils.Lovin.MainLovinCycle(endTick);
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

			LovinUtility.HandleNeedsEnd(pawn, job.count);
			foreach (Pawn p in Participants)
			{
				LovinUtility.HandleThoughts(pawn, p);
				if (pawn.thingIDNumber < p.thingIDNumber)
					LovinUtility.HandleFinish(pawn, p);
			}
		});
		yield return mainLovinCycle;

		pawn.mindState.canLovinTick = Find.TickManager.TicksGame + GenerateRandomMinTicksToNextLovin(pawn);
	}

}

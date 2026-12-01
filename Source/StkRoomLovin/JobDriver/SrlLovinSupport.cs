using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public class SrlLovinSupport : SrlLovin
{
	protected override List<Pawn> TryGatherMore()
	{
		// Recieved as a queue from Partner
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
		return true;
	}

	protected override IEnumerable<Toil> MakeNewToils()
	{
		this.FailOnDespawnedOrNull(BedInd);
		this.FailOnDespawnedOrNull(PartnerInd);
		this.FailOn(() => !Partner.health.capacities.CanBeAwake);
		
		// Duration for lovin, recieved from Partner
		endTick = job.count;
		ticksLeft = endTick - Find.TickManager.TicksGame;
		// Rewrite it with participants count for use in Toil
		job.count = Participants.Count;

		// --- 1. Go to assigned bed ---
		Toil goToPartnerBed = Toils.Lovin.GoToPartnerBed(Bed, Partner);
		goToPartnerBed.FailOn(() => Partner.CurJob == null || !Partner.CurJobDef.IsLovinJob());
		goToPartnerBed.AddFinishAction(() =>
		{
			// Animation
			Vector3 facingVector = Bed.Rotation.FacingCell.ToVector3();
			phaseOffset = Rand.Range(0, 60);
			drawOffset = -facingVector * 0.5f;
		});
		yield return goToPartnerBed;

		// --- 2. Main action ---
		Toil mainLovinCycle = Toils.Lovin.MainLovinCycle(endTick, loveEnhanced);
		mainLovinCycle.FailOn(() => Partner.CurJob == null || !Partner.CurJobDef.IsLovinJob());
		mainLovinCycle.AddPreTickAction(() =>
		{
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

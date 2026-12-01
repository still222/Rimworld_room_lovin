using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public class SrlLovinSupport : JobDriver_Lovin
{
	int endTick;

	// Harem handling
	int participantsCount;
	List<Pawn> _participants;
	List<Pawn> Participants => _participants ??= TryGatherMore();
	List<Pawn> TryGatherMore()
	{
		// Recieved as a queue from Partner
		List<Pawn> result = [];
		List<LocalTargetInfo> queue = job.GetTargetQueue(TargetIndex.A);
		foreach (var target in queue)
			if (target.Thing is Pawn p)
				result.Add(p);

		participantsCount = result.Count;
		job.targetQueueA.Clear();
		return result;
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
		Toil mainLovinCycle = Toils.Lovin.MainLovinCycle(endTick);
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

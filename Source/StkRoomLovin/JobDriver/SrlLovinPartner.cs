using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public class SrlLovinPartner : JobDriver_Lovin
{
	int activeParticipantsCount = 2;

	// Harem handling, including initiator and partner
	List<Pawn> _participants;
	List<Pawn> Participants => _participants ??= TryGatherMore();
	List<Pawn> TryGatherMore()
	{
		var result = new List<Pawn>();
		List<LocalTargetInfo> queue = job.GetTargetQueue(TargetIndex.A);
		foreach (var target in queue)
			if (target.Thing is Pawn p)
				result.Add(p);

		activeParticipantsCount = result.Count;
		return result;
	}

	public override void ExposeData()
	{
		base.ExposeData();
		Scribe_Values.Look(ref activeParticipantsCount, "activeParticipantsCount", 2); 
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
		// Duration for lovin, recieved from Initiator
		ticksLeft = job.count;

		// --- 1. Wait for initiator in bed ---
		Toil waitForInitiator = Toils_LayDown.LayDown(BedInd, true, false, false);
		Action original = waitForInitiator.initAction;
		waitForInitiator.initAction = () =>
		{
			original();
			if (pawn.gender == Gender.Male)
				pawn.jobs.posture = PawnPosture.LayingInBedFaceUp;
		};
		waitForInitiator.AddEndCondition(() =>
		{
			if (!Partner.CurJobDef.IsLovinJob())
				return JobCondition.Incompletable;

			return JobCondition.Ongoing;
		});
		waitForInitiator.defaultCompleteMode = ToilCompleteMode.Never;
		yield return waitForInitiator;
		
		// --- 2. Main action ---
		Toil mainLovinCycle = Toils.Lovin.MainLovinCycle(ticksLeft, Participants);
		yield return mainLovinCycle;
	}

}

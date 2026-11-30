using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public class SrlLovinSupport : JobDriver_Lovin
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

		// --- 1. Go to assigned bed ---
		Toil goToPartnerBed = Toils.Lovin.GoToPartnerBed(BedInd);
		goToPartnerBed.AddFinishAction(() =>
		{
			// Animation
			Vector3 facingVector = Bed.Rotation.FacingCell.ToVector3();
			phaseOffset = Rand.Range(0, 60);
			drawOffset = -facingVector * 0.5f;
		});
		yield return goToPartnerBed;

		// --- 2. Main action ---
		yield return Toils.Lovin.MainLovinCycle(ticksLeft, Participants);
	}

}

using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace StkRoomLovin.JobDriver;
public abstract class SrlLovin : JobDriver_Lovin
{
	protected int endTick;
	protected bool loveEnhanced = false;	// Boring solution, but mimicks how vanilla handles it

	// Harem handling
	protected List<Pawn> _participants;
	protected List<Pawn> Participants => _participants ??= TryGatherMore();
	protected abstract List<Pawn> TryGatherMore();
	protected void CullPatricipants(out List<Pawn> cullList)
	{
		// Recieved as a queue from Partner (even by Partner itself)
		cullList = [];
		List<LocalTargetInfo> queue = job.GetTargetQueue(TargetIndex.B);
		foreach (var target in queue)
			if (target.Thing is Pawn p)
				cullList.Add(p);

		Participants.RemoveAll(cullList.Contains);
		job.count = Participants.Count;
		job.targetQueueB.Clear();
	}


	// Animation handling
	protected int phaseOffset;
	protected int AgeTicks => Find.TickManager.TicksGame - startTick;
	protected Vector3 drawOffset = Vector3.zero;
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
		Scribe_Values.Look(ref endTick, "endTick");
		Scribe_Values.Look(ref loveEnhanced, "loveEnhanced", false);
		Scribe_Values.Look(ref drawOffset, "drawOffset", Vector3.zero);
		Scribe_Values.Look(ref phaseOffset, "phaseOffset");
		Scribe_Collections.Look(ref _participants, "participants", LookMode.Reference);
	}

}

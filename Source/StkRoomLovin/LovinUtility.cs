using System;
using HarmonyLib;
using RimWorld;
using Verse;
using static RimWorld.MetalhorrorUtility;

namespace StkRoomLovin;
public class LovinUtility
{
	public static bool HasLoveEnhancer(Pawn p) => p.health?.hediffSet?.HasHediff(HediffDefOf.LoveEnhancer) == true;
	public static void HandlePregnancy(Pawn pawn, Pawn partner)
	{
		// Metalhorror handling
		if (ModsConfig.AnomalyActive && 
			IsInfected(pawn) != IsInfected(partner) &&
			Rand.Chance(SRL_Settings.metalhorrorChance / 100f))
		{
			if (CanBeInfected(pawn))
				Infect(partner, pawn, "StkMetalhorrorLovin");
			else if (CanBeInfected(partner))
				Infect(pawn, partner, "StkMetalhorrorLovin");
		}

		// Mimicing vanilla pregnancy handling
		if (!ModsConfig.BiotechActive)
			return;

		Pawn male = pawn.gender == Gender.Male ? pawn : (partner.gender == Gender.Male ? partner : null);
		Pawn female = pawn.gender == Gender.Female ? pawn : (partner.gender == Gender.Female ? partner : null);

		if (male == null || female == null)
			return;
		if (!Rand.Chance(JobDriver_Lovin.PregnancyChance * PregnancyUtility.PregnancyChanceForPartners(male, female)))
			return;

		GeneSet inheritedGenes = PregnancyUtility.GetInheritedGeneSet(male, female, out bool success);
		if (success)
		{
			Hediff_Pregnant hediffPregnant = (Hediff_Pregnant)HediffMaker.MakeHediff(HediffDefOf.PregnantHuman, female);
			hediffPregnant.SetParents(null, male, inheritedGenes);	// Not sure why first is null, but its a copy of vanilla
			female.health.AddHediff(hediffPregnant);
		}
		else if (PawnUtility.ShouldSendNotificationAbout(male) || PawnUtility.ShouldSendNotificationAbout(female))
			Messages.Message(
				"MessagePregnancyFailed".Translate(male.Named("FATHER"), female.Named("MOTHER"))
				+ ": " + "CombinedGenesExceedMetabolismLimits".Translate(),
				new LookTargets(male, female), MessageTypeDefOf.NegativeEvent
			);
	}

	public static void HandleThoughts(Pawn pawn, Pawn partner, bool isLoveEnhancedJob = false)
	{
		// Mimicing vanilla thoughts handling
		var memories = pawn.needs.mood?.thoughts.memories;

		// Vanilla lovin thought, used for social relations only
		var social = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
		social.moodPowerFactor = 0f;
		memories?.TryGainMemory(social, partner);

		// Modded lovin thought for mood: identical to vanilla but not personalized (doesn't spam moods)
		var mood = (Thought_Memory)ThoughtMaker.MakeThought(SrlDefOf.Stk_Mass_Lovin);
		if (isLoveEnhancedJob)
			mood.moodPowerFactor = 1.5f;
		memories?.TryGainMemory(mood);

		var doer = pawn.Named(HistoryEventArgsNames.Doer);
		var isMaritalDef = pawn.relations.DirectRelationExists(PawnRelationDefOf.Spouse, partner)
			? HistoryEventDefOf.GotLovin_Spouse
			: HistoryEventDefOf.GotLovin_NonSpouse;
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, doer));
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(isMaritalDef, doer));
	}

	public static void HandleStart(Pawn pawn, Pawn partner, bool isLoveEnhancedJob = false)
	{
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));

		// Highmates
		if (InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, partner) &&
			InteractionWorker_RomanceAttempt.TryCreatePsychicBondBetween(pawn, partner) &&
			(PawnUtility.ShouldSendNotificationAbout(pawn) || PawnUtility.ShouldSendNotificationAbout(partner)))
		{
			Find.LetterStack.ReceiveLetter("LetterPsychicBondCreatedLovinLabel".Translate(),
				"LetterPsychicBondCreatedLovinText".Translate(pawn.Named("BONDPAWN"), partner.Named("OTHERPAWN")),
				LetterDefOf.PositiveEvent, new LookTargets(pawn, partner));
		}

	}

	public static void HandleNeedsTick(Pawn pawn, int delta, int partnersCount = 2, bool isLoveEnhancedJob = false)
	{
		if (SRL_Settings.srlRecreation && pawn.needs?.joy != null)
		{
			if (isLoveEnhancedJob)
				partnersCount++;
			JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None, partnersCount);
		}

	}

	public static void HandleNeedsEnd(Pawn pawn, int partnersCount = 2, bool isLoveEnhancedJob = false)
	{
		// Mimicing internal VRE Highmates method
		if (ModLister.GetActiveModWithIdentifier("vanillaracesexpanded.highmate") != null)
		{
			Need lovinNeed = pawn.needs?.AllNeeds?.FirstOrDefault(n => n.def.defName == "VRE_Lovin");
			if (lovinNeed != null)
				lovinNeed.CurLevel = 1f;
		}

	}

	// Original method is non-static for some reason, so we will use this black reflection magic to get it for us
	private static readonly Func<JobDriver_Lovin, Pawn, int> VanillaMinTicks =
	AccessTools.MethodDelegate<Func<JobDriver_Lovin, Pawn, int>>(
		AccessTools.Method(typeof(JobDriver_Lovin), nameof(JobDriver_Lovin.GenerateRandomMinTicksToNextLovin)),
		virtualCall: false);

	public static int GenerateRandomMinTicksToNextLovin(Pawn pawn, float modifier = 1f)
	{
		return (int)(modifier * VanillaMinTicks(null, pawn));
	}

}

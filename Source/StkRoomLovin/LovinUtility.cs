using RimWorld;
using Verse;
using static RimWorld.MetalhorrorUtility;

namespace StkRoomLovin;
public static class LovinUtility
{
	public static bool IsLovinJob(this JobDef curJobDef)
	{
		return curJobDef == SrlDefOf.SrlLovinInitiator
			|| curJobDef == SrlDefOf.SrlLovinPartner
			|| curJobDef == SrlDefOf.SrlLovinSupport;
	}

	public static void HandleStart(Pawn pawn, Pawn partner, int loveEnhancedPawns = 0)
	{
		if (pawn == partner) return;
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));
	}

	public static void HandleNeedsTick(Pawn pawn, int delta, int partnersCount = 2, int loveEnhancedPawns = 0)
	{
		if (SRL_Settings.srlRecreation && pawn.needs?.joy != null)
		{
			JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None, partnersCount);
		}

	}

	public static void HandleNeedsEnd(Pawn pawn, int partnersCount = 2, int loveEnhancedPawns = 0)
	{
		// VRE Highmates support, mimicking its internal method TODO
		if (VREHighmatesActive)
		{
			Need lovinNeed = pawn.needs?.AllNeeds?.FirstOrDefault(n => n.def.defName == "VRE_Lovin");
			if (lovinNeed != null)
				lovinNeed.CurLevel = 1f;
		}

	}

	public static void HandleThoughts(Pawn pawn, Pawn partner, int loveEnhancedPawns = 0)
	{
		if (pawn == partner) return;

		// mimicking vanilla thoughts handling
		var memories = pawn.needs.mood?.thoughts.memories;

		// Vanilla lovin thought, used for social relations only
		var social = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
		social.moodPowerFactor = 0f;
		memories?.TryGainMemory(social, partner);

		// Modded lovin thought for mood: identical to vanilla but not personalized (doesn't spam moods)
		var mood = (Thought_Memory)ThoughtMaker.MakeThought(SrlDefOf.Stk_Mass_Lovin);
		if (loveEnhancedPawns != 0)	// TODO
			mood.moodPowerFactor = 1.5f;
		memories?.TryGainMemory(mood);

		var doer = pawn.Named(HistoryEventArgsNames.Doer);
		var isMaritalDef = RelationUtility.IsMarital(pawn, partner)
			? HistoryEventDefOf.GotLovin_Spouse
			: HistoryEventDefOf.GotLovin_NonSpouse;
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, doer));
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(isMaritalDef, doer));
	}

	public static void HandleFinish(Pawn pawn, Pawn partner, int loveEnhancedPawns = 0)
	{
		if (pawn == partner) return;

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

		// If there is no direct realtions, end here
		if (!LovePartnerRelationUtility.LovePartnerRelationExists(pawn, partner)) return;
		HandleHighmates(pawn, partner);
		HandlePregnancy(pawn, partner);
	}

	static void HandleHighmates(Pawn pawn, Pawn partner)
	{
		if (InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, partner) &&
			InteractionWorker_RomanceAttempt.TryCreatePsychicBondBetween(pawn, partner) &&
			(PawnUtility.ShouldSendNotificationAbout(pawn) || PawnUtility.ShouldSendNotificationAbout(partner)))
		{
			Find.LetterStack.ReceiveLetter("LetterPsychicBondCreatedLovinLabel".Translate(),
				"LetterPsychicBondCreatedLovinText".Translate(pawn.Named("BONDPAWN"), partner.Named("OTHERPAWN")),
				LetterDefOf.PositiveEvent, new LookTargets(pawn, partner));
		}

	}

	static void HandlePregnancy(Pawn pawn, Pawn partner)
	{
		if (!ModsConfig.BiotechActive)
			return;

		Pawn male = pawn.gender == Gender.Male ? pawn : (partner.gender == Gender.Male ? partner : null);
		Pawn female = pawn.gender == Gender.Female ? pawn : (partner.gender == Gender.Female ? partner : null);
		if (male == null || female == null || PregnancyUtility.GetPregnancyHediff(female) != null)
			return;

		if (!Rand.Chance(JobDriver_Lovin.PregnancyChance * PregnancyUtility.PregnancyChanceForPartners(female, male)))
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

	static bool VREHighmatesActive => ModLister.GetActiveModWithIdentifier("vanillaracesexpanded.highmate") != null;

}

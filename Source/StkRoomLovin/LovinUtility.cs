using RimWorld;
using Verse;
using static RimWorld.MetalhorrorUtility;

namespace StkRoomLovin;
public static class LovinUtility
{
	public const int TicksBeforeEnd = 300;	// When lovin: pawns will be culled before, end condition applies after
	public static bool IsLovinJob(this JobDef curJobDef)
	{
		return curJobDef == SrlDefOf.SrlLovinInitiator
			|| curJobDef == SrlDefOf.SrlLovinPartner
			|| curJobDef == SrlDefOf.SrlLovinSupport;
	}

	public static void HandleNeedsTick(Pawn pawn, int delta, int partnersCount = 2, int loveEnhancedPawns = 0)
	{
		// TODO love enhancer
		if (SRL_Settings.srlRecreation && pawn.needs?.joy != null)
			JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None, partnersCount);
	}

	static bool? _vreHighmatesActive;	// This will hopefully reduce unnecesary load, when pawns request the mod
	static bool VREHighmatesActive => _vreHighmatesActive ??= ModLister.GetActiveModWithIdentifier("vanillaracesexpanded.highmate") != null;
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

	// Handle effects between 2 pawns, must be used by all parties
	public static void HandleThoughts(Pawn pawn, Pawn partner, int loveEnhancedPawns = 0)
	{
		if (pawn == partner) return;

		// Vanilla lovin thought, used for social relations only
		var memories = pawn.needs.mood?.thoughts.memories;
		var social = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
		social.moodPowerFactor = 0f;
		memories?.TryGainMemory(social, partner);

		// Modded lovin thought for mood: identical to vanilla but not personalized (doesn't spam moods)
		var mood = (Thought_Memory)ThoughtMaker.MakeThought(SrlDefOf.Stk_Mass_Lovin);
		// TODO love enhancer
		if (loveEnhancedPawns != 0)
			mood.moodPowerFactor = 1.5f;
		memories?.TryGainMemory(mood);

		// History record, pretty sure is impacted by Ideology
		var doer = pawn.Named(HistoryEventArgsNames.Doer);
		var isMaritalDef = RelationUtility.IsMarital(pawn, partner)
			? HistoryEventDefOf.GotLovin_Spouse
			: HistoryEventDefOf.GotLovin_NonSpouse;
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, doer));
		Find.HistoryEventsManager.RecordEvent(new HistoryEvent(isMaritalDef, doer));
	}

	// Handle effects between 2 pawns, used only by one pawn and affects another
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

		// If there is no direct realtions end here to avoid mass bonding or pregnancies between non-related
		if (!LovePartnerRelationUtility.LovePartnerRelationExists(pawn, partner)) return;
		HandleHighmates(pawn, partner);
		HandlePregnancy(pawn, partner);
	}

	// From vanilla lovin' toil
	public static void HandleHighmates(Pawn pawn, Pawn partner)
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

	// From vanilla lovin' toil
	public static void HandlePregnancy(Pawn pawn, Pawn partner)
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

}

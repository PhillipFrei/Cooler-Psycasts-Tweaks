using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace CoolerPsycastsTweaks
{
    /// <summary>
    /// Learn's choice is made before queuing the cast. Closing the window does
    /// not queue a job, so neither the 30% psyfocus cost nor the original
    /// Archotech-activity comp gets activated on cancellation.
    /// </summary>
    [HarmonyPatch(typeof(Ability), nameof(Ability.QueueCastingJob),
        new Type[] { typeof(LocalTargetInfo), typeof(LocalTargetInfo) })]
    public static class LearnBeforeCastPatch
    {
        private static readonly HashSet<Ability> ContinueWithoutPrompt = new HashSet<Ability>();

        public static bool Prefix(Ability __instance, LocalTargetInfo target,
            LocalTargetInfo destination)
        {
            if (__instance?.def?.defName != "CoolPsycasts_Learn" ||
                __instance.pawn?.Faction != Faction.OfPlayer ||
                ContinueWithoutPrompt.Contains(__instance))
                return true;

            CompAbilityEffect_ChooseSkill comp =
                __instance.CompOfType<CompAbilityEffect_ChooseSkill>();
            if (comp == null || !__instance.CanQueueCast || !__instance.CanApplyOn(target))
                return true;

            Pawn recipient = comp.ResolveTarget(target);
            if (recipient == null || !comp.NeedsAdultSkillChoice(recipient))
                return true;

            List<SkillDef> choices = comp.AvailableSkills(recipient);
            if (choices.Count == 0) return true;

            Find.WindowStack.Add(new Dialog_LearnSkill(recipient, choices, skill =>
            {
                // In unusual UI/mod interactions the original target may no
                // longer be valid when the user confirms.
                if (!__instance.CanQueueCast || !__instance.CanApplyOn(target) ||
                    comp.ResolveTarget(target) != recipient) return;

                LearnChoiceState state = Current.Game?.GetComponent<LearnChoiceState>();
                if (state == null)
                {
                    Log.Error("[Cooler Psycasts Tweaks] Learn choice storage is unavailable.");
                    return;
                }

                state.Store(__instance.pawn, recipient, skill);
                ContinueWithoutPrompt.Add(__instance);
                try
                {
                    __instance.QueueCastingJob(target, destination);
                }
                finally
                {
                    ContinueWithoutPrompt.Remove(__instance);
                }
            }));

            // No cast happens until a skill is explicitly confirmed.
            return false;
        }
    }

    /// <summary>
    /// A conventional persistent Window replaces FloatMenu, which could
    /// disappear merely from moving the cursor outside its bounds.
    /// </summary>
    public sealed class Dialog_LearnSkill : Window
    {
        private readonly Pawn recipient;
        private readonly List<SkillDef> skills;
        private readonly Action<SkillDef> onConfirm;
        private readonly Action onCancel;
        private Vector2 scrollPosition;
        private SkillDef selected;
        private bool confirmed;

        public override Vector2 InitialSize => new Vector2(550f, 630f);

        public Dialog_LearnSkill(Pawn recipient, List<SkillDef> skills,
            Action<SkillDef> onConfirm, Action onCancel = null)
        {
            this.recipient = recipient;
            this.skills = skills;
            this.onConfirm = onConfirm;
            this.onCancel = onCancel;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnAccept = false;
            closeOnCancel = false;
            doCloseX = true;
            draggable = true;
        }

        public override void DoWindowContents(Rect rect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, rect.width - 35f, 38f),
                "Learn – Fertigkeit wählen");
            Text.Font = GameFont.Small;

            Widgets.Label(new Rect(0f, 41f, rect.width, 45f),
                "Ziel: " + (recipient?.LabelShortCap ?? "–") +
                "    Wähle eine Fertigkeit. Der Zauber beginnt erst nach Bestätigung.");

            float top = 91f;
            float bottom = 63f;
            Rect scrollArea = new Rect(0f, top, rect.width, rect.height - top - bottom);
            const float rowHeight = 38f;
            Rect view = new Rect(0f, 0f, scrollArea.width - 18f,
                skills.Count * rowHeight);
            Widgets.BeginScrollView(scrollArea, ref scrollPosition, view);
            for (int i = 0; i < skills.Count; i++)
            {
                SkillDef skill = skills[i];
                Rect row = new Rect(0f, i * rowHeight, view.width, rowHeight - 3f);
                string text = (selected == skill ? "✓  " : "    ") + skill.LabelCap;
                if (Widgets.ButtonText(row, text))
                    selected = skill;
            }
            Widgets.EndScrollView();

            float buttonY = rect.height - 43f;
            if (Widgets.ButtonText(new Rect(0f, buttonY, 170f, 36f), "Abbrechen"))
                Close();

            if (selected == null)
                GUI.color = Color.gray;
            bool confirmClicked = Widgets.ButtonText(
                new Rect(rect.width - 185f, buttonY, 185f, 36f), "Bestätigen");
            GUI.color = Color.white;
            if (confirmClicked && selected != null)
            {
                SkillDef chosen = selected;
                confirmed = true;
                Close();
                onConfirm?.Invoke(chosen);
            }
        }

        public override void PostClose()
        {
            base.PostClose();
            if (!confirmed) onCancel?.Invoke();
        }
    }

    /// <summary>
    /// Persists the pending skill between saving and completing the cast.
    /// AbilityComps are rebuilt by RimWorld during load and cannot reliably
    /// keep this pre-cast choice on their own.
    /// </summary>
    public sealed class LearnChoiceState : GameComponent
    {
        private List<LearnChoiceRecord> pending = new List<LearnChoiceRecord>();

        public LearnChoiceState(Game game) { }

        public void Store(Pawn caster, Pawn target, SkillDef skill)
        {
            if (caster == null || target == null || skill == null) return;
            pending.RemoveAll(r => r.casterId == caster.ThingID);
            pending.Add(new LearnChoiceRecord
            {
                casterId = caster.ThingID,
                targetId = target.ThingID,
                skill = skill,
                storedTick = Find.TickManager.TicksGame
            });
        }

        public SkillDef Consume(Pawn caster, Pawn target)
        {
            if (caster == null || target == null) return null;
            int index = pending.FindIndex(r =>
                r.casterId == caster.ThingID && r.targetId == target.ThingID);
            if (index < 0) return null;
            LearnChoiceRecord record = pending[index];
            pending.RemoveAt(index);
            // Old interrupted casts should not influence unrelated later casts.
            if (Find.TickManager.TicksGame - record.storedTick > 12000)
                return null;
            return record.skill;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref pending, "CPT_pendingLearnChoices", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && pending == null)
                pending = new List<LearnChoiceRecord>();
        }
    }

    public sealed class LearnChoiceRecord : IExposable
    {
        public string casterId;
        public string targetId;
        public SkillDef skill;
        public int storedTick;

        public void ExposeData()
        {
            Scribe_Values.Look(ref casterId, "casterId");
            Scribe_Values.Look(ref targetId, "targetId");
            Scribe_Defs.Look(ref skill, "skill");
            Scribe_Values.Look(ref storedTick, "storedTick");
        }
    }

    public sealed class CompAbilityEffect_ChooseSkill : CompAbilityEffect
    {
        public new CompProperties_ChooseSkill Props => (CompProperties_ChooseSkill)props;

        public Pawn ResolveTarget(LocalTargetInfo target)
        {
            if (target.Thing is Pawn pawn)
                return pawn;

            if (target.Thing is Building building)
            {
                ThingOwner owner = building.TryGetInnerInteractableThingOwner();
                return owner?.FirstOrDefault(t => t is Pawn) as Pawn;
            }
            return null;
        }

        public bool NeedsAdultSkillChoice(Pawn pawn)
        {
            if (pawn == null) return false;
            Need learning = pawn.needs?.TryGetNeed(NeedDefOf.Learning);
            return pawn.ageTracker.Adult || learning == null;
        }

        public List<SkillDef> AvailableSkills(Pawn pawn)
        {
            if (pawn?.skills == null) return new List<SkillDef>();
            return DefDatabase<SkillDef>.AllDefs
                .Where(skill => pawn.skills.GetSkill(skill) != null &&
                                !pawn.skills.GetSkill(skill).TotallyDisabled)
                .OrderBy(skill => skill.label)
                .ToList();
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn pawn = ResolveTarget(target);
            return pawn != null && !pawn.Dead && pawn.skills != null;
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn pawn = ResolveTarget(target);
            if (pawn == null || pawn.Dead || pawn.skills == null) return;

            float psychicSensitivity = pawn.GetStatValue(StatDefOf.PsychicSensitivity);
            Need learning = pawn.needs?.TryGetNeed(NeedDefOf.Learning);

            // Preserve the original Cooler Psycasts effect on children.
            if (!pawn.ageTracker.Adult && learning != null)
            {
                learning.CurLevelPercentage = 1f;
                int oldTier = pawn.ageTracker.GrowthTier;
                pawn.ageTracker.growthPoints += psychicSensitivity *
                    parent.pawn.GetStatValue(StatDefOf.PsychicSensitivity);
                if (pawn.ageTracker.GrowthTier > oldTier)
                    Messages.Message(pawn.NameShortColored + " reached growth tier " +
                        pawn.ageTracker.GrowthTier + ".", MessageTypeDefOf.PositiveEvent);
                return;
            }

            List<SkillDef> choices = AvailableSkills(pawn);
            if (choices.Count == 0) return;

            // AI abilities have no player-facing dialog.
            if (parent.pawn.Faction != Faction.OfPlayer)
            {
                GrantExperience(pawn, choices.RandomElement(), psychicSensitivity);
                return;
            }

            SkillDef queuedChoice = Current.Game?.GetComponent<LearnChoiceState>()
                ?.Consume(parent.pawn, pawn);
            if (queuedChoice != null && choices.Contains(queuedChoice))
            {
                GrantExperience(pawn, queuedChoice, psychicSensitivity);
                return;
            }

            // Fallback for other mods/scripts that bypass QueueCastingJob:
            // still show a persistent dialog instead of silently randomizing.
            // Unlike normal player casting, this path is already activated;
            // cancel restores its psyfocus as far as the game permits.
            float refundPsyfocus = parent.FinalPsyfocusCost(target);
            Pawn caster = parent.pawn;
            Find.WindowStack.Add(new Dialog_LearnSkill(pawn, choices,
                skill =>
                {
                    if (!pawn.Dead && pawn.skills != null &&
                        pawn.skills.GetSkill(skill) != null &&
                        !pawn.skills.GetSkill(skill).TotallyDisabled)
                        GrantExperience(pawn, skill, psychicSensitivity);
                },
                () =>
                {
                    if (caster?.psychicEntropy != null && refundPsyfocus > 0f)
                        caster.psychicEntropy.OffsetPsyfocusDirectly(refundPsyfocus);
                    if (parent.CooldownTicksRemaining > 0)
                        parent.StartCooldown(0);
                }));
        }

        private void GrantExperience(Pawn pawn, SkillDef skill, float psychicSensitivity)
        {
            float xp = Props.baseAmount * psychicSensitivity;
            pawn.skills.GetSkill(skill).Learn(xp);
            Messages.Message(pawn.NameShortColored + ": " + skill.LabelCap +
                " (" + xp.ToString("0") + " Basis-XP)", MessageTypeDefOf.PositiveEvent);
        }
    }

    public sealed class CompProperties_ChooseSkill : CompProperties_AbilityEffect
    {
        public int baseAmount = 10000;

        public CompProperties_ChooseSkill()
        {
            compClass = typeof(CompAbilityEffect_ChooseSkill);
        }
    }
}

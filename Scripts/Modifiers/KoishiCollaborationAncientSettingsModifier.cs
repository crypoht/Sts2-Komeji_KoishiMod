using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace KomeijiKoishi.Modifiers;

public sealed class KoishiCollaborationAncientSettingsModifier : ModifierModel
{
    public override bool ShouldReceiveCombatHooks => false;

    [SavedProperty] public bool UnlockCompendiumWithoutRequiredMods { get; private set; }
    [SavedProperty] public bool AllowKoishiToMeetOwnAncient { get; private set; }

    public void SetSettings(bool unlockCompendiumWithoutRequiredMods, bool allowKoishiToMeetOwnAncient)
    {
        UnlockCompendiumWithoutRequiredMods = unlockCompendiumWithoutRequiredMods;
        AllowKoishiToMeetOwnAncient = allowKoishiToMeetOwnAncient;
    }
}

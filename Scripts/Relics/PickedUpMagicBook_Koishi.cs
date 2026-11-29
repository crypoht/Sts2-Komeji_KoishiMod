using Godot;
using BaseLib.Utils;
using KomeijiKoishi.Pools;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;

namespace KomeijiKoishi.Relics;

[Pool(typeof(KoishiSharedRelicPool))]
public sealed class PickedUpMagicBook_Koishi : KoishiCollaborationRelic
{
    private const int CardsPerStrength = 11;
    private const string CardsPerStrengthKey = "CardsPerStrength";
    private const int MaxPreviewCards = 8;
    private static readonly SemaphoreSlim CopyQueue = new(1, 1);

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar(CardsPerStrengthKey, CardsPerStrength)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];

    public override async Task BeforeCombatStart()
    {
        int cardsPerStrength = DynamicVars[CardsPerStrengthKey].IntValue;
        int strength = cardsPerStrength > 0
            ? PileType.Deck.GetPile(Owner).Cards.Count / cardsPerStrength
            : 0;
        if (strength <= 0)
            return;

        Flash();
        await PowerCmd.Apply<StrengthPower>(
            new ThrowingPlayerChoiceContext(), Owner.Creature, strength, Owner.Creature, null, false);
    }

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        if (room is not RestSiteRoom || Owner.Creature.IsDead)
            return Task.CompletedTask;

        List<CardModel> snapshot = PileType.Deck.GetPile(Owner).Cards.ToList();
        if (snapshot.Count == 0)
            return Task.CompletedTask;

        TaskHelper.RunSafely(CopyDeckAfterEnteringRestSite(snapshot));
        return Task.CompletedTask;
    }

    private async Task CopyDeckAfterEnteringRestSite(IReadOnlyList<CardModel> snapshot)
    {
        await CopyQueue.WaitAsync();
        try
        {
            SceneTree sceneTree = (SceneTree)Engine.GetMainLoop();
            await sceneTree.ToSignal(sceneTree, SceneTree.SignalName.ProcessFrame);

            Flash();
            List<CardModel> copies = snapshot
                .Select(card => Owner.RunState.CloneCard(card))
                .ToList();
            IReadOnlyList<CardPileAddResult> results = await CardPileCmd.Add(
                copies, PileType.Deck, CardPilePosition.Bottom, this, false);

            List<CardPileAddResult> previewResults = results
                .Take(MaxPreviewCards)
                .ToList();
            if (previewResults.Count > 0)
            {
                const float previewDuration = 1.0f;
                CardCmd.PreviewCardPileAdd(
                    previewResults, previewDuration, CardPreviewStyle.MessyLayout);
                await Cmd.Wait(0.4f);
            }
        }
        finally
        {
            CopyQueue.Release();
        }
    }
}

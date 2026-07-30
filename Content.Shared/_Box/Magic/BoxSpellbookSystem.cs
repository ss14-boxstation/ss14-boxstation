using Content.Shared._Box.Magic.Components;
using Content.Shared.Charges.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.Chat;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Speech;
using Content.Shared.Speech.Muting;
using Content.Shared.Timing;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;

namespace Content.Shared._Box.Magic;

public sealed class BoxSpellbookSystem : EntitySystem
{
    [Dependency] private readonly SharedChatSystem _chat = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedChargesSystem _sharedCharges = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly UseDelaySystem _useDelay = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = default!;
    public override void Initialize()
    {
        SubscribeLocalEvent<OnClickSpellbookComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<OnClickTouchSpellbookComponent, AfterInteractEvent>(OnAfterInteractTouch);
        SubscribeLocalEvent<OnUseSpellbookComponent, UseInHandEvent>(OnUse);
    }
    private void OnAfterInteract(Entity<OnClickSpellbookComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;

        if (!BeforeCasting(user, ent))
            return;

        // This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.Event;

        if (compEvent is not {} ev)
            return;

        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        ev.Target = args.ClickLocation;
        ev.Performer = args.User;

        RaiseLocalEvent((object)ev);
        // It scares me.

        if (!ev.Handled)
            return;

        _useDelay.TryResetDelay(ent);

        AfterCasting(args.User, ent, ent.Comp.Sentence, ent.Comp.Sound);

        args.Handled = true;
    }
    private void OnUse(Entity<OnUseSpellbookComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;

        if (!BeforeCasting(user, ent))
            return;

        // This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.Event;

        if (compEvent is not { } ev)
            return;

        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        ev.Performer = args.User;

        RaiseLocalEvent((object)ev);
        // It scares me.

        if (!ev.Handled)
            return;

        AfterCasting(args.User, ent, ent.Comp.Sentence, ent.Comp.Sound);

        args.Handled = true;
    }
    private void OnAfterInteractTouch(Entity<OnClickTouchSpellbookComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;

        if (!BeforeCasting(user, ent))
            return;

        if (args.Target == null)
            return;

        if (args.Target.Equals(args.User) && !ent.Comp.CanTargetSelf)
            return;

        EntityUid target = (EntityUid)args.Target;

        if (_whitelist.IsWhitelistFail(ent.Comp.Whitelist, target))
            return;

        if (_whitelist.IsWhitelistPass(ent.Comp.Blacklist, target))
            return;

        if (!target.IsValid() || Deleted(target))
            return;

        if (!_interaction.InRangeUnobstructed(user, target, ent.Comp.Range ?? 10))
            return;

        // This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.Event;

        if (compEvent is not { } ev)
            return;

        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        if (args.Target != null)
            ev.Target = (EntityUid)args.Target;
        ev.Performer = args.User;

        RaiseLocalEvent((object)ev);
        // It scares me.

        if (!ev.Handled)
            return;

        _useDelay.TryResetDelay(ent);

        AfterCasting(args.User, ent, ent.Comp.Sentence, ent.Comp.Sound);

        args.Handled = true;
    }
    /// <summary>
    /// Generic pre-cast actions, returns true if able to cast, false if not.
    /// </summary>
    private bool BeforeCasting(EntityUid caster, EntityUid item)
    {
        if (_sharedCharges.IsEmpty(item))
        {
            _popup.PopupClient(Loc.GetString("emag-no-charges"), caster, caster);
            return false;
        }

        if (_useDelay.IsDelayed(item))
            return false;

        return true;
    }

    /// <summary>
    /// Generic post-cast actions: Consumes item charge, speaks incantation, plays sound effect.
    /// </summary>
    private void AfterCasting(EntityUid caster, EntityUid item, LocId? sentence, SoundSpecifier? sound)
    {
        _sharedCharges.TryUseCharge(item);
        if (!string.IsNullOrWhiteSpace(sentence))
        {
            if (HasComp<SpeechComponent>(caster) && !HasComp<MutedComponent>(caster))
            {
                _chat.TrySendInGameICMessage(caster, Loc.GetString(sentence), InGameICChatType.Speak, false);
            }
        }

        _audio.PlayPredicted(sound, caster, caster);
    }
}

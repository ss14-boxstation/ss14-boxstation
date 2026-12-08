using Content.Shared._Dusk.Magic.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.Chat;
using Content.Shared.Chat.Prototypes;
using Content.Shared.DoAfter;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Magic;
using Content.Shared.Popups;
using Content.Shared.Speech;
using Content.Shared.Speech.Muting;
using Content.Shared.Timing;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Dusk.Magic;

/// <summary>
/// System for handling spell usage by <see cref="SpellOnUseComponent"/>, <see cref="SpellOnClickComponent"/>, and <see cref="SpellOnTouchComponent"/>.
/// The spells themselves are handled in <see cref="SharedMagicSystem"/>, not here.
/// </summary>
public sealed class SpellToolSystem : EntitySystem
{
    [Dependency] private readonly SharedChatSystem _chat = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedChargesSystem _sharedCharges = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly UseDelaySystem _useDelay = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfterSystem = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    public override void Initialize()
    {
        SubscribeLocalEvent<SpellOnUseComponent, UseInHandEvent>(OnUse);
        SubscribeLocalEvent<SpellOnUseComponent, SpellToolUseDoAfterEvent>(OnUseDoAfter);

        SubscribeLocalEvent<SpellOnTouchComponent, AfterInteractEvent>(OnTouchAfterInteract);
        SubscribeLocalEvent<SpellOnTouchComponent, SpellToolClickDoAfterEvent>(CastTouchSpell);

        SubscribeLocalEvent<SpellOnClickComponent, AfterInteractEvent>(OnClickAfterInteract);
        SubscribeLocalEvent<SpellOnClickComponent, SpellToolClickDoAfterEvent>(CastClickSpell);
    }
    #region On-use Spells
    private void OnUse(Entity<SpellOnUseComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        args.ApplyDelay = false;

        if (!BeforeCasting(args.User, ent))
            return;

        var doAfterTime = ent.Comp.CastTime;

        var success = _doAfterSystem.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, doAfterTime, new SpellToolUseDoAfterEvent(), ent.Owner, target: args.User, used: ent.Owner)
        {
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true,
            BreakOnDropItem = true,
            BreakOnHandChange = true,
            BreakOnWeightlessMove = true
        });

        if (ent.Comp.CastTime > 0 && success) //Only show the start-casting popup if the doAfter is visible
        {
            _popup.PopupPredicted(Loc.GetString(ent.Comp.StartCastPopupSelf), Loc.GetString(ent.Comp.StartCastPopupOthers, ("caster", args.User)), args.User, args.User, ent.Comp.StartCastPopupType);
        }

        args.Handled = true;
    }
    private void OnUseDoAfter(Entity<SpellOnUseComponent> ent, ref SpellToolUseDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        // Start: This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.Event;

        if (compEvent is not { } ev)
            return;
        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        ev.Performer = args.User;

        RaiseLocalEvent(args.User, (object)ev, broadcast: true);
        // End

        if (!ev.Handled)
            return;

        AfterCasting(args.User, ent.Owner, ent.Comp.Sentence, ent.Comp.Emote, ent.Comp.Sound);

        args.Handled = true;
    }
    #endregion

    #region Touch spells
    private void OnTouchAfterInteract(Entity<SpellOnTouchComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled)
            return;

        if (!BeforeCasting(args.User, ent))
            return;

        if (args.Target == null)
            return;

        if (args.Target.Equals(args.User) && !ent.Comp.CanTargetSelf)
            return;

        var target = args.Target.Value;

        if (_whitelist.IsWhitelistFail(ent.Comp.Whitelist, target))
            return;

        if (_whitelist.IsWhitelistPass(ent.Comp.Blacklist, target))
            return;

        if (!_interaction.InRangeUnobstructed(args.User, target, ent.Comp.Range))
            return;

        var doAfterTime = ent.Comp.CastTime;

        var success = _doAfterSystem.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, doAfterTime, new SpellToolClickDoAfterEvent(), ent.Owner, target: args.Target, used: ent.Owner)
        {
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true,
            BreakOnDropItem = true,
            BreakOnHandChange = true,
            BreakOnWeightlessMove = true,
            CancelDuplicate = true,
            DuplicateCondition = DuplicateConditions.SameEvent,
            DistanceThreshold = ent.Comp.Range
        });

        if (ent.Comp.CastTime > 0 && success) //Only show the start-casting popups if the doAfter is visible
        {
            _popup.PopupPredicted(Loc.GetString(ent.Comp.StartCastPopupSelf), Loc.GetString(ent.Comp.StartCastPopupOthers, ("caster", args.User)), args.User, args.User, ent.Comp.StartCastPopupType);
            _popup.PopupPredicted(Loc.GetString(ent.Comp.StartCastPopupTarget, ("caster", args.User)), Loc.GetString(ent.Comp.StartCastPopupTargetOthers, ("target", target)), target, target, ent.Comp.StartCastPopupTargetType);
            // Show popup to target. PopupPredicted doesn't like showing recipientMessage to if the target is not the user.
            _popup.PopupEntity(Loc.GetString(ent.Comp.StartCastPopupTarget, ("caster", args.User)), target, Filter.Empty().FromEntities(target), false, ent.Comp.StartCastPopupTargetType);
        }
        args.Handled = true;
    }

    private void CastTouchSpell(Entity<SpellOnTouchComponent> ent, ref SpellToolClickDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        if (args.Target == null)
            return;

        EntityUid target = (EntityUid)args.Target;

        if (!target.IsValid() || Deleted(target))
            return;

        // Start: This code is adapted from SharedActionSystem.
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
        // End

        if (!ev.Handled)
            return;

        AfterCasting(args.User, ent.Owner, ent.Comp.Sentence, ent.Comp.Emote, ent.Comp.Sound);

        args.Handled = true;
    }
    #endregion

    #region On-click spells
    private void OnClickAfterInteract(Entity<SpellOnClickComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled)
            return;

        if (!BeforeCasting(args.User, ent))
            return;

        var doAfterTime = ent.Comp.CastTime;

        var success = _doAfterSystem.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, doAfterTime, new SpellToolClickDoAfterEvent() { ClickLocation = _transform.ToMapCoordinates(args.ClickLocation) }, ent.Owner, used: ent.Owner)
        {
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true,
            BreakOnDropItem = true,
            BreakOnHandChange = true,
            BreakOnWeightlessMove = true,
            CancelDuplicate = true,
            DuplicateCondition = DuplicateConditions.SameEvent,
        });

        if (ent.Comp.CastTime > 0 && success) //Only show the start-casting popup if the doAfter is visible
        {
            _popup.PopupPredicted(Loc.GetString(ent.Comp.StartCastPopupSelf), Loc.GetString(ent.Comp.StartCastPopupOthers, ("caster", args.User)), args.User, args.User, ent.Comp.StartCastPopupType);
        }

        args.Handled = true;
    }

    private void CastClickSpell(Entity<SpellOnClickComponent> ent, ref SpellToolClickDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        // Start: This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.Event;

        if (compEvent is not { } ev)
            return;

        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        ev.Target = _transform.ToCoordinates(args.ClickLocation);
        ev.Performer = args.User;

        RaiseLocalEvent((object)ev);
        //End

        if (!ev.Handled)
            return;

        AfterCasting(args.User, ent.Owner, ent.Comp.Sentence, ent.Comp.Emote, ent.Comp.Sound);

        args.Handled = true;
    }
    #endregion

    /// <summary>
    /// Generic pre-cast actions, checking for delay/charges. Returns true if able to cast, false if not.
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
    /// Generic post-cast actions: Consumes item charge, resets item delay, speaks incantation, plays sound effect.
    /// </summary>
    private void AfterCasting(EntityUid caster, EntityUid item, LocId? sentence, ProtoId<EmotePrototype>? emote, SoundSpecifier? sound)
    {
        _useDelay.TryResetDelay(item);
        _sharedCharges.TryUseCharge(item);
        if (!string.IsNullOrWhiteSpace(sentence))
        {
            if (HasComp<SpeechComponent>(caster) && !HasComp<MutedComponent>(caster))
            {
                _chat.TrySendInGameICMessage(caster, Loc.GetString(sentence), InGameICChatType.Speak, false);
            }
        }
        if (emote != null)
            _chat.TryEmoteWithChat(caster, emote);
        _audio.PlayPredicted(sound, caster, caster); //TODO: #43535 fixes projectile spells not playing their audio for the client.
    }
}

/// <summary>
/// DoAfter for on-use spell casting.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class SpellToolUseDoAfterEvent : SimpleDoAfterEvent
{
}

/// <summary>
/// DoAfter for click/touch spell casting. These two components should not be combined, so they share the same DoAfter event.
/// </summary>
[Serializable, NetSerializable]
public sealed partial class SpellToolClickDoAfterEvent : DoAfterEvent
{
    public MapCoordinates ClickLocation;
    public override SpellToolClickDoAfterEvent Clone() => this;
}


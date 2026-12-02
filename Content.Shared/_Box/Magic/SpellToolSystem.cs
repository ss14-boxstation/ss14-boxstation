using Content.Shared._Box.BloodBound;
using Content.Shared._Box.Magic.Components;
using Content.Shared.Charges.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.Chat;
using Content.Shared.DoAfter;
using Content.Shared.IdentityManagement;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Prying.Systems;
using Content.Shared.Speech;
using Content.Shared.Speech.Muting;
using Content.Shared.Timing;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Serialization;
using System.Numerics;
using System.Reflection.Metadata.Ecma335;

namespace Content.Shared._Box.Magic;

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
    private EntityQuery<SpellToolComponent> _spellToolQuery;
    public override void Initialize()
    {
        _spellToolQuery = GetEntityQuery<SpellToolComponent>();
        SubscribeLocalEvent<SpellToolComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<SpellToolComponent, SpellToolClickDoAfterEvent>(OnAfterInteractDoAfter);
        SubscribeLocalEvent<SpellToolComponent, UseInHandEvent>(OnUse);
        SubscribeLocalEvent<SpellToolComponent, SpellToolUseDoAfterEvent>(OnUseDoAfter);
    }
    private void OnUse(Entity<SpellToolComponent> ent, ref UseInHandEvent args)
    {
        if (ent.Comp.UseSpell == null)
            return;

        if (!BeforeCasting(args.User, ent))
            return;

        var doAfterTime = ent.Comp.CastTime;

        _doAfterSystem.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, doAfterTime, new SpellToolUseDoAfterEvent(), ent.Owner, target: args.User, used: ent.Owner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            BreakOnDropItem = true,
            BreakOnHandChange = true,
            BreakOnWeightlessMove = true
        });
    }
    private void OnUseDoAfter(Entity<SpellToolComponent> ent, ref SpellToolUseDoAfterEvent args)
    {
        if (args.Handled)
            return;

        if (ent.Comp.CastTime != TimeSpan.Zero && !args.DoAfter.Completed)
            return;

        if (ent.Comp.UseSpell == null)
            return;

        var user = args.User;

        if (!BeforeCasting(user, ent))
            return;

        // This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.UseSpell.Event;

        if (compEvent is not { } ev)
            return;

        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        ev.Performer = args.User;

        RaiseLocalEvent(args.User, (object)ev, broadcast: true);
        // It scares me.

        if (!ev.Handled)
            return;

        AfterCasting(args.User, ent, ent.Comp.UseSpell.Sentence, ent.Comp.UseSpell.Sound);

        args.Handled = true;
    }

    private void OnAfterInteract(Entity<SpellToolComponent> ent, ref AfterInteractEvent args)
    {
        if (ent.Comp.ClickSpell == null && ent.Comp.TouchSpell == null)
            return;

        if (!BeforeCasting(args.User, ent))
            return;

        var doAfterTime = ent.Comp.CastTime;

        _doAfterSystem.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, doAfterTime, new SpellToolClickDoAfterEvent() { ClickLocation = _transform.ToMapCoordinates(args.ClickLocation) }, ent.Owner, target: args.Target, used: ent.Owner)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            BreakOnDropItem = true,
            BreakOnHandChange = true,
            BreakOnWeightlessMove = true
        });
    }

    private void OnAfterInteractDoAfter(Entity<SpellToolComponent> ent, ref SpellToolClickDoAfterEvent args)
    {
        if (args.Handled)
            return;

        if (ent.Comp.CastTime != TimeSpan.Zero && !args.DoAfter.Completed)
            return;

        if (!TryCastTouchSpell(ent, ref args))
        {
            TryCastClickSpell(ent, ref args);
        }
    }

    private bool TryCastTouchSpell(Entity<SpellToolComponent> ent, ref SpellToolClickDoAfterEvent args)
    {
        if (args.Handled)
            return false;

        if (ent.Comp.TouchSpell == null)
            return false;

        if (args.Target == null)
        {
            return false;
        }

        if (args.Target.Equals(args.User) && !ent.Comp.TouchSpell.CanTargetSelf)
            return false;

        EntityUid target = (EntityUid)args.Target;

        if (_whitelist.IsWhitelistFail(ent.Comp.TouchSpell.Whitelist, target))
            return false;

        if (_whitelist.IsWhitelistPass(ent.Comp.TouchSpell.Blacklist, target))
            return false;

        if (!target.IsValid() || Deleted(target))
            return false;

        if (!_interaction.InRangeUnobstructed(args.User, target, ent.Comp.TouchSpell.Range ?? 10))
            return ent.Comp.ClickSpell?.PrioritizeTouch ?? false; // If this variable is true, the Click spell will only be cast when targeting an empty space. If an entity is clicked while out of range, nothing will happen.

        // This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.TouchSpell.Event;

        if (compEvent is not { } ev)
            return false;

        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        if (args.Target != null)
            ev.Target = (EntityUid)args.Target;
        ev.Performer = args.User;

        RaiseLocalEvent((object)ev);

        if (!ev.Handled)
            return false;

        _useDelay.TryResetDelay(ent);

        AfterCasting(args.User, ent, ent.Comp.TouchSpell.Sentence, ent.Comp.TouchSpell.Sound);

        args.Handled = true;

        return true;
    }

    private bool TryCastClickSpell(Entity<SpellToolComponent> ent, ref SpellToolClickDoAfterEvent args)
    {
        if (args.Handled)
            return false;

        if (ent.Comp.ClickSpell == null)
            return false;

        // This code is adapted from SharedActionSystem.
        var compEvent = ent.Comp.ClickSpell.Event;

        if (compEvent is not { } ev)
            return false;

        ev.Performer = args.User;

        // This here is required because of client-side prediction (RaisePredictiveEvent results in event re-use).
        ev.Handled = false;
        ev.Target = _transform.ToCoordinates(args.ClickLocation);
        ev.Performer = args.User;

        RaiseLocalEvent((object)ev);

        if (!ev.Handled)
            return false;

        _useDelay.TryResetDelay(ent);

        AfterCasting(args.User, ent, ent.Comp.ClickSpell.Sentence, ent.Comp.ClickSpell.Sound);

        args.Handled = true;

        return true;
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
    private void AfterCasting(EntityUid caster, Entity<SpellToolComponent> item, LocId? sentence, SoundSpecifier? sound)
    {
        _sharedCharges.TryUseCharge(item.Owner);
        if (!string.IsNullOrWhiteSpace(sentence))
        {
            if (HasComp<SpeechComponent>(caster) && !HasComp<MutedComponent>(caster))
            {
                _chat.TrySendInGameICMessage(caster, Loc.GetString(sentence), InGameICChatType.Speak, false);
            }
        }
        _audio.PlayPredicted(sound, caster, caster); //TODO: Cherry-pick #43535 so that projectile spells play their audio for the client.
    }
}

[Serializable, NetSerializable]
public sealed partial class SpellToolUseDoAfterEvent : SimpleDoAfterEvent;

[Serializable, NetSerializable]
public sealed partial class SpellToolClickDoAfterEvent : DoAfterEvent
{
    public MapCoordinates ClickLocation;
    public override SpellToolClickDoAfterEvent Clone() => this;
}


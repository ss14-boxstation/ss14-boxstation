using Content.Shared._Box.Magic.Components;
using Content.Shared.Charges.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.Chat;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Magic.Events;
using Content.Shared.Popups;
using Content.Shared.Speech;
using Content.Shared.Speech.Muting;
using Content.Shared.Timing;
using Robust.Shared.Audio.Systems;

namespace Content.Shared._Box.Magic;

public sealed class OnClickSpellbookSystem : EntitySystem
{
    [Dependency] private readonly SharedChatSystem _chat = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedChargesSystem _sharedCharges = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly UseDelaySystem _useDelay = default!;
    public override void Initialize()
    {
        //SubscribeLocalEvent<SpellbookComponent, MapInitEvent>(OnInit, before: [typeof(SharedMagicSystem)]);
        SubscribeLocalEvent<BoxSpellbookComponent, AfterInteractEvent>(OnAfterInteract);
    }

    //private void OnInit(Entity<SpellbookComponent> ent, ref MapInitEvent args)
    //{
    //    foreach (var (id, charges) in ent.Comp.SpellActions)
    //    {
    //        var action = _actionContainer.AddAction(ent, id);
    //        if (action is not { } spell)
    //            continue;

    //        // Null means infinite charges.
    //        if (charges is { } count)
    //        {
    //            EnsureComp<LimitedChargesComponent>(spell, out var chargeComp);
    //            _sharedCharges.SetMaxCharges((spell, chargeComp), count);
    //            _sharedCharges.SetCharges((spell, chargeComp), count);
    //        }

    //        ent.Comp.Spells.Add(spell);
    //    }
    //}

    private void OnAfterInteract(Entity<BoxSpellbookComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;

        Entity<LimitedChargesComponent?> chargesEnt = ent.Owner;
        if (_sharedCharges.IsEmpty(chargesEnt))
        {
            _popup.PopupClient(Loc.GetString("emag-no-charges"), user, user);
            return;
        }

        if (_useDelay.IsDelayed(ent.Owner))
            return;

        var spellHandled = false;
        switch (ent.Comp.Spell)
        {
            case "Blink":
                var blinkEv = new TeleportSpellEvent
                {
                    Performer = args.User,
                    Target = args.ClickLocation
                };
                RaiseLocalEvent(blinkEv);
                spellHandled = blinkEv.Handled;
                break;
            case "Fireball":
                var fireballEv = new ProjectileSpellEvent
                {
                    Performer = args.User,
                    Target = args.ClickLocation,
                    Prototype = "ProjectileFireball"
                };
                RaiseLocalEvent(fireballEv);
                spellHandled = fireballEv.Handled;
                break;
            default:
                return;
        }

        if (!spellHandled)
        {
            return;
        }

        _useDelay.TryResetDelay(ent);

        _sharedCharges.TryUseCharge(chargesEnt);

        if (!string.IsNullOrWhiteSpace(ent.Comp.Sentence))
        {
            if (HasComp<SpeechComponent>(user) && !HasComp<MutedComponent>(user))
            {
                _chat.TrySendInGameICMessage(user, Loc.GetString(ent.Comp.Sentence), InGameICChatType.Speak, false);
            }
        }

        _audio.PlayPredicted(ent.Comp.Sound, user, user);

        args.Handled = true;
    }
}

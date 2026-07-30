using Content.Shared._Box.Magic.Components;
using Content.Shared.Charges.Components;
using Content.Shared.Charges.Systems;
using Content.Shared.Chat;
using Content.Shared.Interaction.Events;
using Content.Shared.Magic.Events;
using Content.Shared.Popups;
using Content.Shared.Speech;
using Content.Shared.Speech.Muting;
using Content.Shared.Timing;
using Robust.Shared.Audio.Systems;

namespace Content.Shared._Box.Magic;

public sealed class OnUseSpellbookSystem : EntitySystem
{
    [Dependency] private readonly SharedChatSystem _chat = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedChargesSystem _sharedCharges = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    public override void Initialize()
    {
        //SubscribeLocalEvent<SpellbookComponent, MapInitEvent>(OnInit, before: [typeof(SharedMagicSystem)]);
        SubscribeLocalEvent<BoxSpellbookComponent, UseInHandEvent>(OnUse);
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

    private void OnUse(Entity<BoxSpellbookComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;

        Entity<LimitedChargesComponent?> chargesEnt = ent.Owner;
        if (_sharedCharges.IsEmpty(chargesEnt))
        {
            _popup.PopupClient(Loc.GetString("emag-no-charges"), user, user);
            if (HasComp<UseDelayComponent>(ent))
                args.ApplyDelay = false;
            return;
        }

        var spellHandled = false;
        switch (ent.Comp.Spell)
        {
            case "Knock":
                var ev = new KnockSpellEvent
                {
                    Performer = args.User,
                    Range = ent.Comp.Range ?? 10
                };
                RaiseLocalEvent(ev);
                spellHandled = ev.Handled;
                break;
            default:
                if (HasComp<UseDelayComponent>(ent))
                    args.ApplyDelay = false;
                args.Handled = true;
                return;
        }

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

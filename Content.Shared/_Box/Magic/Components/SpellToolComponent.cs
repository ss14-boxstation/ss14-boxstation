using Content.Shared.Actions;
using Content.Shared.Whitelist;
using Robust.Shared.GameStates;
using Robust.Shared.Audio;
using Content.Shared.Chat.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Shared._Box.Magic.Components;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public abstract partial class SpellToolComponent : Component
{
    [DataField, AutoNetworkedField]
    public SoundSpecifier? Sound;

    [DataField, AutoNetworkedField]
    public LocId? Sentence;

    [DataField, NonSerialized]
    public ProtoId<EmotePrototype>? Emote;

    [DataField, AutoNetworkedField]
    public float CastTime = 0;

    [DataField]
    public LocId StartCastPopupSelf = "spell-popup-start-self";

    [DataField]
    public LocId StartCastPopupOthers = "spell-popup-start-others";

    [DataField]
    public PopupType StartCastPopupType = PopupType.Small;

    [DataField]
    public LocId? CastPopupSelf;

    [DataField]
    public LocId? CastPopupOthers;

    [DataField]
    public PopupType CastPopupType = PopupType.Small;
}

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class SpellOnUseComponent : SpellToolComponent
{
    [DataField(required: true), NonSerialized]
    public InstantActionEvent Event;
}

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class SpellOnClickComponent : SpellToolComponent
{
    [DataField(required: true), NonSerialized]
    public WorldTargetActionEvent Event;
}

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class SpellOnTouchComponent : SpellToolComponent
{
    [DataField(required: true), NonSerialized]
    public EntityTargetActionEvent Event;

    [DataField, AutoNetworkedField]
    public int Range = 2;

    [DataField]
    public bool CanTargetSelf = true;

    [DataField]
    public EntityWhitelist? Whitelist;

    [DataField]
    public EntityWhitelist? Blacklist;

    [DataField]
    public LocId StartCastPopupTarget = "spell-popup-start-target";

    [DataField]
    public LocId StartCastPopupTargetOthers = "spell-popup-start-target-others";

    [DataField]
    public PopupType StartCastPopupTargetType = PopupType.LargeCaution;
}

using Content.Shared.Actions;
using Content.Shared.Whitelist;
using Robust.Shared.GameStates;
using Robust.Shared.Audio;

namespace Content.Shared._Box.Magic.Components;

/// <summary>
/// Spellbooks that cast immediately upon clicking with them in hand. For touch spells, which target an entity.
/// </summary>
[RegisterComponent, NetworkedComponent, Access(typeof(BoxSpellbookSystem))]
[AutoGenerateComponentState]
public sealed partial class OnClickTouchSpellbookComponent : Component
{

    [DataField(required: true), NonSerialized]
    public EntityTargetActionEvent? Event;

    [DataField, AutoNetworkedField]
    public SoundSpecifier? Sound;

    [DataField, AutoNetworkedField]
    public LocId? Sentence;

    [DataField, AutoNetworkedField]
    public int? Range;

    [DataField, AutoNetworkedField]
    public bool CanTargetSelf = true;

    [DataField, AutoNetworkedField]
    public EntityWhitelist? Whitelist;

    [DataField, AutoNetworkedField]
    public EntityWhitelist? Blacklist;
}

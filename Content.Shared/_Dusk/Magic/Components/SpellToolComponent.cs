using Content.Shared.Actions;
using Content.Shared.Whitelist;
using Robust.Shared.GameStates;
using Robust.Shared.Audio;
using Content.Shared.Chat.Prototypes;
using Robust.Shared.Prototypes;
using Content.Shared.Popups;
using Content.Shared.Timing;
using Content.Shared.Charges.Components;

namespace Content.Shared._Dusk.Magic.Components;

/// <summary>
/// Base component for spell tools (i.e. spellbooks). Contains data shared between the different types. Not to be used.
/// Cooldowns are handled by <see cref="UseDelayComponent"/>.
/// Charge limitations are handled by <see cref="LimitedChargesComponent"/>.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
[Virtual]
public partial class SpellToolComponent : Component
{
    /// <summary>
    /// Sound to play when the spell is successfully cast.
    /// </summary>
    [DataField, AutoNetworkedField]
    public SoundSpecifier? Sound;

    /// <summary>
    /// Sentence to speak when the spell is successfully cast.
    /// </summary>

    [DataField, AutoNetworkedField]
    public LocId? Sentence;

    /// <summary>
    /// Emote to play when the spell is successfully cast.
    /// </summary>

    [DataField, NonSerialized]
    public ProtoId<EmotePrototype>? Emote;

    /// <summary>
    /// How long the doAfter to cast the spell should take. Leave at 0 for no doAfter.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float CastTime = 0;

    /// <summary>
    /// Popup to show over the caster, to the caster, when starting to cast the spell. Does nothing if <see cref="CastTime"/> is 0.
    /// </summary>
    [DataField]
    public LocId StartCastPopupSelf = "spell-popup-start-self";


    /// <summary>
    /// Popup to show over the caster, to others, when starting to cast the spell. Does nothing if <see cref="CastTime"/> is 0.
    /// </summary>
    [DataField]
    public LocId StartCastPopupOthers = "spell-popup-start-others";

    /// <summary>
    /// The visual style for the start-of-cast popup to use.
    /// </summary>
    [DataField]
    public PopupType StartCastPopupType = PopupType.Small;

    /// <summary>
    /// Popup to show over the caster, to the caster, when the spell is successfully cast.
    /// </summary>
    [DataField]
    public LocId? CastPopupSelf;


    /// <summary>
    /// Popup to show over the caster, to others, when the spell is successfully cast.
    /// </summary>
    [DataField]
    public LocId? CastPopupOthers;

    /// <summary>
    /// The visual style for the successful cast popup to use.
    /// </summary>
    [DataField]
    public PopupType CastPopupType = PopupType.Small;
}

/// <summary>
/// Casts a spell when activated in hand with the use key. Spells target or are centered around the self.
/// Examples: Knock, Force Wall, self-polymorph spells.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class SpellOnUseComponent : SpellToolComponent
{
    /// <summary>
    /// The self-targeting spell event to raise on successful cast.
    /// </summary>
    [DataField(required: true), NonSerialized]
    public InstantActionEvent Event;
}

/// <summary>
/// Casts a spell when clicking somewhere in the world with the item in hand. Does not target entities.
/// Examples: Blink, Fireball.
/// </summary>
/// <remarks>
/// Should not be combined with <see cref="SpellOnTouchComponent"/>.
/// Can be combined with <see cref="SpellOnUseComponent"/> without issue.
/// </remarks>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class SpellOnClickComponent : SpellToolComponent
{
    /// <summary>
    /// The world-targeting spell event to raise on successful cast.
    /// </summary>
    [DataField(required: true), NonSerialized]
    public WorldTargetActionEvent Event;
}

/// <summary>
/// Casts a spell when clicking on an entity with the item in hand. Checks range and line-of-sight to target.
/// Examples: Smite, Cluwne Curse.
/// </summary>
/// <remarks>
/// Should not be combined with <see cref="SpellOnClickComponent"/>.
/// Can be combined with <see cref="SpellOnUseComponent"/> without issue.
/// </remarks>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class SpellOnTouchComponent : SpellToolComponent
{
    /// <summary>
    /// Entity-targeting spell event to raise on successful cast.
    /// </summary>
    [DataField(required: true), NonSerialized]
    public EntityTargetActionEvent Event;

    /// <summary>
    /// The maximum distance, in tiles, that a target can be from the caster.
    /// If the target leaves this range during casting doAfter, the spell will be cancelled.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Range = 2;

    /// <summary>
    /// If the spell is allowed to target the caster. For things like Smite, this should likely be false.
    /// </summary>
    [DataField]
    public bool CanTargetSelf = true;

    /// <summary>
    /// Whitelist for entities that are allowed to be targeted by this spell.
    /// </summary>
    [DataField]
    public EntityWhitelist? Whitelist;

    /// <summary>
    /// Blacklist for entities that are NOT allowed to be targeted by this spell, even if they would pass the whitelist.
    /// </summary>
    [DataField]
    public EntityWhitelist? Blacklist;

    /// <summary>
    /// Popup that will be displayed over the target, to the target, when starting to cast the spell. Does nothing if <see cref="SpellToolComponent.CastTime"/> is 0. 
    /// </summary>
    [DataField]
    public LocId StartCastPopupTarget = "spell-popup-start-target";

    /// <summary>
    /// Popup that will be displayed over the target, to others, when starting to cast the spell. Does nothing if <see cref="SpellToolComponent.CastTime"/> is 0. 
    /// </summary>
    [DataField]
    public LocId StartCastPopupTargetOthers = "spell-popup-start-target-others";

    /// <summary>
    /// The visual style for the targeting indicator popup to use. Defaults to large red text.
    /// </summary>
    [DataField]
    public PopupType StartCastPopupTargetType = PopupType.LargeCaution;
}

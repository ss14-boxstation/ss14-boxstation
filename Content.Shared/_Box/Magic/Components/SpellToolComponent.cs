using Content.Shared.Actions;
using Content.Shared.Whitelist;
using Robust.Shared.GameStates;
using Robust.Shared.Audio;
using Robust.Shared.Serialization;

namespace Content.Shared._Box.Magic.Components;

/// <summary>
/// Spellbooks that cast immediately upon using or clicking with them in hand.
/// </summary>
[RegisterComponent, NetworkedComponent, Access(typeof(SpellToolSystem))]
[AutoGenerateComponentState]
public sealed partial class SpellToolComponent : Component
{
    // Spell specifiers
    [DataField, NonSerialized, AutoNetworkedField]
    public OnUseSpellSpecifier? UseSpell;

    [DataField, NonSerialized, AutoNetworkedField]
    public OnClickSpellSpecifier? ClickSpell;

    [DataField, NonSerialized, AutoNetworkedField]
    public OnTouchSpellSpecifier? TouchSpell;

    // Cast times
    [DataField, AutoNetworkedField]
    public TimeSpan CastTime = TimeSpan.Zero;

    [ImplicitDataDefinitionForInheritors, Serializable, NetSerializable]
    public abstract partial class SpellSpecifier
    {
        [DataField]
        public SoundSpecifier? Sound;

        [DataField]
        public LocId? Sentence;

        [DataField]
        public int? Range;
    }

    [Serializable, NetSerializable]
    public sealed partial class OnUseSpellSpecifier : SpellSpecifier
    {
        [DataField, NonSerialized]
        public InstantActionEvent? Event;
    }

    [Serializable, NetSerializable]
    public sealed partial class OnClickSpellSpecifier : SpellSpecifier
    {
        [DataField, NonSerialized]
        public WorldTargetActionEvent? Event;

        [DataField]
        public bool CanTargetSelf = true;

        [DataField]
        public EntityWhitelist? Whitelist;

        [DataField]
        public EntityWhitelist? Blacklist;
        /// <summary>
        /// If true, the Click spell will never attempt to activate if a valid entity is targeted.
        /// </summary>
        /// <remarks>
        /// Using the debug spellbook as an example, it will only attempt to cast Blink if an empty space or non-smitable mob is targeted.
        /// If a smitable mob is targeted but is not within Smite range, clicking will do nothing.
        /// </remarks>
        [DataField]
        public bool PrioritizeTouch = false;
    }

    [Serializable, NetSerializable]
    public sealed partial class OnTouchSpellSpecifier : SpellSpecifier
    {
        [DataField, NonSerialized]
        public EntityTargetActionEvent? Event;

        [DataField]
        public bool CanTargetSelf = true;

        [DataField]
        public EntityWhitelist? Whitelist;

        [DataField]
        public EntityWhitelist? Blacklist;
    }
}

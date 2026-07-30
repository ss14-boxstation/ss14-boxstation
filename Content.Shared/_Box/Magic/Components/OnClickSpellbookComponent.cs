using Content.Shared.Actions;
using Robust.Shared.Audio;

namespace Content.Shared._Box.Magic.Components;

/// <summary>
/// Spellbooks that cast immediately upon clicking with them in hand. For spells that target coordinates.
/// </summary>
[RegisterComponent, Access(typeof(BoxSpellbookSystem))]
public sealed partial class OnClickSpellbookComponent : Component
{

    [DataField(required: true), NonSerialized]
    public WorldTargetActionEvent? Event;

    [DataField]
    public SoundSpecifier? Sound;

    [DataField]
    public LocId? Sentence;

    [DataField]
    public int? Range;
}

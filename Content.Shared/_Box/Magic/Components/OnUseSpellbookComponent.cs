using Content.Shared.Actions;
using Robust.Shared.Audio;

namespace Content.Shared._Box.Magic.Components;

/// <summary>
/// Spellbooks that cast immediately upon being use.
/// </summary>
[RegisterComponent, Access(typeof(OnUseSpellbookSystem))]
public sealed partial class OnUseSpellbookComponent : Component
{

    [DataField(required: true), NonSerialized]
    public InstantActionEvent? Event;

    [DataField]
    public SoundSpecifier? Sound;

    [DataField]
    public LocId? Sentence;
}

using Robust.Shared.Audio;

namespace Content.Shared._Box.Magic.Components;

/// <summary>
/// Spellbooks that cast immediately upon being use or upon clicking.
/// </summary>
[RegisterComponent, Access(typeof(OnUseSpellbookSystem), typeof(OnClickSpellbookSystem))]
public sealed partial class BoxSpellbookComponent : Component
{
    [DataField(required: true)]
    public string Spell = "";

    [DataField]
    public SoundSpecifier? Sound;

    [DataField]
    public LocId? Sentence;

    [DataField]
    public int? Range;
}

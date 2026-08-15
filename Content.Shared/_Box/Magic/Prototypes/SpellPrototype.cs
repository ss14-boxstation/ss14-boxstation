using Content.Shared._Box.Magic.Components;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype.Array;

namespace Content.Shared.Construction.Prototypes;

[Prototype]
public sealed partial class SpellPrototype : IPrototype, IInheritingPrototype
{
    [ViewVariables]
    [IdDataField]
    public string ID { get; private set; } = default!;

    [ParentDataField(typeof(AbstractPrototypeIdArraySerializer<SpellPrototype>))]
    public string[]? Parents { get; private set; }

    [AbstractDataField]
    public bool Abstract { get; private set; }

    [DataField(required: true)]
    public string Name { get; set; } = default!;

    [DataField(required: true)]
    public SpellSpecifier Spell { get; set; } = default!;
}

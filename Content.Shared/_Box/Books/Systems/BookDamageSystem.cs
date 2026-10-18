using Content.Shared.DoAfter;
using Content.Shared.Tools.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Box.Books.Systems;

/// <summary>
/// 
/// </summary>
public sealed partial class BookDamageSystem : EntitySystem
{
}

[Serializable, NetSerializable]
public sealed partial class BookRepairDoAfterEvent : SimpleDoAfterEvent
{
}

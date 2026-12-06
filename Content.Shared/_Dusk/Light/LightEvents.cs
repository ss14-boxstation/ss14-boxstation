using Robust.Shared.Serialization;

namespace Content.Shared._Dusk.Light;

[Serializable, NetSerializable]
public sealed class LightBreakEvent : EntityEventArgs
{
    public NetEntity Entity;
    public LightBreakEvent(NetEntity ent)
    {
        Entity = ent;
    }
}

[ByRefEvent]
public record struct PredictedLightBreakEvent;

using Content.Server.Destructible.Thresholds.Behaviors;
using Content.Shared.Damage.Prototypes;
using Robust.Shared.Prototypes;

namespace Content.Server._Dusk.Ashable
{
    /// <summary>
    /// Dedicated component for handling mob ashing, detached from DestructibleSystem.
    /// </summary>
    [RegisterComponent]
    public sealed partial class AshableComponent : Component
    {
        /// <summary>
        /// The minimum internal temperature the mob must reach before they will ash.
        /// </summary>
        [DataField]
        public float TemperatureThreshold = 1250;

        /// <summary>
        /// The type of damage to check.
        /// </summary>
        [DataField]
        public ProtoId<DamageTypePrototype> DamageType = "Heat";

        /// <summary>
        /// The minimum damage of the above type the mob must take before they can ash.
        /// </summary>
        [DataField]
        public float DamageThreshold = 1500;

        /// <summary>
        /// The list of destructible behaviors to execute when ashing the mob. This should probably just be copied from the existing ashing yaml.
        /// </summary>
        [DataField]
        public List<IThresholdBehavior> Behaviors = [];
    }
}

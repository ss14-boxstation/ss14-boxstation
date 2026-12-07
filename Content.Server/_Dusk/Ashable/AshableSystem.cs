using Content.Server.Administration.Logs;
using Content.Server.Destructible;
using Content.Server.Destructible.Thresholds.Behaviors;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Database;
using Content.Shared.Humanoid;
using Content.Shared.StatusEffectNew;
using Content.Shared.Temperature.Components;
using Robust.Shared.Prototypes;
using System.Linq;

namespace Content.Server._Dusk.Ashable
{
    public sealed partial class AshableSystem : EntitySystem
    {
        public static EntProtoId Ashable = "StatusEffectAshable";
        [Dependency] private DamageableSystem _damageable = default!;
        [Dependency] private StatusEffectsSystem _status = default!;
        [Dependency] private DestructibleSystem _destructibleSystem = default!;
        [Dependency] public IAdminLogManager _adminLogger = default!;

        private EntityQuery<TemperatureComponent> _temperatureQuery;
        private EntityQuery<DamageableComponent> _damageableQuery;

        public override void Initialize()
        {
            _temperatureQuery = GetEntityQuery<TemperatureComponent>();
            _damageableQuery = GetEntityQuery<DamageableComponent>();

            SubscribeLocalEvent<AshableComponent, DamageChangedEvent>(OnDamageChanged);
        }

        private void OnDamageChanged(Entity<AshableComponent> ent, ref DamageChangedEvent args)
        {
            if (!_temperatureQuery.TryGetComponent(ent, out var temp) || !_damageableQuery.TryGetComponent(ent, out var damageable))
                return;

            _damageable.GetDamage((ent.Owner, damageable)).DamageDict.TryGetValue(ent.Comp.DamageType, out var damage);

            if (damage > ent.Comp.DamageThreshold && (temp.CurrentTemperature > ent.Comp.TemperatureThreshold || _status.HasStatusEffect(ent, Ashable)))
                DoAshing(ent, ref args);
        }

        private void DoAshing(Entity<AshableComponent> ent, ref DamageChangedEvent args)
        {
            DoAdminLogging(ent, ref args);
            // Just use existing destructible behaviors to avoid code duplication
            foreach (var behavior in ent.Comp.Behaviors)
            {
                if (!Exists(ent))
                    return;
                behavior.Execute(ent, _destructibleSystem, args.Origin);
            }
        }

        private void DoAdminLogging(Entity<AshableComponent> ent, ref DamageChangedEvent args)
        {
            // Admin logging code shamelessly copied from DestructibleSystem
            var logImpact = LogImpact.Extreme; // Dizzy note: Same as gibbing, causes a popup in the chat log.

            var triggeredBehaviors = string.Join(", ", ent.Comp.Behaviors.Select(b =>
            {
                if (logImpact <= b.Impact)
                    logImpact = b.Impact;
                if (b is DoActsBehavior doActsBehavior)
                {
                    return $"{b.GetType().Name}:{doActsBehavior.Acts.ToString()}";
                }
                return b.GetType().Name;
            }));

            // If it doesn't have a humanoid component, it's probably not particularly notable?
            if (logImpact > LogImpact.Medium && !HasComp<HumanoidProfileComponent>(ent.Owner))
                logImpact = LogImpact.Medium;

            if (args.Origin != null)
            {
                _adminLogger.Add(LogType.Gib, // Not adding a new category, so this is close enough.
                    logImpact,
                    $"{ToPrettyString(args.Origin.Value):actor} caused {ToPrettyString(ent):subject} to trigger [{triggeredBehaviors}]");
            }
            else
            {
                _adminLogger.Add(LogType.Gib,
                    logImpact,
                    $"Unknown damage source caused {ToPrettyString(ent):subject} to trigger [{triggeredBehaviors}]");
            }
        }
    }
}

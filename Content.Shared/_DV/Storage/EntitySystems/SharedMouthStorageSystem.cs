// SPDX-FileCopyrightText: 2024 Piras314 <p1r4s@proton.me>
// SPDX-FileCopyrightText: 2024 Tadeo <td12233a@gmail.com>
// SPDX-FileCopyrightText: 2025 corresp0nd <46357632+corresp0nd@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 taydeo <td12233a@gmail.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later AND MIT

using Content.Shared.Actions;
using Content.Shared.CombatMode;
using Content.Shared.Damage.Systems;
using Content.Shared._DV.Storage.Components;
using Content.Shared.Examine;
using Content.Shared.IdentityManagement;
using Content.Shared.Standing;
using Content.Shared.Storage;
using Content.Shared.Storage.EntitySystems;
using Robust.Shared.Containers;
using Robust.Shared.Map;
// Start Dusk Change
using Content.Shared.Stunnable;
using Robust.Shared.Random;
using System.Linq;
using Content.Shared.Popups;
using Robust.Shared.Player;
// End Dusk Change

namespace Content.Shared._DV.Storage.EntitySystems;

public abstract class SharedMouthStorageSystem : EntitySystem
{
    // [Dependency] private readonly DumpableSystem _dumpableSystem = default!; // Dusk Change - Removed because broken
    [Dependency] private readonly SharedContainerSystem _containerSystem = default!;
    [Dependency] private readonly SharedActionsSystem _actionsSystem = default!;
    // Start Dusk Change: Additions for DropAllContents refactor
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedPopupSystem _popupSystem = default!;
    [Dependency] private readonly SharedTransformSystem _transformSystem = default!;
    // End Dusk Change

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MouthStorageComponent, MapInitEvent>(OnMouthStorageInit);
        SubscribeLocalEvent<MouthStorageComponent, StunnedEvent>(DropAllContents); // Dusk Change: Use StunnedEvent instead of KnockedDownEvent so that you don't spit out items when you go prone
        SubscribeLocalEvent<MouthStorageComponent, DisarmedEvent>(DropAllContents);
        SubscribeLocalEvent<MouthStorageComponent, DamageChangedEvent>(OnDamageModified);
        SubscribeLocalEvent<MouthStorageComponent, ExaminedEvent>(OnExamined);
    }

    protected bool IsMouthBlocked(MouthStorageComponent component)
    {
        if (!TryComp<StorageComponent>(component.MouthId, out var storage))
            return false;

        return storage.Container.ContainedEntities.Count > 0;
    }

    private void OnMouthStorageInit(EntityUid uid, MouthStorageComponent component, MapInitEvent args)
    {
        if (string.IsNullOrWhiteSpace(component.MouthProto))
            return;

        component.Mouth = _containerSystem.EnsureContainer<Container>(uid, MouthStorageComponent.MouthContainerId);
        component.Mouth.ShowContents = false;
        component.Mouth.OccludesLight = false;

        var mouth = Spawn(component.MouthProto, new EntityCoordinates(uid, 0, 0));
        _containerSystem.Insert(mouth, component.Mouth);
        component.MouthId = mouth;

        if (!string.IsNullOrWhiteSpace(component.OpenStorageAction) && component.Action == null)
            _actionsSystem.AddAction(uid, ref component.Action, component.OpenStorageAction, mouth);
    }

    private void DropAllContents<T>(EntityUid uid, MouthStorageComponent component, ref T _) // Dusk Change - Port fix from Starcup
    {
        // Start Dusk Change: Complete refactor
        //if (component.MouthId == null)
        //    return;
        // _dumpableSystem.DumpContents(component.MouthId.Value, uid, uid);
        TryComp<StorageComponent>(component.MouthId, out var storage);
        if (storage != null)
        {
            var contained = storage.Container.ContainedEntities.ToArray();
            var targetPos = _transformSystem.GetWorldPosition(uid);
            foreach (var ent in contained)
            {
                _popupSystem.PopupEntity(Loc.GetString("rodentia-cheek-storage-eject-self"), uid, uid, PopupType.MediumCaution); // For whatever reason PopupClientt and PopupPredicted do not work, so we use this instead.
                _popupSystem.PopupEntity(Loc.GetString("rodentia-cheek-storage-eject-other", ("rat", Identity.Entity(component.Owner, EntityManager))), uid, Filter.PvsExcept(uid), true, PopupType.MediumCaution);
                var transform = Transform(ent);
                _transformSystem.SetWorldPositionRotation(ent, targetPos + _random.NextVector2Box() / 4, _random.NextAngle(), transform);
            }
        }
        //End Dusk Change
    }

    private void OnDamageModified(EntityUid uid, MouthStorageComponent component, DamageChangedEvent args)
    {
        if (args.DamageDelta == null
            || !args.DamageIncreased
            || args.DamageDelta.GetTotal() < component.SpitDamageThreshold)
            return;

        DropAllContents(uid, component, ref args); // Dusk Change - Port Fix from Starcup
    }

    // Other people can see if this person has items in their mouth.
    private void OnExamined(EntityUid uid, MouthStorageComponent component, ExaminedEvent args)
    {
        if (IsMouthBlocked(component))
        {
            var subject = Identity.Entity(uid, EntityManager);
            args.PushMarkup(Loc.GetString("mouth-storage-examine-condition-occupied", ("entity", subject)));
        }
    }
}

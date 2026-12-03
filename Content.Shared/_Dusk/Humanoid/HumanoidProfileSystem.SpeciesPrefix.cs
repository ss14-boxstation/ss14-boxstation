// Ported from _Misfit, renamespaced to _Dusk
// Dusk Change - Refactored to allow custom Species Affixes
using Content.Shared._Dusk.Traits;

namespace Content.Shared.Humanoid;

public sealed partial class HumanoidProfileSystem
{
    public string GetAffixRepresentation(EntityUid uid, string speciesText)
    {
        return TryComp<SpeciesAffixComponent>(uid, out var affix)
            ? Loc.GetString(affix.ExamineAffix, ("species", speciesText))
            : speciesText;
    }
}

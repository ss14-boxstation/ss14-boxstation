using Robust.Shared.GameStates;

namespace Content.Shared._Box.Books.Components;

/// <summary>
/// Component used by damage books to store their damage types.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class BookRepairTool : Component
{
    /// <summary>
    /// The list of damages this item can repair.
    /// In order, they are:
    /// [0] Binding damage
    /// [1] Page staining
    /// [2] Page tearing
    /// [3] Cover dirtiness
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField]
    public int[] Damage = [0, 0, 0, 0];
}



using System.Threading.Tasks;
using Avalonia.Controls;
using MusicWaffle.Desktop.Models.Files;
using MusicWaffle.Desktop.Views.Dialog;

namespace MusicWaffle.Desktop.Services.GUI;

/// <summary>
/// The questions asked when dragged items are moved into a folder
/// </summary>
internal static class MoveDialogService
{
    /// <summary>
    /// "Move the dragged items to this folder?" (closing the window is "no")
    /// </summary>
    public static Task<bool> ConfirmAsync(Window owner)
    {
        return new Confirm("Dialog_ConfirmAction", "Message_MoveItemsToFolder").ShowDialog<bool>(owner);
    }
    
    /// <summary>
    /// A file of this name is in the folder already: replace it, skip the file or keep both (closing the window is "skip")
    /// </summary>
    public static async Task<(FileCollision Choice, bool ApplyToAll)> AskAboutTakenNameAsync(Window owner, string fileName)
    {
        var dialog = new Choice
        (
            "Dialog_FileExists", 
            "Message_FileExistsInFolder", 
            "Action_Replace", 
            "Action_Skip", 
            "Action_KeepBoth", 
            cancelIndex: 1,
            detail: fileName, 
            applyToAllKey: "Message_ApplyToAllConflicts"
        );
        await dialog.ShowDialog(owner);
        var choice = dialog.Selected switch
        {
            0 => FileCollision.Replace,
            2 => FileCollision.KeepBoth,
            _ => FileCollision.Skip
        };
        return (choice, dialog.ApplyToAll);
    }
}
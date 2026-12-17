namespace MusicWaffle.Desktop.Models.Files;

/// <summary>
/// An item and the place of its file, noted on the UI thread so that the files can be looked at off it
/// </summary>
internal sealed class ItemLocation<T>
{
    public T Item { get; }
    public string Location { get; }
    
    public ItemLocation(T item, string location)
    {
        Item = item;
        Location = location;
    }
}
namespace MusicWaffle.Desktop.Models;

internal class TrackNotificationMessage
{
    public TrackAction Action { get; init; }
    public Track Value { get; init; }
    
    public TrackNotificationMessage(TrackAction action, Track value)
    {
        Action = action;
        Value = value;
    }
}
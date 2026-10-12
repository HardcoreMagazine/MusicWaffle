namespace MusicWaffle.Desktop.Models.Messaging;

internal class TrackNotificationMessage
{
    public TrackAction Action { get; init; }
    public Player.Track Value { get; init; }
    
    public TrackNotificationMessage(TrackAction action, Player.Track value)
    {
        Action = action;
        Value = value;
    }
}
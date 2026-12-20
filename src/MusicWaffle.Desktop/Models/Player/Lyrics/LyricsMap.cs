using System;
using System.Collections.Generic;
using System.Linq;

namespace MusicWaffle.Desktop.Models.Player.Lyrics;

/// <summary>
/// Unsynchronized lyrics that get their timings by hand: one line, one timing, in the order of the text.
/// The lines are the non-empty lines of the text. Between them go stamps without a text, which mark the parts where nothing is sung
/// (an intro, an instrumental part, the end). The rows are in time order: nothing is added before the time of the last row
/// </summary>
internal sealed class LyricsMap
{
    public int Total => _lines.Count;
    
    /// <summary>
    /// How many lines have a time (the stamps without a text are not lines)
    /// </summary>
    public int Count => _mapped;
    public bool IsComplete => _mapped == _lines.Count;
    
    /// <summary>
    /// Something to take back: a line with a time or a stamp without a text
    /// </summary>
    public bool HasRows => _rows.Count > 0;
    
    /// <summary>
    /// The last row is a stamp without a text: a second one right after it would say nothing
    /// </summary>
    public bool EndsWithEmpty => _rows.Count > 0 && _rows[^1].Text.Length == 0;
    
    /// <summary>
    /// The line that gets the next timing; empty when every line has one
    /// </summary>
    public string NextLine => _mapped < _lines.Count ? _lines[_mapped] : string.Empty;
    
    /// <summary>
    /// The time of the last row; zero when there is none
    /// </summary>
    public TimeSpan LastTime => _rows.Count > 0 ? _rows[^1].Timestamp : TimeSpan.Zero;
    
    // the time of a row is rounded to a millisecond: a position this close to it is not before it
    private const double Slack = 0.001d;
    
    private readonly List<string> _lines;
    private readonly List<SyncLyricLine> _rows = [];
    private int _mapped = 0;
    
    public LyricsMap(string unsyncedText)
    {
        _lines = unsyncedText
            .ReplaceLineEndings("\n")
            .Split('\n')
            .Select(x => x.Trim())
            .Where(x => x.Length > 0)
            .ToList();
    }
    
    /// <summary>
    /// True when the position is before the time of the last row, which would break the time order of the rows
    /// </summary>
    /// <param name="position">Seconds</param>
    public bool IsBehind(double position)
    {
        return position < LastTime.TotalSeconds - Slack;
    }
    
    /// <summary>
    /// Gives the next line the time of the press moved back by the tolerance (the time the user needs to react),
    /// but never a time before the row above
    /// </summary>
    /// <param name="position">Seconds</param>
    /// <param name="tolerance">Milliseconds</param>
    /// <returns>False when every line has its time already or the position is before the last row</returns>
    public bool Add(double position, double tolerance)
    {
        if (IsComplete || IsBehind(position))
        {
            return false;
        }
        
        _rows.Add(new SyncLyricLine(GetTime(position, tolerance), _lines[_mapped]));
        _mapped++;
        return true;
    }
    
    /// <summary>
    /// Adds a stamp without a text: from this time on the lyrics show nothing, until the next row.
    /// It takes no line, so it is possible at any moment: before the first line, between two lines or after the last
    /// </summary>
    /// <param name="position">Seconds</param>
    /// <param name="tolerance">Milliseconds</param>
    /// <returns>False when the last row is a stamp without a text already or the position is before the last row</returns>
    public bool AddEmpty(double position, double tolerance)
    {
        if (EndsWithEmpty || IsBehind(position))
        {
            return false;
        }
        
        _rows.Add(new SyncLyricLine(GetTime(position, tolerance), string.Empty));
        return true;
    }
    
    /// <summary>
    /// Takes the last row back: a line gets no time again, a stamp without a text is gone
    /// </summary>
    /// <returns>False when there is no row</returns>
    public bool RemoveLast()
    {
        if (_rows.Count == 0)
        {
            return false;
        }
        
        if (_rows[^1].Text.Length > 0)
        {
            _mapped--;
        }
        _rows.RemoveAt(_rows.Count - 1);
        return true;
    }
    
    /// <summary>
    /// The rows as synchronized lyrics ("[mm:ss.fff] line", one per row; a stamp without a text keeps only the time)
    /// </summary>
    public string GetText()
    {
        return string.Join(Environment.NewLine, _rows.Select(x => x.ToString()));
    }
    
    private TimeSpan GetTime(double position, double tolerance)
    {
        // a position that is not a finite number is taken as 0: it neither throws nor moves the time later
        var seconds = double.IsFinite(position) ? position : 0d;
        var shift = double.IsFinite(tolerance) ? Math.Max(tolerance, 0d) : 0d;
        var time = TimeSpan.FromMilliseconds(Math.Round(Math.Max(seconds * 1000d - shift, 0d)));
        return time < LastTime ? LastTime : time;
    }
}
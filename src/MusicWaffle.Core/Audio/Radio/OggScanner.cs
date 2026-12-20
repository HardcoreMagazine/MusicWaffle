using System.Buffers.Binary;
using MusicWaffle.Core.Audio.Models.Streams;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Walks the pages of an Ogg stream: a decoder can start at the start of any page. The head of a song is the run of pages from the one marked
/// as its first up to the first page with sound. A chained stream has one head per song
/// </summary>
internal sealed class OggScanner : IStreamScanner
{
    // the fixed part of a page header: "OggS", the version, the type of the page, the position, the serial number, the number of the page, the checksum, the count of segments
    private const int FixedBytes = 27;
    private const int SegmentCountIndex = 26;
    private const byte FirstPageFlag = 0x02;
    private readonly byte[] _page = new byte[FixedBytes + 255];
    private int _have; // bytes of the header of the page that are in _page
    private int _need = FixedBytes; // size of the header in bytes; known once the first 27 bytes are in
    private long _bodyLeft;
    private long _pageStart;
    private long _headStart;
    private long _reported = -1; // the last page start that was returned
    private MemoryStream? _head;
    
    public long Feed(ReadOnlySpan<byte> data, long offset, List<StreamHead> heads)
    {
        var first = -1L;
        var position = 0;
        while (position < data.Length)
        {
            if (_bodyLeft > 0)
            {
                var skipped = (int)Math.Min(_bodyLeft, data.Length - position);
                _head?.Write(data.Slice(position, skipped));
                _bodyLeft -= skipped;
                position += skipped;
                DropLongHead();
            }
            else
            {
                if (_have == 0)
                {
                    _pageStart = offset + position;
                }
                
                var taken = Math.Min(_need - _have, data.Length - position);
                data.Slice(position, taken).CopyTo(_page.AsSpan(_have));
                _have += taken;
                position += taken;
                SkipToPage();
                
                // the 4 bytes are "OggS", so a page starts here
                if (_have >= 4 && first < 0 && _pageStart > _reported)
                {
                    first = _pageStart;
                    _reported = _pageStart;
                }
                if (_have == FixedBytes && _need == FixedBytes)
                {
                    _need = FixedBytes + _page[SegmentCountIndex];
                }
                if (_have >= FixedBytes && _have == _need)
                {
                    CompletePage(heads);
                }
            }
        }
        
        return first;
    }
    
    // what comes before the first "OggS" is not a page (the stream was entered in the middle of one)
    private void SkipToPage()
    {
        while (_have >= 4 && !(_page[0] == 'O' && _page[1] == 'g' && _page[2] == 'g' && _page[3] == 'S'))
        {
            Buffer.BlockCopy(_page, 1, _page, 0, _have - 1);
            _have--;
            _pageStart++;
            _need = FixedBytes;
        }
    }
    
    private void CompletePage(List<StreamHead> heads)
    {
        var granule = BinaryPrimitives.ReadUInt64LittleEndian(_page.AsSpan(6, 8));
        var hasSound = granule != 0 && granule != ulong.MaxValue; // the pages of the headers have no position
        if ((_page[5] & FirstPageFlag) != 0)
        {
            _head = new MemoryStream();
            _headStart = _pageStart;
        }
        else
        {
            if (_head != null && hasSound)
            {
                heads.Add(new StreamHead(_headStart, _pageStart, _head.ToArray()));
                _head = null;
            }
        }
        
        _head?.Write(_page, 0, _have);
        
        long body = 0;
        for (var i = 0; i < _page[SegmentCountIndex]; i++)
        {
            body += _page[FixedBytes + i];
        }
        
        _bodyLeft = body;
        _have = 0;
        _need = FixedBytes;
        DropLongHead();
    }
    
    // a stream that says this much before its sound is not worth keeping a head for
    private void DropLongHead()
    {
        if (_head is { Length: > StreamHead.MaxBytes })
        {
            _head = null;
        }
    }
}
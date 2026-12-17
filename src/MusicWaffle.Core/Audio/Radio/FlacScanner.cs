using MusicWaffle.Core.Audio.Models.Streams;

namespace MusicWaffle.Core.Audio.Radio;

/// <summary>
/// Reads the start of a FLAC stream: the marker and the blocks of metadata that follow it are its head (a decoder needs them to know
/// the format of the sound). A frame of sound can start anywhere in the rest: the decoder finds the next one itself
/// </summary>
internal sealed class FlacScanner : IStreamScanner
{
    private const int StageMarker = 0;
    private const int StageBlockHeader = 1;
    private const int StageBlockBody = 2;
    private const int StageDone = 3;
    private const int PartBytes = 4; // the marker, and the header of a block
    private const byte LastBlockFlag = 0x80;
    private readonly byte[] _part = new byte[PartBytes];
    private readonly MemoryStream _head = new();
    private int _stage = StageMarker;
    private int _have;
    private long _bodyLeft;
    private bool _lastBlock;
    
    public long Feed(ReadOnlySpan<byte> data, long offset, List<StreamHead> heads)
    {
        var position = 0;
        while (_stage != StageDone && position < data.Length)
        {
            int taken;
            if (_stage == StageBlockBody)
            {
                taken = (int)Math.Min(_bodyLeft, data.Length - position);
                _head.Write(data.Slice(position, taken));
                _bodyLeft -= taken;
                if (_bodyLeft == 0)
                {
                    EndBlock(heads);
                }
            }
            else
            {
                taken = Math.Min(PartBytes - _have, data.Length - position);
                data.Slice(position, taken).CopyTo(_part.AsSpan(_have));
                _head.Write(data.Slice(position, taken));
                _have += taken;
                if (_have == PartBytes)
                {
                    _have = 0;
                    TakePart(heads);
                }
            }
            
            position += taken;
            if (_head.Length > StreamHead.MaxBytes)
            {
                _stage = StageDone; // a stream that says that much before its sound is not one to keep a head of
            }
        }
        
        return offset;
    }
    
    private void TakePart(List<StreamHead> heads)
    {
        if (_stage == StageMarker)
        {
            _stage = _part[0] == 'f' && _part[1] == 'L' && _part[2] == 'a' && _part[3] == 'C'
                ? StageBlockHeader
                : StageDone;
        }
        else
        {
            _lastBlock = (_part[0] & LastBlockFlag) != 0;
            _bodyLeft = (_part[1] << 16) | (_part[2] << 8) | _part[3];
            _stage = StageBlockBody;
            if (_bodyLeft == 0)
            {
                EndBlock(heads);
            }
        }
    }
    
    private void EndBlock(List<StreamHead> heads)
    {
        if (_lastBlock)
        {
            heads.Add(new StreamHead(0, _head.Length, _head.ToArray()));
            _stage = StageDone;
        }
        else
        {
            _stage = StageBlockHeader;
        }
    }
}
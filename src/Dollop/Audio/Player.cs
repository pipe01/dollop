using System;
using LibVLCSharp.Shared;

namespace Dollop.Audio;

public interface IPlayer
{
    void Play(Stream stream);
}

class Player : IPlayer
{
    private readonly LibVLC VLC;
    private readonly MediaPlayer MediaPlayer;

    public Player()
    {
        VLC = new();
        MediaPlayer = new(VLC);
    }

    public void Play(Stream stream)
    {
        using var media = new Media(VLC, new StreamMediaInput(stream));
        MediaPlayer.Play(media);
    }
}

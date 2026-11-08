using Dollop.API;

namespace Dollop.Audio;

class ListContext(IReadOnlyList<Song> Songs) : ISongContext
{
    public int Count => Songs.Count;

    public Song Get(int index) => Songs[index];
}

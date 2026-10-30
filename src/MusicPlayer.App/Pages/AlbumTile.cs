using System.ComponentModel;
using System.Runtime.CompilerServices;
using MusicPlayer.Core;

namespace MusicPlayer.App.Pages;

// What one tile on the album grid shows. A rescan swaps in the new Album object without
// replacing the tile, so the grid keeps its scroll position.
public sealed class AlbumTile : INotifyPropertyChanged
{
    public const string PlayGlyph = "▶︎";
    public const string PauseGlyph = "⏸︎";

    private Album _album;
    private ImageSource _art = null!;
    private string _button = PlayGlyph;
    private double _artSize;

    public AlbumTile(Album album, double artSize)
    {
        _album = album;
        _artSize = artSize;
        RefreshArt();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public Album Album
    {
        get => _album;
        set
        {
            _album = value;
            Raise(nameof(Name));
            Raise(nameof(Artist));
            RefreshArt();
        }
    }

    public string Name => _album.Name;
    public string Artist => _album.Artist;

    public ImageSource Art
    {
        get => _art;
        private set { _art = value; Raise(); }
    }

    public string Button
    {
        get => _button;
        set { if (_button != value) { _button = value; Raise(); } }
    }

    public double ArtSize
    {
        get => _artSize;
        set { if (_artSize != value) { _artSize = value; Raise(); } }
    }

    // Embedded or fetched cover art, else the app's logo.
    public void RefreshArt()
    {
        byte[]? bytes = _album.CoverArt;
        Art = bytes != null ? ImageSource.FromStream(() => new MemoryStream(bytes)) : ImageSource.FromFile("album_default.png");
    }

    private void Raise([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

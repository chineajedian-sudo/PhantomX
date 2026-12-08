using PhantomX.Services;

namespace PhantomX.Models;

public sealed class CleanTarget : ObservableObject
{
    long _bytes;
    bool _selected = true;

    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string Path { get; init; }
    public string Pattern { get; init; } = "*";

    public long Bytes
    {
        get => _bytes;
        set { if (Set(ref _bytes, value)) OnPropertyChanged(nameof(SizeText)); }
    }

    public bool IsSelected { get => _selected; set => Set(ref _selected, value); }
    public string SizeText => CleanerService.FormatBytes(Bytes);
}

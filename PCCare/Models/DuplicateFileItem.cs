using PCCare.Helpers;

namespace PCCare.Models;

public class DuplicateFileItem : ObservableObject
{
    private bool _isSelected;

    public string FullPath { get; init; } = string.Empty;
    public long SizeBytes { get; init; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

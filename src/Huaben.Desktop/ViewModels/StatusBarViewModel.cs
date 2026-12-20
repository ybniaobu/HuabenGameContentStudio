using CommunityToolkit.Mvvm.ComponentModel;

namespace Huaben.Desktop.ViewModels;

public partial class StatusBarViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string MemoryText { get; set; } = "内存 0 MB";

    [ObservableProperty]
    public partial string VersionText { get; set; } = "v0.1.0";
}
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace UI;

public partial class ProcessGroupViewModel : ObservableObject
{
    [ObservableProperty]
    private string groupName = string.Empty;

    [ObservableProperty]
    private ObservableCollection<ProcessUsageViewModel> processes = new();

    [ObservableProperty]
    private long totalDownload;

    [ObservableProperty]
    private long totalUpload;

    [ObservableProperty]
    private bool isExpanded = true;

    public void UpdateTotals()
    {
        TotalDownload = Processes.Sum(p => p.SessionTotalDownload);
        TotalUpload = Processes.Sum(p => p.SessionTotalUpload);
    }
}
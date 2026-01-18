using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StreamLog.Core.Models;
using StreamLog.Core.Services;
using System.Collections.ObjectModel;

namespace StreamLog.ViewModels;

public partial class SearchViewModel : ObservableObject
{
    private readonly IMetadataApiClient _metadataApiClient;

    public ObservableCollection<TitleSummary> Results { get; } = new();

    [ObservableProperty]
    private string query = "";

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    public SearchViewModel(IMetadataApiClient metadataApiClient)
    {
        _metadataApiClient = metadataApiClient;
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(Query))
        {
            Results.Clear();
            return;
        }

        try
        {
            IsLoading = true;

            var items = await _metadataApiClient.SearchTitlesAsync(Query, CancellationToken.None);

            Results.Clear();
            foreach (var item in items)
                Results.Add(item);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsLoading = false;
        }
    }
}
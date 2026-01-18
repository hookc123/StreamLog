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
using System.Threading;
using System.Threading.Tasks;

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

    private CancellationTokenSource? _debounceCts;

    public SearchViewModel(IMetadataApiClient metadataApiClient)
    {
        _metadataApiClient = metadataApiClient;
    }

    [RelayCommand]
    private Task SearchAsync()
    {
        return SearchInternalAsync(CancellationToken.None);
    }

    private async Task SearchInternalAsync(CancellationToken ct)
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

            var items = await _metadataApiClient.SearchTitlesAsync(Query, ct);

            Results.Clear();
            foreach (var item in items)
                Results.Add(item);
        }
        catch (OperationCanceledException)
        {
            // Expected when the user keeps typing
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

    private async Task DebounceSearchAsync()
    {
        _debounceCts?.Cancel();
        _debounceCts?.Dispose();
        _debounceCts = new CancellationTokenSource();

        var token = _debounceCts.Token;

        try
        {
            await Task.Delay(500, token);
            await SearchInternalAsync(token);
        }
        catch (TaskCanceledException)
        {
            
        }
    }

    partial void OnQueryChanged(string oldValue, string newValue)
    {
        DebounceSearchAsync();
    }
}
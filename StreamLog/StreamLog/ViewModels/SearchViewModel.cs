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
    private readonly IUserSettings _userSettingsProvider;
    private UserSettings _settings = new UserSettings();

    public ObservableCollection<TitleSummary> Results { get; } = new();

    [ObservableProperty]
    private string query = "";

    [ObservableProperty]
    private bool isLoading;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private TitleSummary? selectedTitle;

    [ObservableProperty]
    private TitleDetails? selectedDetails;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenWatchLinkCommand))]
    private WatchAvailability? selectedAvailability;

    [ObservableProperty]
    private Credits? selectedCredits;

    [ObservableProperty]
    private IReadOnlyList<RankedWatchProvider> rankedProviders = new List<RankedWatchProvider>();

    [ObservableProperty]
    private bool isDetailsLoading;

    [ObservableProperty]
    private string? detailsErrorMessage;

    private CancellationTokenSource? _detailsCts;
    private CancellationTokenSource? _debounceCts;

    public SearchViewModel(IMetadataApiClient metadataApiClient, IUserSettings userSettingsProvider)
    {
        _metadataApiClient = metadataApiClient;
        _userSettingsProvider = userSettingsProvider;
        _ = LoadUserSettingsAsync();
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
        _ = DebounceSearchAsync();
    }

    private async Task LoadDetailsAsync()
    {
        DetailsErrorMessage = null;
        SelectedDetails = null;
        SelectedAvailability = null;
        SelectedCredits = null;
        RankedProviders = Array.Empty<RankedWatchProvider>();

        if (SelectedTitle == null)
            return;

        _detailsCts?.Cancel();
        _detailsCts?.Dispose();
        _detailsCts = new CancellationTokenSource();

        var token = _detailsCts.Token;

        try
        {
            IsDetailsLoading = true;

            await LoadUserSettingsAsync();

            var details = await _metadataApiClient.GetTitleDetailsAsync(
                SelectedTitle.TmdbId,
                SelectedTitle.MediaType,
                token);

            if (token.IsCancellationRequested)
                return;

            SelectedDetails = details;

            var availability = await _metadataApiClient.GetWatchAvailabilityAsync(
                details.TmdbId,
                details.MediaType,
                _settings.RegionCode,
                token);

            if (token.IsCancellationRequested)
                return;

            SelectedAvailability = availability;

            var credits = await _metadataApiClient.GetCreditsAsync(
                details.TmdbId,
                details.MediaType,
                token);

            if (token.IsCancellationRequested)
                return;

            SelectedCredits = credits;

            System.Diagnostics.Debug.WriteLine($"[Credits] CastCount={SelectedCredits?.Cast.Count ?? 0} " + $"First={SelectedCredits?.Cast.FirstOrDefault()?.Name ?? "none"}");

            RankedProviders = availability.ToRankedList();

        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            DetailsErrorMessage = ex.Message;
        }
        finally
        {
            IsDetailsLoading = false;
        }
    }

    partial void OnSelectedTitleChanged(TitleSummary? oldValue, TitleSummary? newValue)
    {
        _ = LoadDetailsAsync();
    }

    [RelayCommand(CanExecute = nameof(CanOpenWatchLink))]
    private void OpenWatchLink()
    {
        if (SelectedAvailability == null)
            return;

        if (string.IsNullOrWhiteSpace(SelectedAvailability.TmdbLink))
            return;

        var url = SelectedAvailability.TmdbLink;

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            DetailsErrorMessage = ex.Message;
        }
    }

    private bool CanOpenWatchLink()
    {
        return SelectedAvailability != null &&
               !string.IsNullOrWhiteSpace(SelectedAvailability.TmdbLink);
    }

    private async Task LoadUserSettingsAsync()
    {
        try
        {
            _settings = await _userSettingsProvider.LoadAsync(CancellationToken.None);
        }
        catch
        {
            _settings = new UserSettings(); // fallback to defaults
        }
    }
}
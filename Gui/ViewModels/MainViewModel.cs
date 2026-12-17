using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RagServer.Client;
using RagServer.Gui.Services;

namespace RagServer.Gui.ViewModels;

/// <summary>
/// Main window view model: search, indexing, document management.
/// </summary>
public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly SettingsStore _settings;
    private RagClient? _client;
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    private string _serverUrl = "http://localhost:5000";

    [ObservableProperty]
    private bool _isConnected;

    [ObservableProperty]
    private string _statusMessage = "Not connected";

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private int _searchLimit = 8;

    [ObservableProperty]
    private string? _tagFilter;

    [ObservableProperty]
    private string? _pathPrefixFilter;

    [ObservableProperty]
    private string _resultsHeader = string.Empty;

    [ObservableProperty]
    private SearchResultItem? _selectedResult;

    [ObservableProperty]
    private DocumentItem? _selectedDocument;

    public ObservableCollection<SearchResultItem> SearchResults { get; } = new();
    public ObservableCollection<DocumentItem> Documents { get; } = new();

    public ICommand ConnectCommand { get; }
    public ICommand DisconnectCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand RefreshDocumentsCommand { get; }
    public ICommand IndexPathCommand { get; }
    public ICommand DeleteDocumentCommand { get; }
    public ICommand PruneMissingCommand { get; }
    public ICommand CancelCommand { get; }

    public MainViewModel()
    {
        _settings = new SettingsStore();
        var settings = _settings.Load();

        _serverUrl = settings.ServerUrl;
        _searchLimit = settings.SearchLimit;
        _searchQuery = settings.LastQuery ?? string.Empty;

        ConnectCommand = new AsyncRelayCommand(ConnectAsync, () => !IsBusy);
        DisconnectCommand = new RelayCommand(Disconnect, () => IsConnected);
        SearchCommand = new AsyncRelayCommand(SearchAsync, () => IsConnected && !IsBusy);
        RefreshDocumentsCommand = new AsyncRelayCommand(RefreshDocumentsAsync, () => IsConnected && !IsBusy);
        IndexPathCommand = new AsyncRelayCommand(IndexAsync, () => IsConnected && !IsBusy);
        DeleteDocumentCommand = new AsyncRelayCommand(DeleteDocumentAsync, () => IsConnected && !IsBusy && SelectedDocument is not null);
        PruneMissingCommand = new AsyncRelayCommand(PruneMissingAsync, () => IsConnected && !IsBusy);
        CancelCommand = new RelayCommand(Cancel, () => IsBusy);
    }

    partial void OnSearchQueryChanged(string value)
    {
        // Auto-save on query change is handled in SaveSettings during search.
    }

    private void Cancel()
    {
        _cts?.Cancel();
        StatusMessage = "Cancelling...";
    }

    private async Task ConnectAsync()
    {
        if (string.IsNullOrWhiteSpace(ServerUrl))
        {
            StatusMessage = "Server URL is empty";
            return;
        }

        IsBusy = true;
        StatusMessage = "Connecting...";

        try
        {
            _client?.Dispose();
            _client = new RagClient(ServerUrl.TrimEnd('/'));

            // Test connection by listing documents.
            var response = await _client.ListDocumentsAsync();
            Documents.Clear();
            foreach (var doc in response.Documents)
            {
                Documents.Add(new DocumentItem(doc));
            }

            IsConnected = true;
            StatusMessage = $"Connected. {response.Count} document(s) indexed.";
            SaveSettings();
        }
        catch (Exception ex)
        {
            IsConnected = false;
            StatusMessage = $"Connection failed: {ex.Message}";
            _client?.Dispose();
            _client = null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Disconnect()
    {
        _client?.Dispose();
        _client = null;
        IsConnected = false;
        SearchResults.Clear();
        Documents.Clear();
        StatusMessage = "Disconnected";
    }

    private async Task SearchAsync()
    {
        if (_client is null || string.IsNullOrWhiteSpace(SearchQuery))
            return;

        IsBusy = true;
        StatusMessage = "Searching...";
        SearchResults.Clear();

        _cts = new CancellationTokenSource();

        try
        {
            var response = await _client.SearchAsync(
                SearchQuery,
                SearchLimit,
                TagFilter,
                PathPrefixFilter,
                _cts.Token);

            foreach (var result in response.Results)
            {
                SearchResults.Add(new SearchResultItem(result));
            }

            ResultsHeader = $"Found {response.Count} result(s) for \"{SearchQuery}\"";
            StatusMessage = $"Search completed. {response.Count} result(s).";
            SaveSettings();
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Search cancelled";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Search failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private async Task RefreshDocumentsAsync()
    {
        if (_client is null)
            return;

        IsBusy = true;
        StatusMessage = "Refreshing documents...";

        try
        {
            var response = await _client.ListDocumentsAsync();
            Documents.Clear();
            foreach (var doc in response.Documents)
            {
                Documents.Add(new DocumentItem(doc));
            }

            StatusMessage = $"Refreshed. {response.Count} document(s).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Refresh failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task IndexAsync()
    {
        if (_client is null)
            return;

        // For demo: use the last path or a default.
        var path = SelectedDocument?.Path ?? Environment.CurrentDirectory;

        IsBusy = true;
        StatusMessage = $"Indexing {path}...";

        try
        {
            var response = await _client.IndexAsync(path);
            StatusMessage = $"Indexed: {response.Indexed}, Updated: {response.Updated}, Skipped: {response.Skipped}, Failed: {response.Failed}";

            if (response.Errors.Count > 0)
            {
                StatusMessage += $"\nErrors: {string.Join("; ", response.Errors.Take(3))}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Indexing failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task DeleteDocumentAsync()
    {
        if (_client is null || SelectedDocument is null)
            return;

        IsBusy = true;
        StatusMessage = $"Deleting {SelectedDocument.Path}...";

        try
        {
            var response = await _client.DeleteDocumentAsync(SelectedDocument.Path);
            StatusMessage = response.Deleted
                ? $"Deleted {response.Path}"
                : $"No indexed document found at {response.Path}";

            // Refresh the list.
            await RefreshDocumentsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Delete failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task PruneMissingAsync()
    {
        if (_client is null)
            return;

        IsBusy = true;
        StatusMessage = "Pruning missing documents...";

        try
        {
            var response = await _client.PruneMissingAsync();
            StatusMessage = $"Pruned {response.Pruned} missing document(s).";

            // Refresh the list.
            await RefreshDocumentsAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Prune failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SaveSettings()
    {
        var settings = new AppSettings
        {
            ServerUrl = ServerUrl,
            LastQuery = SearchQuery,
            SearchLimit = SearchLimit
        };

        _settings.Save(settings);
    }

    public void Dispose()
    {
        _client?.Dispose();
        _cts?.Dispose();
    }
}

using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

using StreamLog.Core.Services;
using StreamLog.ViewModels;
using System.Net.Http;

namespace StreamLog;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var apiKey = Environment.GetEnvironmentVariable("STREAMLOG_TMDB_API_KEY") ?? "";
        var httpClient = new HttpClient();

        IMetadataApiClient metadata = new TmdbMetadataApiClient(httpClient, apiKey);

        IUserSettings userSettingsProvider = new JsonUserSettings();

        DataContext = new SearchViewModel(metadata, userSettingsProvider);
    }
}
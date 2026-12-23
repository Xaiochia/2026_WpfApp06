using LiveCharts;
using LiveCharts.Wpf;
using Microsoft.Win32;
using System.IO;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;


namespace _2026_WpfApp06
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly string PetroleumURL = "https://vipmbr.cpc.com.tw/opendata/sixtypeoillistprice";
        private static readonly HttpClient _httpClient = new HttpClient()
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions()
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        private List<Petroleumdata> _allOilData = new List<Petroleumdata>();

        private List<Petroleumdata> _filteredOilData = new List<Petroleumdata>();

        private string selectedChartType = "Column";
        private string selectedChartTypeName = "直條圖 (Column)";

        private readonly Dictionary<string, string> chartFields = new Dictionary<string, string>
        {
            { "參考牌價_金額", "參考牌價_金額" },
            { "營業稅_稅捐", "營業稅_稅捐" }
        };

        public MainWindow()
        {
            InitializeComponent();
            UrlTextBox.Text = PetroleumURL;
        }

        private async void FetchButton_Click(object sender, RoutedEventArgs e)
        {
            string targetUrl = UrlTextBox.Text.Trim();
            if (string.IsNullOrEmpty(targetUrl))
            {
                MessageBox.Show("請輸入有效的油品牌價網址！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            GetDataButton.IsEnabled = false;
            LoadingOverlay.Visibility = Visibility.Visible;
            StatusTextBlock.Text = "正在連線取得中油油品牌價資料...";

            try
            {
                string jsonString = await _httpClient.GetStringAsync(targetUrl);
                StatusTextBlock.Text = $"資料讀取完成！共載入 {_allOilData.Count} 筆油品牌價資料。（{DateTime.Now:HH:mm:ss}）";
            }
            catch (Exception ex)
            {
                // 若學校網路阻擋或連線逾時，自動改讀本機備援 JSON 檔
                string fallbackFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data_OaVg2D.json");
                if (File.Exists(fallbackFile))
                {
                    string localJson = await File.ReadAllTextAsync(fallbackFile);
                    StatusTextBlock.Text = $"線上讀取失敗，已自動載入本機離線資料（共 {_allOilData.Count} 筆）。";
                }
                else
                {
                    StatusTextBlock.Text = $"讀取失敗：{ex.Message}";
                    MessageBox.Show($"無法取得資料：\n{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                GetDataButton.IsEnabled = true;
            }
        }
    }
}
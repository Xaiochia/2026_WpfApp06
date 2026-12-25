using LiveCharts;
using LiveCharts.Defaults;
using LiveCharts.Wpf;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace _2026_WpfApp06
{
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

        // 設定可勾選的數值欄位
        private readonly Dictionary<string, string> chartFields = new Dictionary<string, string>
        {
            { "Reference_List_Price", "參考牌價_金額" },
            { "Business_Tax", "營業稅_稅捐 (%)" }
        };

        public MainWindow()
        {
            InitializeComponent();
            UrlTextBox.Text = PetroleumURL;
            InitializeFieldCheckBoxes();
        }

        // 動態產生下方資料欄位 CheckBox
        private void InitializeFieldCheckBoxes()
        {
            FieldWrapPanel.Children.Clear();
            foreach (var field in chartFields)
            {
                CheckBox cb = new CheckBox
                {
                    Content = field.Value,
                    Tag = field.Key,
                    IsChecked = field.Key == "Reference_List_Price", // 預設勾選「參考牌價_金額」
                    Margin = new Thickness(8, 4, 18, 4),
                    FontSize = 13
                };
                cb.Checked += (s, e) => UpdateChart();
                cb.Unchecked += (s, e) => UpdateChart();
                FieldWrapPanel.Children.Add(cb);
            }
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
                ProcessJsonData(jsonString);
                StatusTextBlock.Text = $"線上資料讀取完成！共載入 {_allOilData.Count} 筆油品牌價資料。（{DateTime.Now:HH:mm:ss}）";
            }
            catch (Exception ex)
            {
                // 若網路阻擋或連線逾時，自動改讀本機備援 JSON 檔
                string fallbackFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data_OaVg2D.json");
                if (File.Exists(fallbackFile))
                {
                    string localJson = await File.ReadAllTextAsync(fallbackFile);
                    ProcessJsonData(localJson);
                    StatusTextBlock.Text = $"線上讀取失敗，已自動載入本機離線資料（共 {_allOilData.Count} 筆）。";
                }
                else
                {
                    StatusTextBlock.Text = $"讀取失敗：{ex.Message}";
                    MessageBox.Show($"無法取得資料，且找不到本機備援檔案：\n{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            finally
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                GetDataButton.IsEnabled = true;
            }
        }

        // 解析 JSON 並更新左側視窗與分類選單
        private void ProcessJsonData(string json)
        {
            _allOilData = JsonSerializer.Deserialize<List<Petroleumdata>>(json, _jsonOptions) ?? new List<Petroleumdata>();

            // 格式化顯示於左側 TextBox
            ContentTextBox.Text = JsonSerializer.Serialize(_allOilData, _jsonOptions);

            // 取得所有不重複的「型別名稱」填入下拉選單
            var categories = _allOilData
                .Select(x => x.Model_Name)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct()
                .ToList();

            CategoryComboBox.ItemsSource = categories;
            if (categories.Count > 0)
            {
                CategoryComboBox.SelectedIndex = 0; // 預設選取第一類（通常為「汽柴油零售」），會自動觸發 SelectionChanged
            }
        }

        // 切換「油品型別」下拉選單
        private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CategoryComboBox.SelectedItem is string selectedCategory)
            {
                _filteredOilData = _allOilData
                    .Where(x => x.Model_Name == selectedCategory)
                    .ToList();

                // 動態更新 Y 軸標題以顯示計價單位
                var units = _filteredOilData.Select(x => x.Pricing_Unit.Trim()).Distinct();
                ChartAxisY.Title = $"數值 ({string.Join(" / ", units)})";

                UpdateChart();
            }
        }

        // 切換「圖表呈現類型」RadioButton
        private void ChartType_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.Tag != null)
            {
                selectedChartType = rb.Tag.ToString() ?? "Column";
                UpdateChart();
            }
        }

        // 核心繪圖邏輯
        private void UpdateChart()
        {
            if (OilChart == null || _filteredOilData == null || _filteredOilData.Count == 0)
                return;

            OilChart.Series.Clear();

            // 組合 X 軸標籤（若產品名稱重複，附上銷售對象或交貨地點以便區分）
            var labels = _filteredOilData.Select(item =>
            {
                string label = item.Product_Name.Trim();
                if (!string.IsNullOrWhiteSpace(item.Target_Customer) && item.Target_Customer.Trim() != "一般自用客戶")
                {
                    label += $"\n({item.Target_Customer.Trim()})";
                }
                else if (!string.IsNullOrWhiteSpace(item.Delivery_Location) && item.Delivery_Location.Trim() != "中油自營站")
                {
                    label += $"\n[{item.Delivery_Location.Trim()}]";
                }
                return label;
            }).ToList();

            ChartAxisX.Labels = labels;

            // 取得目前所有已勾選的欄位 CheckBox
            var checkedBoxes = FieldWrapPanel.Children
                .OfType<CheckBox>()
                .Where(cb => cb.IsChecked == true)
                .ToList();

            foreach (var cb in checkedBoxes)
            {
                string fieldKey = cb.Tag?.ToString() ?? "";
                string fieldTitle = cb.Content?.ToString() ?? "";

                // 擷取該欄位的數值陣列
                List<double> values = _filteredOilData.Select(item =>
                {
                    return fieldKey switch
                    {
                        "Reference_List_Price" => (double)item.Reference_List_Price,
                        "Business_Tax" => (double)item.Business_Tax,
                        _ => 0.0
                    };
                }).ToList();

                // 根據選擇的圖表類型建立對應的 Series
                switch (selectedChartType)
                {
                    case "Column":
                        OilChart.Series.Add(new ColumnSeries
                        {
                            Title = fieldTitle,
                            Values = new ChartValues<double>(values),
                            DataLabels = true
                        });
                        break;

                    case "Line":
                        OilChart.Series.Add(new LineSeries
                        {
                            Title = fieldTitle,
                            Values = new ChartValues<double>(values),
                            PointGeometrySize = 10,
                            DataLabels = true
                        });
                        break;

                    case "StackedColumn":
                        OilChart.Series.Add(new StackedColumnSeries
                        {
                            Title = fieldTitle,
                            Values = new ChartValues<double>(values),
                            DataLabels = true
                        });
                        break;

                    case "Scatter":
                        var scatterPoints = new ChartValues<ObservablePoint>();
                        for (int i = 0; i < values.Count; i++)
                        {
                            scatterPoints.Add(new ObservablePoint(i, values[i]));
                        }
                        OilChart.Series.Add(new ScatterSeries
                        {
                            Title = fieldTitle,
                            Values = scatterPoints,
                            MinPointShapeDiameter = 12,
                            MaxPointShapeDiameter = 12
                        });
                        break;
                }
            }
        }
    }
}
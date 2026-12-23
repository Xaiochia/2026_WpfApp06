using System.Text.Json.Serialization;

namespace _2026_WpfApp06
{
    public class Petroleumdata
    {
        [JsonPropertyName("型別名稱")]
        public string Model_Name { get; set; } = string.Empty;

        [JsonPropertyName("產品編號")]
        public string Product_Code { get; set; } = string.Empty;

        [JsonPropertyName("產品名稱")]
        public string Product_Name { get; set; } = string.Empty;

        [JsonPropertyName("包裝")]
        public string Packaging { get; set; } = string.Empty;

        [JsonPropertyName("銷售對象")]
        public string Target_Customer { get; set; } = string.Empty;

        [JsonPropertyName("交貨地點")]
        public string Delivery_Location { get; set; } = string.Empty;

        [JsonPropertyName("計價單位")]
        public string Pricing_Unit { get; set; } = string.Empty;

        [JsonPropertyName("參考牌價_金額")]
        public decimal Reference_List_Price { get; set; }

        [JsonPropertyName("營業稅_稅捐")]
        public int Business_Tax { get; set; }

        [JsonPropertyName("貨物稅")]
        public string Commodity_Tax { get; set; } = string.Empty;

        [JsonPropertyName("牌價生效日期")]
        public string List_Price_Effective_Date { get; set; } = string.Empty;

        [JsonPropertyName("備註")]
        public string Remarks { get; set; } = string.Empty;
    }
}
using Microsoft.Extensions.Configuration;

namespace Api.Library;

/// <summary>
/// 
/// </summary>
public static class SystemConfig
{
    private static readonly IConfigurationRoot Configuration;
    static SystemConfig()
    {
        // ReSharper disable once StringLiteralTypo
        const string jsonFile = "appsettings.json";
        var configurationBuilder = new ConfigurationBuilder().AddJsonFile(jsonFile, true, true);
        Configuration = configurationBuilder.Build();
    }
    
    /// <summary>
    /// WebPacs伺服器URL
    /// </summary>
    public static string PacsServer => Configuration["PacsServer"];
    /// <summary>
    /// 上傳位置
    /// </summary>
    public static string UploadFiles => Configuration["UploadFiles"];
    /// <summary>
    /// 備份位置
    /// </summary>
    public static string PacsFiles => Configuration["PacsFiles"];
    /// <summary>
    /// 密碼錯誤三次帳戶-暫停使用
    /// </summary>
    public static bool Error3Times => bool.Parse(Configuration["Error3Times"]!);
    /// <summary>
    /// 檢查帳戶三個月未使用-暫停使用
    /// </summary>
    public static bool Unused3Month => bool.Parse(Configuration["Unused3Month"]!);
    /// <summary>
    /// WebSite
    /// </summary>
    public static string WebSite => Configuration["WebSite"];
    /// <summary>
    /// HistoryUrl
    /// </summary>
    public static string HistoryUrl => Configuration["HistoryUrl"];
    /// <summary>
    /// 幾小時一次
    /// </summary>
    public static string HistoryTimes => Configuration["HistoryTimes"];
    /// <summary>
    /// 幾小時一次
    /// </summary>
    // ReSharper disable once IdentifierTypo
    // ReSharper disable once StringLiteralTypo
    public static string CheckDicoms => Configuration["CheckDicoms"];
    /// <summary>
    /// 外部轉檔程式目錄
    /// </summary>
    public static string DcmtkPath => Configuration["DcmtkPath"]; 
}
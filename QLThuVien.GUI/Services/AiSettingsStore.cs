using System.Configuration;
using QLThuVien.ET.TroLyAI;

namespace QLThuVien.GUI.Services.TroLyAI
{
    public static class AiSettingsStore
    {
        public static AiSettings Load() { var a = ConfigurationManager.AppSettings; bool e; bool.TryParse(a["AiEnabled"], out e); return new AiSettings { Enabled = e, Endpoint = a["AiEndpoint"] ?? "http://localhost:11434/v1/chat/completions", Model = a["AiModel"] ?? "qwen2.5:7b", ApiKey = a["AiApiKey"] ?? "" }; }
        public static void Save(AiSettings s) { var c = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None); Set(c, "AiEnabled", s.Enabled.ToString()); Set(c, "AiEndpoint", s.Endpoint ?? ""); Set(c, "AiModel", s.Model ?? ""); Set(c, "AiApiKey", s.ApiKey ?? ""); c.Save(ConfigurationSaveMode.Modified); ConfigurationManager.RefreshSection("appSettings"); }
        static void Set(Configuration c, string k, string v) { if (c.AppSettings.Settings[k] == null) c.AppSettings.Settings.Add(k, v); else c.AppSettings.Settings[k].Value = v; }
    }
}

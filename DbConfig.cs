using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace YOUTUBE
{
    public sealed class DbConfigData
    {
        [JsonPropertyName("host")]    public string Host   { get; set; } = "localhost";
        [JsonPropertyName("port")]    public int    Port   { get; set; } = 3306;
        [JsonPropertyName("user")]    public string User   { get; set; } = "root";
        [JsonPropertyName("pass")]    public string Pass   { get; set; } = "";
        [JsonPropertyName("dbname")]  public string DbName { get; set; } = "youtube_downloader";
        [JsonPropertyName("updated")] public string Updated{ get; set; } = "";

        public string MySqlConnectionString =>
            $"Server={Host};Port={Port};Database={DbName};Uid={User};Pwd={Pass};CharSet=utf8mb4;";
    }

    public static class DbConfig
    {
        private static readonly object _lock = new object();
        private static DbConfigData _cache;
        private static DateTime _cacheMtime = DateTime.MinValue;
        private static string _path;

        public static string Path => _path;
        public static bool IsReady => _cache != null;

        /// <summary>
        /// Inicializa la ruta del db_config.json. Si la carpeta no existe,
        /// se ignora y se usa la config por defecto en memoria (no rompe la app).
        /// </summary>
        public static void Init(string configPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(configPath))
                {
                    Debug.WriteLine("[DbConfig] Init con path vacío; se ignora.");
                    _path = null;
                    return;
                }
                _path = configPath;
                Load();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[DbConfig] Init EX: " + ex);
            }
        }

        public static DbConfigData Load()
        {
            lock (_lock)
            {
                // Sin path -> devolvemos defaults en memoria, nunca null
                if (string.IsNullOrEmpty(_path))
                {
                    if (_cache == null) _cache = new DbConfigData();
                    return _cache;
                }

                try
                {
                    if (!File.Exists(_path))
                    {
                        _cache = new DbConfigData { Updated = DateTime.UtcNow.ToString("o") };
                        SaveInternal(_cache);
                        return _cache;
                    }
                    var mtime = File.GetLastWriteTimeUtc(_path);
                    if (_cache != null && mtime == _cacheMtime) return _cache;

                    string json = File.ReadAllText(_path);
                    var data = JsonSerializer.Deserialize<DbConfigData>(json);
                    _cache = data ?? new DbConfigData();
                    _cacheMtime = mtime;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[DbConfig] Load EX: " + ex);
                    if (_cache == null) _cache = new DbConfigData();
                }
                return _cache;
            }
        }

        public static DbConfigData Get() => Load();

        public static bool Save(DbConfigData data)
        {
            lock (_lock)
            {
                if (data == null) return false;
                data.Updated = DateTime.UtcNow.ToString("o");
                return SaveInternal(data);
            }
        }

        private static bool SaveInternal(DbConfigData data)
        {
            try
            {
                // Sin path: no se puede persistir, pero guardamos en memoria
                if (string.IsNullOrEmpty(_path))
                {
                    _cache = data;
                    return false;
                }

                string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
                string tmp = _path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(_path)) File.Delete(_path);
                File.Move(tmp, _path);
                _cache = data;
                _cacheMtime = File.GetLastWriteTimeUtc(_path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[DbConfig] Save EX: " + ex);
                return false;
            }
        }

        public static DbConfigData RefrescarSiCambio() => Load();

        public static bool TieneDatosCompletos()
        {
            try
            {
                var c = Load();
                return c != null
                    && !string.IsNullOrWhiteSpace(c.Host)
                    && !string.IsNullOrWhiteSpace(c.User)
                    && !string.IsNullOrWhiteSpace(c.DbName)
                    && c.Port > 0;
            }
            catch { return false; }
        }

        public static string RutaConfigEnCarpeta(string carpetaServidorWeb)
        {
            if (string.IsNullOrWhiteSpace(carpetaServidorWeb)) return null;
            try { return System.IO.Path.Combine(carpetaServidorWeb, "db_config.json"); }
            catch { return null; }
        }
    }
}
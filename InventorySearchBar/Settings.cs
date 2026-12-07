using Dalamud.Logging;
using Newtonsoft.Json;
using System;
using System.IO;
using System.Numerics;

namespace InventorySearchBar
{
    public class Settings
    {
        // general
        public bool AutoFocus = false;
        public bool AutoClear = true;
        public bool HightlightTabs = true;

        // keybind
        public KeyBind Keybind = new KeyBind(70, true, false, false); // ctrl + f
        public bool KeybindOnly = true;
        public bool KeybindPassthrough = false;

        // style
        public int SearchBarWidth = 100;
        public Vector4 SearchBarBackgroundColor = new Vector4(0.1f, 0.1f, 0.1f, 1);
        public Vector4 SearchBarTextColor = Vector4.One;

        // offsets
        public int NormalInventoryOffset = 20;
        public int LargeInventoryOffset = 0;
        public int LargestInventoryOffset = 0;
        public int ChocoboInventoryOffset = 0;
        public int RetainerInventoryOffset = 18;
        public int LargeRetainerInventoryOffset = 0;
        public int ArmouryInventoryOffset = 30;

        // filters
        public string TagSeparatorCharacter = ":";
        public string SearchTermsSeparatorCharacter = " ";

        public bool NameFilterEnabled = true;
        public bool NameFilterRequireTag = false;
        public string NameFilterTag = "name";
        public string NameFilterAbbreviatedTag = "n";

        public bool TypeFilterEnabled = true;
        public bool TypeFilterRequireTag = true;
        public string TypeFilterTag = "type";
        public string TypeFilterAbbreviatedTag = "t";

        public bool JobFilterEnabled = true;
        public bool JobFilterRequireTag = true;
        public string JobFilterTag = "job";
        public string JobFilterAbbreviatedTag = "j";

        public bool LevelFilterEnabled = true;
        public bool LevelFilterRequireTag = true;
        public string LevelFilterTag = "level";
        public string LevelFilterAbbreviatedTag = "l";

        public bool TradableFilterEnabled = true;
        public bool  TradableFilterRequireTag = true;
        public string TradableFilterTag = "tradable";
        public string TradableFilterAbbreviatedTag = "trade";

        #region load / save
        private static string JsonPath => Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), "Settings.json");
        public static Settings Load() => LoadFromPath(JsonPath);

        public static Settings LoadFromPath(string path)
        {
            try
            {
                string jsonString = File.ReadAllText(path);
                return JsonConvert.DeserializeObject<Settings>(jsonString)
                    ?? throw new InvalidDataException("Settings file is empty.");
            }
            catch (FileNotFoundException)
            {
                var settings = new Settings();
                SaveToPath(settings, path);
                return settings;
            }
            catch (DirectoryNotFoundException)
            {
                var settings = new Settings();
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                SaveToPath(settings, path);
                return settings;
            }
            catch (Exception e)
            {
                Plugin.Logger?.Error("Error reading settings file; existing settings preserved: " + e.Message);
                throw;
            }
        }

        public static void WriteAtomic(string path, Action<Stream> write)
        {
            var temp = Path.Combine(Path.GetDirectoryName(path)!, "." + Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    write(stream);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public static void Save(Settings settings) => SaveToPath(settings, JsonPath);

        public static void SaveToPath(Settings settings, string path)
        {
            try
            {
                JsonSerializerSettings serializerSettings = new JsonSerializerSettings
                {
                    TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
                    TypeNameHandling = TypeNameHandling.Objects
                };
                string jsonString = JsonConvert.SerializeObject(settings, Formatting.Indented, serializerSettings);

                WriteAtomic(path, stream => { using var writer = new StreamWriter(stream, leaveOpen: true); writer.Write(jsonString); });
            }
            catch (Exception e)
            {
                Plugin.Logger.Error("Error saving settings file: " + e.Message);
            }
        }
        #endregion
    }
}

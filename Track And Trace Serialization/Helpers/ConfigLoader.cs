using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using TrackAndTrace.Models;

namespace TrackAndTrace.Helpers
{
    public static class ConfigLoader
    {
        private static readonly string ConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");
        public static Config Load()
        {
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    throw new FileNotFoundException($"File {ConfigPath} doesn't exist.");
                }

                string jsonContent = File.ReadAllText(ConfigPath);
                Config config = JsonConvert.DeserializeObject<Config>(jsonContent);

                if (config == null)
                {
                    throw new InvalidOperationException("Failed to deserialize the config file.");
                }

                return config;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading config: {ex.Message}");
                throw;
            }
        }
        public static void Save(Config config)
        {
            try
            {
                string jsonContent = JsonConvert.SerializeObject(config, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(ConfigPath, jsonContent);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving config: {ex.Message}");
                throw;
            }
        }
        public static void CreateDefault()
        {
            if (File.Exists(ConfigPath)) return;

            var defaults = new Config
            {
                LineName = "E",
                LocalDB = "Data Source=localhost;Initial Catalog=Yakult;Integrated Security=True",
                IpPLC = "192.168.0.1",
                PLC_Port = 4000,
                IP_Camera = "192.168.0.5",
                SheftLife = 40
            };

            Save(defaults);
            Console.WriteLine($"Default config created at: {ConfigPath}");
        }
    }
}

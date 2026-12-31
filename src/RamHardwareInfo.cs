using System;
using System.Management;

namespace MemoryManager
{
    public class RamHardwareInfo
    {
        public string MemoryType { get; set; }
        public int SpeedMhz { get; set; }
        public int SlotCount { get; set; }
        public string FormFactor { get; set; }
        public string Summary { get; set; }

        public RamHardwareInfo()
        {
            MemoryType = "Unknown";
            FormFactor = "RAM";
            Summary = "Physical Memory";
        }

        public static RamHardwareInfo Read()
        {
            var info = new RamHardwareInfo();
            try
            {
                int slots = 0;
                int speed = 0;
                int smbiosType = 0;
                int formCode = 0;

                using (var searcher = new ManagementObjectSearcher("SELECT SMBIOSMemoryType, MemoryType, Speed, ConfiguredClockSpeed, FormFactor FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        slots++;
                        try
                        {
                            object cfgSpd = obj["ConfiguredClockSpeed"];
                            object rawSpd = obj["Speed"];
                            int s = 0;
                            if (cfgSpd != null) s = Convert.ToInt32(cfgSpd);
                            if (s <= 0 && rawSpd != null) s = Convert.ToInt32(rawSpd);
                            if (s > speed) speed = s;
                        }
                        catch { }

                        try
                        {
                            if (smbiosType == 0 && obj["SMBIOSMemoryType"] != null)
                                smbiosType = Convert.ToInt32(obj["SMBIOSMemoryType"]);
                            if (smbiosType == 0 && obj["MemoryType"] != null)
                                smbiosType = Convert.ToInt32(obj["MemoryType"]);
                        }
                        catch { }

                        try
                        {
                            if (formCode == 0 && obj["FormFactor"] != null)
                                formCode = Convert.ToInt32(obj["FormFactor"]);
                        }
                        catch { }
                    }
                }

                info.SlotCount = slots;
                info.SpeedMhz = speed;
                info.MemoryType = MapDdrType(smbiosType);
                info.FormFactor = formCode == 12 ? "SODIMM" : (formCode == 8 ? "DIMM" : "");

                var parts = new System.Collections.Generic.List<string>();
                if (info.MemoryType != "Unknown") parts.Add(info.MemoryType);
                if (speed > 0) parts.Add(speed + " MHz");
                if (slots > 0) parts.Add(slots + (slots == 1 ? " slot" : " slots"));
                if (info.FormFactor.Length > 0) parts.Add(info.FormFactor);
                info.Summary = parts.Count > 0 ? string.Join(" · ", parts.ToArray()) : "Physical Memory";
            }
            catch
            {
                info.Summary = "Physical Memory";
            }
            return info;
        }

        private static string MapDdrType(int code)
        {
            switch (code)
            {
                case 20: return "DDR";
                case 21: return "DDR2";
                case 24: return "DDR3";
                case 26: return "DDR4";
                case 27: return "LPDDR";
                case 28: return "LPDDR2";
                case 29: return "LPDDR3";
                case 30: return "LPDDR4";
                case 34: return "DDR5";
                case 35: return "LPDDR5";
                default: return "Unknown";
            }
        }
    }
}

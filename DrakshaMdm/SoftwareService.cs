using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace DrakshaMdm
{
    internal class SoftwareService
    {

        public Boolean GetInstalledSoftware(CancellationToken ct)
        {
            var finalList = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

           
            foreach (var item in GetRegistryInstalledSoftware())
                finalList.Add(item);

           
            foreach (var item in ScanProgramFilesDeep())
                finalList.Add(item);

            ct.ThrowIfCancellationRequested();

            foreach (var item in ScanRootForPortableApps())
                finalList.Add(item);

           

            foreach (var item in GetStoreApps())
                finalList.Add(item);

            ct.ThrowIfCancellationRequested();

            string evidenceFolder = ConfigurationManager.AppSettings["SoftwaresPresent"];

            if (!Directory.Exists(evidenceFolder))
            {
                Directory.CreateDirectory(evidenceFolder);
            }
            string fileName = $"softwares_at_{DateTime.Now:yyyyMMdd_HHmmss}.txt";

            string filePath = Path.Combine(evidenceFolder, fileName);

            File.WriteAllLines(filePath, finalList.ToList());

            MdmLogger.Info("Scanned softwares list added in evidence folder.");

            return true ;
        }


      
        private static List<string> GetRegistryInstalledSoftware()
        {
            var list = new List<string>();

            string[] keys =
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            foreach (string keyPath in keys)
            {
                using (var key = Registry.LocalMachine.OpenSubKey(keyPath))
                {
                    if (key == null) continue;

                    foreach (var sub in key.GetSubKeyNames())
                    {
                        using (var sk = key.OpenSubKey(sub))
                        {
                            string name = sk?.GetValue("DisplayName")?.ToString();
                            if (string.IsNullOrWhiteSpace(name)) continue;

                            string version = sk.GetValue("DisplayVersion")?.ToString();
                            string vendor = sk.GetValue("Publisher")?.ToString();

                            list.Add($"{name} | {version} | {vendor}");
                        }
                    }
                }
            }

            return list;
        }


        
        private static List<string> ScanProgramFilesDeep()
        {
            var results = new List<string>();

            string[] roots =
            {
                Environment.GetEnvironmentVariable("ProgramW6432"),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
            };
         
            foreach (string root in roots)
            {
                if (Directory.Exists(root))
                    ScanFolder(root, results);
            }

            return results;
        }


        private static readonly string[] ExecutablePatterns =
            {
                "*.exe", "*.bat", "*.cmd", "*.msi", "*.msp",
                "*.com", "*.ps1", "*.vbs", "*.wsf"
            };
        private static void ScanFolder(string folder, List<string> results)
        {
            try
            {
               
               
                foreach (string pattern in ExecutablePatterns)
                {
                    foreach (var file in Directory.GetFiles(folder, pattern, SearchOption.TopDirectoryOnly))
                        AddExeDetails(file, results);
                }


                foreach (var dir in Directory.GetDirectories(folder))
                {
                    string name = Path.GetFileName(dir);
                    if (IsSystemFolder(name)) continue;

                    ScanFolder(dir, results);
                }
            }
            catch { MdmLogger.Error($"Software scan failed at checkpoint 1, but negligible"); }
        }


        private static void AddExeDetails(string exePath, List<string> results)
        {
            try
            {
                var info = FileVersionInfo.GetVersionInfo(exePath);

                string name = !string.IsNullOrWhiteSpace(info.ProductName)
                    ? info.ProductName
                    : Path.GetFileNameWithoutExtension(exePath);

                string version = info.ProductVersion;

                results.Add($"{name} | {version} | EXE: {exePath}");
            }
            catch { MdmLogger.Error($"Software scan failed at checkpoint 2"); }
        }


        private static bool IsSystemFolder(string name)
        {
            string[] ignore =
            {
               /* "Microsoft",*/
            };

            return ignore.Any(x => name.Equals(x, StringComparison.OrdinalIgnoreCase));
        }


        private static readonly string[] PortableExecutablePatterns =
             {
                "*.exe", "*.bat", "*.cmd", "*.msi", "*.msp",
                "*.com", "*.ps1", "*.vbs", "*.wsf"
            };
        private static List<string> ScanRootForPortableApps()
        {

            var list = new List<string>();

            try
            {
                
                var rootDirs = Directory.GetDirectories("C:\\");

                foreach (string dir in rootDirs)
                {
                    string folderName = Path.GetFileName(dir);

                    
                    if (IsSystemFolder(folderName))
                        continue;

                    try
                    {
                      
                        foreach (string pattern in PortableExecutablePatterns)
                        {
                            foreach (string path in Directory.GetFiles(dir, pattern, SearchOption.AllDirectories))
                            {
                                AddExeDetails(path, list);
                            }
                        }
                    }
                    catch
                    {
                        MdmLogger.Error($"Software scan failed at checkpoint 3, but negligible");
                    }
                }
            }
            catch { MdmLogger.Error($"Software scan failed at checkpoint 4"); }

            return list;
        }



        private static List<string> GetStoreApps()
        {
            var apps = new List<string>();

            try
            {
                Process ps = new Process();
                ps.StartInfo.FileName = "powershell.exe";
                ps.StartInfo.Arguments = "Get-AppxPackage | Select-Object Name, Version | ConvertTo-Json";
                ps.StartInfo.RedirectStandardOutput = true;
                ps.StartInfo.UseShellExecute = false;
                ps.StartInfo.CreateNoWindow = true;
                ps.Start();

                string json = ps.StandardOutput.ReadToEnd();
                ps.WaitForExit();

                var doc = JsonDocument.Parse(json);

                foreach (var element in doc.RootElement.EnumerateArray())
                {
                    string name = element.GetProperty("Name").GetString();
                    string version = element.GetProperty("Version").GetString();

                    apps.Add($"{name} | {version} | Microsoft Store");
                }
            }
            catch { MdmLogger.Error($"Software scan failed at checkpoint 5"); }

            return apps;
        }


    }
}

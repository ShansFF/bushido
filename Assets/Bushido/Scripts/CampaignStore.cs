using System;
using System.IO;
using UnityEngine;

namespace Bushido
{
    // Existing installations keep their PlayerPrefs campaign. New saves also have a recoverable JSON copy.
    static class CampaignStore
    {
        static string FilePath(string key) => Path.Combine(Application.persistentDataPath, key + ".json");

        public static CampaignProgress Load(string key, out string warning)
        {
            warning = "";
            CampaignProgress newest = null;
            bool damaged = false;
            void Read(Func<string> read)
            {
                try
                {
                    string json = read();
                    if (string.IsNullOrEmpty(json)) return;
                    var data = JsonUtility.FromJson<CampaignProgress>(json);
                    if (data == null) { damaged = true; return; }
                    if (newest == null || data.saveRevision > newest.saveRevision) newest = data;
                }
                catch (Exception) { damaged = true; }
            }
            string file = FilePath(key);
            Read(() => PlayerPrefs.GetString(key, ""));
            Read(() => File.Exists(file) ? File.ReadAllText(file) : null);
            Read(() => File.Exists(file + ".bak") ? File.ReadAllText(file + ".bak") : null);
            if (damaged) warning = newest == null ? "No se pudo recuperar la partida anterior." : "Se recuperó una copia de la partida.";
            return newest ?? new CampaignProgress();
        }

        public static bool Save(string key, CampaignProgress progress)
        {
            progress.saveRevision = Math.Max(progress.saveRevision + 1, DateTime.UtcNow.Ticks);
            string json = JsonUtility.ToJson(progress);
            string file = FilePath(key);
            string temp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(temp, json);
                if (File.Exists(file)) File.Replace(temp, file, file + ".bak");
                else File.Move(temp, file);
                return true;
            }
            catch (Exception)
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch (IOException) { }
            }
            try
            {
                PlayerPrefs.SetString(key, json);
                PlayerPrefs.Save();
                return PlayerPrefs.GetString(key, "") == json;
            }
            catch (PlayerPrefsException) { return false; }
        }
    }
}

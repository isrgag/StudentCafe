using System;
using System.IO;
using UnityEngine;

public static class CafeSave
{
    static CafeGame Read(string file)
    {
        if (!File.Exists(file)) return null;
        try
        {
            string json=File.ReadAllText(file);
            var data=JsonUtility.FromJson<CafeGame>(json);
            if(data==null) return null;
            foreach (var field in typeof(CafeGame).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public))
            {
                if (field.Name==nameof(CafeGame.reviews) && data.version==1) continue;
                if (!json.Contains("\""+field.Name+"\"")) return null;
            }
            if(data.version==1)
            {
                data.reviews=new System.Collections.Generic.List<CafeGame.Review>();
                data.version=2;
            }
            if (data.Valid()) return data;
        }
        catch (Exception ex) { Debug.LogWarning("Не удалось загрузить сохранение. "+ex.Message); }
        return null;
    }

    public static CafeGame Load(string path) => Read(path) ?? Read(path+".bak") ?? new CafeGame();

    public static bool Store(string path,CafeGame game)
    {
        try
        {
            if (!game.Valid()) return false;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(game));
            if (File.Exists(path))
                File.Replace(path+".tmp",path,Read(path)!=null ? path+".bak" : null);
            else File.Move(path+".tmp",path);
            return true;
        }
        catch(Exception ex)
        {
            Debug.LogWarning("Не удалось сохранить игру. "+ex.Message);
            return false;
        }
    }
}

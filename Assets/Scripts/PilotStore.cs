using System;
using System.Text;
using System.IO;
using System.Security.Cryptography;
using UnityEngine;

// Offline classroom accounts. Save a salted verifier only, never credentials or session secrets.
public static class PilotStore {
    const int Iterations=120000;
    static string PathFor(string name){
        using(var h=SHA256.Create()){
            var key=BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(name.ToUpperInvariant()))).Replace("-","");
            return Path.Combine(AirRail.auto?AirRail.qaDir:Application.persistentDataPath,"pilots",key+".json");
        }
    }
    [Serializable] class Record {public string pilot,salt,check;}
    static byte[] Derive(string pass,byte[] salt){
        using(var kdf=new Rfc2898DeriveBytes(pass,salt,Iterations,HashAlgorithmName.SHA256))return kdf.GetBytes(32);
    }
    public static string Try(string name,string pass,bool create){
        name=name.Trim();
        if(name.Length<2||name.Length>18||!System.Text.RegularExpressions.Regex.IsMatch(name,@"^[\p{L}\p{N}_-]+$"))return "账号需为 2–18 位汉字、字母、数字或 _ -";
        if(pass.Length<6||pass.Length>64||string.IsNullOrWhiteSpace(pass))return "密码长度请设为 6–64 位";
        try{
            string path=PathFor(name);
            if(create){
                if(File.Exists(path))return "该账号已存在，请直接登录";
                byte[] salt=new byte[16];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(salt);
                var item=new Record{pilot=name,salt=Convert.ToBase64String(salt),check=Convert.ToBase64String(Derive(pass,salt))};
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var stream=new StreamWriter(new FileStream(path,FileMode.CreateNew,FileAccess.Write)))stream.Write(JsonUtility.ToJson(item));
            }else{
                if(!File.Exists(path))return "账号或密码不正确";
                var item=JsonUtility.FromJson<Record>(File.ReadAllText(path));
                byte[] x=Derive(pass,Convert.FromBase64String(item.salt));
                byte[] y=Convert.FromBase64String(item.check);
                if(!CryptographicOperations.FixedTimeEquals(x,y))return "账号或密码不正确";
            }
            return "";
        }catch(Exception){return "本地档案读写失败，请检查目录权限";}
    }
}

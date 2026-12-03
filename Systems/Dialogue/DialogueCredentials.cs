using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace PalicoCompanion.Systems.Dialogue;

// The config keeps only a Windows-user protected blob, bound to its service.
// No clear key enters config JSON, saves, networking, logs or UI labels.
internal static class DialogueCredentials {
    [StructLayout(LayoutKind.Sequential)] struct Blob {public int Length;public IntPtr Data;}
    [DllImport("crypt32.dll",SetLastError=true)] static extern bool CryptProtectData(ref Blob input,string description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
    [DllImport("crypt32.dll",SetLastError=true)] static extern bool CryptUnprotectData(ref Blob input,IntPtr description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob output);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr pointer);
    sealed record Secret(string Origin,string Key);
    internal static string Origin(string endpoint)=>Uri.TryCreate(endpoint,UriKind.Absolute,out var uri)?uri.GetLeftPart(UriPartial.Authority):"";
    static byte[] Transform(byte[] bytes,bool protect){
        if(!OperatingSystem.IsWindows())throw new PlatformNotSupportedException();
        var input=new Blob{Length=bytes.Length,Data=Marshal.AllocHGlobal(bytes.Length)};
        try{
            Marshal.Copy(bytes,0,input.Data,bytes.Length);
            Blob output;
            bool ok=protect?CryptProtectData(ref input,"Palico dialogue",IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output):
                CryptUnprotectData(ref input,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,1,out output);
            if(!ok)throw new InvalidOperationException("Credential protection failed");
            try{var result=new byte[output.Length];Marshal.Copy(output.Data,result,0,result.Length);return result;}
            finally{LocalFree(output.Data);}
        }finally{Marshal.FreeHGlobal(input.Data);Array.Clear(bytes);}
    }
    internal static string Protect(string endpoint,string key){
        key=key.Trim();
        if(key.Length is <1 or >4096||key.AnyControl())throw new ArgumentException("Invalid credential");
        return Convert.ToBase64String(Transform(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new Secret(Origin(endpoint),key))),true));
    }
    static bool AnyControl(this string text){foreach(char c in text)if(char.IsControl(c))return true;return false;}
    internal static string Read(string endpoint,string encrypted){
        if(string.IsNullOrEmpty(encrypted)||encrypted.Length>16384)return null;
        try{
            var data=Transform(Convert.FromBase64String(encrypted),false);
            try{var secret=JsonSerializer.Deserialize<Secret>(data);return secret?.Origin==Origin(endpoint)?secret.Key:null;}
            finally{Array.Clear(data);}
        }catch(Exception e) when(e is FormatException or JsonException or InvalidOperationException or PlatformNotSupportedException){return null;}
    }
}

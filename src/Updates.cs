using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ChronoPhoto {
 public sealed class Updates {
  const string Latest="https://github.com/ptit-dev3313/ChronoPhoto/releases/latest/download/";
  static readonly string Exe=Assembly.GetExecutingAssembly().Location;
  static readonly string Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  static readonly bool Installed=string.Equals(Exe,Path.Combine(Local,"Programs","ChronoPhoto","ChronoPhoto.exe"),StringComparison.OrdinalIgnoreCase);
  string hash;
  public static string[] Verify(byte[] data,byte[] signature) {
   using(var rsa=new RSACryptoServiceProvider(new CspParameters(24)))
   using(var reader=new StreamReader(typeof(Updates).Assembly.GetManifestResourceStream("ChronoPhoto.public.xml"))) {
    rsa.PersistKeyInCsp=false;
    rsa.FromXmlString(reader.ReadToEnd());
    if(!rsa.VerifyData(data,"SHA256",signature)) throw new InvalidDataException();
   }
   var lines=Encoding.ASCII.GetString(data).Split('\n');
   if(lines.Length!=3 || lines[1].Length!=64 || lines[2].Length!=64) throw new InvalidDataException();
   return lines;
  }
  static string Digest(Stream stream) {
   using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
  }
  static HttpClient Client() {
   var client=new HttpClient { Timeout=TimeSpan.FromSeconds(25), MaxResponseContentBufferSize=16777216 };
   client.DefaultRequestHeaders.UserAgent.ParseAdd("ChronoPhoto/1");
   return client;
  }
  public async Task<Version> Check() {
   hash=null;
   using(var client=Client()) {
    var data=await client.GetByteArrayAsync(Latest+"update.txt");
    var sig=await client.GetByteArrayAsync(Latest+"update.sig");
    var manifest=Verify(data,sig);
    var version=Version.Parse(manifest[0]);
    if(version<=typeof(Updates).Assembly.GetName().Version) return null;
    hash=manifest[Installed?2:1];
    return version;
   }
  }
  public async Task Install() {
   if(hash==null) throw new InvalidOperationException();
   byte[] package;
   using(var client=Client()) {
    package=await client.GetByteArrayAsync(Latest+(Installed?"ChronoPhoto-Setup.msi":"ChronoPhoto.exe"));
   }
   if(Digest(new MemoryStream(package))!=hash) throw new InvalidDataException();
   var dir=Installed?Path.Combine(Local,"ChronoPhoto","Updates"):Path.GetDirectoryName(Exe);
   Directory.CreateDirectory(dir);
   var file=Path.Combine(dir,Guid.NewGuid().ToString("N")+(Installed?".msi":".tmp"));
   using(var output=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)) output.Write(package,0,package.Length);
   using(var stream=File.OpenRead(file)) {
    if(Digest(stream)!=hash) throw new InvalidDataException();
    if(Installed) {
     Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),
       "/i \""+file+"\" /quiet /norestart") {UseShellExecute=false,WorkingDirectory=Environment.SystemDirectory});
     return;
    }
   }
   var old=file+".old";
   File.Move(Exe,old);
   try { File.Move(file,Exe); }
   catch { File.Move(old,Exe); throw; }
   try { File.Delete(old); } catch(IOException) {} catch(UnauthorizedAccessException) {}
  }
 }
}

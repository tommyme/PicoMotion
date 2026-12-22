using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Diagnostics;
namespace PicoFace {
 public static class Feed {
  internal static readonly string[] Names="EyeLookDownLeft NoseSneerLeft EyeLookInLeft BrowInnerUp BrowDownRight MouthClose MouthLowerDownRight JawOpen MouthUpperUpRight MouthShrugUpper MouthFunnel EyeLookInRight EyeLookDownRight NoseSneerRight MouthRollUpper JawRight BrowDownLeft MouthShrugLower MouthRollLower MouthSmileLeft MouthPressLeft MouthSmileRight MouthPressRight MouthDimpleRight MouthLeft JawForward EyeSquintLeft MouthFrownLeft EyeBlinkLeft CheekSquintLeft BrowOuterUpLeft EyeLookUpLeft JawLeft MouthStretchLeft MouthPucker EyeLookUpRight BrowOuterUpRight CheekSquintRight EyeBlinkRight MouthUpperUpLeft MouthFrownRight EyeSquintRight MouthStretchRight CheekPuff EyeLookOutLeft EyeLookOutRight EyeWideRight EyeWideLeft MouthRight MouthDimpleLeft MouthLowerDownLeft TongueOut".Split(' ');
  public static string ChannelName(int i)=>Names[i];
  static readonly object gate=new object();
  static readonly float[] raw=new float[52];
  static long last; static int packets,port;
  public static int Received=>Volatile.Read(ref packets);
  public static int Port=>Volatile.Read(ref port);
  public static bool TryCopy(float[] dest){
   if(dest==null||dest.Length<52)return false;
   lock(gate){
    if(last==0||Stopwatch.GetTimestamp()-last>Stopwatch.Frequency/4){Array.Clear(dest,0,52);return false;}
    Array.Copy(raw,dest,52);return true;
   }
  }
  internal static bool Decode(byte[] buf,int len,int source,float[] tmp){
   if(len>buf.Length || (source==29765 ? len<908||buf[2]!=2 : source!=29763||len!=892))return false;
   Buffer.BlockCopy(buf,source==29765?24:8,tmp,0,208);
   for(int i=0;i<52;i++){
    float v=tmp[i];if(!(v>=-0.2f&&v<=1.2f))return false;
    tmp[i]=v<0?0:v>1?1:v;
   }
   lock(gate){
    var t=Stopwatch.GetTimestamp();
    if(port==29765&&source!=port&&t-last<Stopwatch.Frequency/4)return false;
    Array.Copy(tmp,raw,52);port=source;last=t;packets++;
   }
   return true;
  }
 }
 internal sealed class Listener:IDisposable {
  readonly int port; readonly Socket sock;
  volatile bool ended;
  internal Listener(int p){
   port=p;sock=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
   try{sock.ExclusiveAddressUse=true;sock.Bind(new IPEndPoint(IPAddress.Loopback,p));
    new Thread(Run){Name="PicoFace."+p,IsBackground=true}.Start();
   }catch{sock.Dispose();throw;}
  }
  void Run(){
   var temp=new float[52];var data=new byte[4096];
   while(!ended){
    try{int n=sock.Receive(data);Feed.Decode(data,n,port,temp);}
    catch(ObjectDisposedException){return;}
    catch(SocketException){if(!ended)Thread.Sleep(50);}
   }
  }
  public void Dispose(){ended=true;sock.Close();}
 }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using IPA;
namespace PicoFace {
 
 public class Entry {
  static Listener primary,legacy;
  static Listener Open(int p){try{return new Listener(p);}catch(Exception ex){Debug.LogWarning("[PicoFace] "+p+" "+ex.Message);return null;}}
  public static void Start(){
   primary=Open(29765);legacy=Open(29763);
   var go=new GameObject("PicoFace");UnityEngine.Object.DontDestroyOnLoad(go);go.AddComponent<Driver>();
   Debug.Log("[PicoFace] Loopback 29765="+(primary!=null)+" 29763="+(legacy!=null));
  }
  public static void Stop(){primary?.Dispose();legacy?.Dispose();}
 }
 [DefaultExecutionOrder(9900)]
 public partial class Driver:MonoBehaviour{
  struct Binding{public SkinnedMeshRenderer mesh;public int index,channel;public float rest;}
  readonly List<Binding> bindings=new List<Binding>();
  readonly float[] raw=new float[52],values=new float[52],low=new float[52],high=new float[52];
  Component avatar;Type spawned;bool active,changed,diagnose;
  readonly bool[] lip=Array.ConvertAll(Feed.Names,LipFilter.Applies);
  int count;float next,report;
  static string Key(string name)=>name.Replace("_","").Replace(".","").Replace("-","").Replace(" ","").ToLowerInvariant();
  static readonly Dictionary<string,int> map=MakeMap();
  static Dictionary<string,int> MakeMap(){
   var result=new Dictionary<string,int>();
   for(int i=0;i<52;i++){
    string n=Key(Feed.Names[i]);result[n]=i;
    if(n.EndsWith("left"))result[n.Substring(0,n.Length-4)+"l"]=i;
    if(n.EndsWith("right"))result[n.Substring(0,n.Length-5)+"r"]=i;
   }
   return result;
  }
  void Awake(){
   diagnose=Array.IndexOf(Environment.GetCommandLineArgs(),"--pico-face-check")>=0;
   foreach(var a in AppDomain.CurrentDomain.GetAssemblies()){
    spawned=a.GetType("CustomAvatar.Avatar.SpawnedAvatar",false);
    if(spawned!=null)break;
   }
   ResetRange();InitUI();
  }
  void ResetRange(){for(int i=0;i<52;i++){low[i]=1;high[i]=0;}}
  void Bind(){
   if(spawned==null)return;
   var found=UnityEngine.Object.FindObjectOfType(spawned) as Component;
   if(!found)return;
   bindings.Clear();avatar=found;
   foreach(var renderer in avatar.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
    Mesh mesh=renderer.sharedMesh;if(!mesh)continue;
    for(int i=0;i<mesh.blendShapeCount;i++){
     int c;if(!map.TryGetValue(Key(mesh.GetBlendShapeName(i)),out c))continue;
     bindings.Add(new Binding{mesh=renderer,index=i,channel=c,rest=renderer.GetBlendShapeWeight(i)});
    }
   }
   Debug.Log("[PicoFace] Avatar matching blendshapes="+bindings.Count+" adaptive lips enabled");
  }
  long cost;int frames;
  void LateUpdate(){
   if(diagnose&&Time.realtimeSinceStartup>75)diagnose=false;
   if(!diagnose){Drive();return;}
   var tick=System.Diagnostics.Stopwatch.GetTimestamp();
   Drive();
   cost+=System.Diagnostics.Stopwatch.GetTimestamp()-tick;frames++;
  }
  float blinkL=Tuning.L,blinkR=Tuning.R,jaw=Tuning.J;
  bool shutL,shutR;
  static float Blink(float x,float end,ref bool shut){
   shut=x>=end || (shut&&x>end-.09f);
   if(shut)return 1;
   return Mathf.SmoothStep(0,1,Mathf.InverseLerp(.18f,end,x));
  }
  void Drive(){
   float now=Time.realtimeSinceStartup;
   if(!avatar && now>=next){next=now+1;Bind();}
   bool ok=Feed.TryCopy(raw);
   if(ok!=active){active=ok;Debug.Log("[PicoFace] live="+ok+" port="+Feed.Port);}
   if(diagnose&&now>=report){
    if(ok){
     string state="[MotionFace] raw / output ";
     foreach(int c in new[]{28,38,7}){
      float actual=-1;foreach(var b in bindings)if(b.channel==c&&b.mesh){actual=b.mesh.GetBlendShapeWeight(b.index);break;}
      state+=raw[c].ToString("F2")+"/"+actual.ToString("F0")+" ";
     }
     Debug.Log(state+"us="+(cost*1e6/System.Diagnostics.Stopwatch.Frequency/Math.Max(1,frames)).ToString("F1"));
    }
    cost=0;frames=0;
    int total=Feed.Received;
    if(total>count)Debug.Log("[PicoFace] samples="+(total-count)+" ranges blinkL/R jaw smileL/R brow="+Range(28)+" "+Range(38)+" "+Range(7)+" "+Range(19)+" "+Range(21)+" "+Range(3));
    count=total;report=now+.75f;ResetRange();
   }
   if(!ok&&!changed)return;
   float t=1-Mathf.Exp(-Time.unscaledDeltaTime*45);
   float quiet=1-Mathf.Exp(-Time.unscaledDeltaTime*10);
   changed=false;
   for(int i=0;i<52;i++){
    float v=raw[i];if(diagnose&&ok){low[i]=Mathf.Min(low[i],v);high[i]=Mathf.Max(high[i],v);}
    if(i==28 || i==38){
     float other=raw[i==28?38:28];
     // Suppress the weaker side only during a clearly asymmetric wink.
     float mix=Mathf.InverseLerp(.12f,.25f,other-v)*Mathf.InverseLerp(.51f,.66f,other)*(1-Mathf.InverseLerp(.48f,.62f,v));
     v*=1-mix;
    }
    if(i==28)v=Blink(v,blinkL,ref shutL);
    if(i==38)v=Blink(v,blinkR,ref shutR);
    if(i==7)v=Mathf.Clamp01((v-.018f)*jaw);
    if(ok&&lip[i]){
     values[i]=LipFilter.Step(values[i],v,quiet,t);
     if(values[i]>0)changed=true;
     continue;
    }
    values[i]+=t*(v-values[i]);
    if(Mathf.Abs(values[i]-v)<.001f)values[i]=v;if(!ok&&values[i]<.001f)values[i]=0;
    if(values[i]>0)changed=true;
   }
   if(!avatar)return;
   for(int k=0;k<bindings.Count;k++){
    var b=bindings[k];if(b.mesh)b.mesh.SetBlendShapeWeight(b.index,ok||changed?values[b.channel]*100:b.rest);
   }
  }
  string Range(int i)=>low[i].ToString("F2")+"~"+high[i].ToString("F2");
 }
}



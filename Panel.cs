using System;
using System.Collections;
using System.ComponentModel;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using BeatSaberMarkupLanguage.Attributes;
using BeatSaberMarkupLanguage.GameplaySetup;
using TMPro;
using PicoLegs;
namespace PicoFace {
 public partial class Driver:INotifyPropertyChanged {
  GameplaySetup registered;
  [UIComponent("face")] TMP_Text face;
  [UIComponent("eyes")] TMP_Text eyes;
  [UIComponent("body")] TMP_Text body;
  [UIComponent("feet")] TMP_Text feet;
  [UIComponent("knees")] TMP_Text kneesText;
  [UIComponent("hint")] TMP_Text hint;
  [UIAction("#post-parse")] public void Parsed(){Debug.Log("[PicoMotion] Status UI parsed "+(face&&eyes&&body&&feet&&kneesText&&hint)+" "+First+" / "+Second);}
  IEnumerator Register(){
   yield return null;
   var g=GameplaySetup.Instance;
   if(g!=null&&!ReferenceEquals(g,registered)){
    g.AddTab("PicoMotion","PicoMotion.Menu.bsml",this,MenuType.Solo);registered=g;
   }
  }
  void Loaded(Scene s,LoadSceneMode mode){if(s.name=="MainMenu")StartCoroutine(Register());}
  readonly Calibration cal=new Calibration();
  string file,note;
  float until,unlock;
  public event PropertyChangedEventHandler PropertyChanged;
  [UIValue("first")] public string First=>cal.First();
  [UIValue("second")] public string Second=>cal.Second();
  void Labels(){
   PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(nameof(First)));
   PropertyChanged?.Invoke(this,new PropertyChangedEventArgs(nameof(Second)));
   unlock=Time.realtimeSinceStartup+.55f;
  }
  void Apply(Tuning c){blinkL=c.left;blinkR=c.right;jaw=c.jaw;shutL=shutR=false;}
  void InitUI(){
   SceneManager.sceneLoaded+=Loaded;
   file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UserData","PicoMotion.json");
   try{if(File.Exists(file)){
    var c=JsonUtility.FromJson<Tuning>(File.ReadAllText(file));
    if(c!=null&&c.Valid())Apply(c);
   }}catch(Exception e){Debug.LogWarning(e.Message);}
   Debug.Log($"[PicoMotion] Tuning {blinkL:F2} / {blinkR:F2} / {jaw:F2}");
   StartCoroutine(Display());
  }
  void End(string s){cal.Cancel();note=s;until=Time.realtimeSinceStartup+3;Labels();}
  [UIAction("primary")]public void Primary(){
   if(Time.realtimeSinceStartup<unlock)return;
   if(cal.step>=5){
    var c=cal.draft;
    if(c==null||!c.Valid()){End("Invalid - unchanged");return;}
    try{
     File.WriteAllText(file+".tmp",JsonUtility.ToJson(c));
     if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");else File.Move(file+".tmp",file);
    }catch(Exception e){Debug.LogWarning(e.Message);End("Save failed - unchanged");return;}
    Apply(c);End(cal.step==6?"Defaults restored":"Saved");return;
   }
   if(!active){End("No face signal");return;}
   if(cal.step!=0&&!cal.ready)return;
   cal.Next();Labels();
  }
  [UIAction("secondary")]public void Secondary(){
   if(cal.step!=0){End("Cancelled - unchanged");return;}
   if(Time.realtimeSinceStartup<unlock)return;
   cal.Reset();Labels();
  }
  static string Mark(int i)=>(Bridge.Driven&i)!=0?"<color=#68FFBA>ON</color>":"<color=#FF936D>--</color>";
  IEnumerator Display(){
   var wait=new WaitForSecondsRealtime(.2f);
   while(true){
    yield return wait;
    if(!face||!face.isActiveAndEnabled){if(cal.step!=0)End("Cancelled - unchanged");continue;}
    float now=Time.realtimeSinceStartup;
    if(cal.step>=1&&cal.step<=4){
     if(!active)End("Signal lost - unchanged");
     else if(!cal.ready){cal.Sample(raw[28],raw[38],raw[7]);if(cal.ready)Labels();}
    }
    face.text=cal.step!=0?cal.Prompt():now<until?note:!active?"Face   |   No signal":!avatar||bindings.Count==0?"Face   |   No compatible mesh":"Face   |   Live   /   "+bindings.Count+" shapes";
    eyes.text=active?$"Blink L {values[28]:P0}   R {values[38]:P0}    Jaw {values[7]:P0}":"Blink L --   R --    Jaw --";
    body.text="Body   |   "+Bridge.Source;
    feet.text="Waist "+Mark(1)+"    L foot "+Mark(2)+"    R foot "+Mark(4);
    kneesText.text=Knees.Status;
    var c=cal.draft;
    hint.text=cal.step==0?$"L {blinkL:F2}   R {blinkR:F2}   Jaw {jaw:F2}x":cal.step>=5?$"L {c.left:F2}   R {c.right:F2}   Jaw {c.jaw:F2}x":cal.ready?"Captured - relax, then Next":"Hold steady for 1 second";
   }
  }
 }
}

using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using IPA;
namespace LegCheck {
public class Measure:MonoBehaviour {
 Component rig,ik;float next;int samples;
 static object G(object o,string name){
 if(o==null)return null;
 var t=o.GetType();var f=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
 return t.GetProperty(name,f)?.GetValue(o)??t.GetField(name,f)?.GetValue(o);
 }
 static string H(object x)=> x is Transform t && t ? t.position.y.ToString("F3",System.Globalization.CultureInfo.InvariantCulture):"-";
 System.Collections.IEnumerator Start(){var wait=new WaitForEndOfFrame();while(true){yield return wait;Sample();}} void Sample(){
 float now=Time.realtimeSinceStartup;
 if(now<next)return; next=now+.2f; if(++samples%5==0)PicoLegs.Bridge.forceFallback=System.IO.File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"UserData","PicoLegs","fallback.test"));
 if(now>75){PicoLegs.Bridge.check=false;Destroy(gameObject);return;}
 try{
 if(!rig||!ik){
 next=now+1;
 var a=AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x=>x.GetType("CustomAvatar.Tracking.TrackingRig")!=null);
 if(a==null)return;
 rig=FindObjectOfType(a.GetType("CustomAvatar.Tracking.TrackingRig")) as Component;
 ik=FindObjectOfType(a.GetType("CustomAvatar.Avatar.AvatarIK")) as Component;
 if(!rig||!ik)return;
 }
 var solver=G(ik,"solver");var refs=G(ik,"references");
 string msg="[PicoPose] "+G(rig,"calibrationMode")+" ik="+((Behaviour)ik).isActiveAndEnabled+" w="+G(solver,"IKPositionWeight");
 foreach(var k in new[]{"leftFoot","rightFoot","pelvis"}){
 var node=G(rig,k); bool hip=k=="pelvis"; var leg=G(solver,hip?"spine":k.Replace("Foot","Leg"));
 msg+=" "+k+"="+G(node,"isTracking")+","+G(node,"isCalibrated")+","+H(G(node,"transform"))+","+H(G(leg,hip?"pelvisTarget":"target"))+","+H(G(refs,k))+","+G(leg,hip?"pelvisPositionWeight":"positionWeight");
 }
 PicoLegs.Knees.Report();if(samples%5==0)Debug.Log(msg);
 }catch(Exception e){Debug.Log("[PicoPose] "+e);next=now+5;}
 }
}}



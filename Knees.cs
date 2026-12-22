using UnityEngine;
using RootMotion.FinalIK;
namespace PicoLegs {
public static class Knees {
 class Hint {
  Transform goal,original;float old,weight;bool set;
  public float angle;
  public void UpdateHint(IKSolverVR.Leg leg,Transform thigh,int i,bool valid){
   if(valid && thigh && leg.positionWeight>.1f){
    var poses=BodyFeature.points;
    var hip=poses[3+i].position;var knee=poses[5+i].position;var ankle=poses[7+i].position;
    var a=knee-hip;var b=ankle-knee;
    if(a.sqrMagnitude>.025f&&b.sqrMagnitude>.025f&&a.sqrMagnitude<1&&b.sqrMagnitude<1){
     angle=Vector3.Angle(-a,b);
     float w=Mathf.Clamp01((165-angle)/40f);
     if(w>.01f){
      var origin=Bridge.nodes[0].parent;
      if(!goal){goal=new GameObject("PicoKnee").transform;goal.SetParent(thigh.root,false);}
      if(!set){original=leg.bendGoal;old=leg.bendGoalWeight;set=true;}
      var dir=origin?origin.TransformVector(a):a;
      var target=thigh.position+dir;
      float t=1-Mathf.Exp(-40*Time.unscaledDeltaTime);
      goal.position=weight==0?target:Vector3.Lerp(goal.position,target,t);
      weight=Mathf.Lerp(weight,w,t);
      leg.bendGoal=goal;leg.bendGoalWeight=weight;return;
     }
    }
   }
   if(set){if(leg.bendGoal==goal){leg.bendGoal=original;leg.bendGoalWeight=old;}set=false;weight=0;}
  }
 }
 internal static string Status=>active&&last&&Bridge.Active?$"Knee L {l.angle:F0}°    R {r.angle:F0}°":"Knees   |   Auto IK";
 static VRIK last;static Hint l,r;static float next;static bool active;
 static int frames;static long cost;
 public static void Before(VRIK __instance){
  if(last!=__instance){last=__instance;l=new Hint();r=new Hint();}
  var s=last.solver;var refs=last.references;
  if(s==null||refs==null)return;
  long begin=Bridge.check?System.Diagnostics.Stopwatch.GetTimestamp():0;
  bool valid=Bridge.Active&&Bridge.nodes[0];
  if(active!=valid){active=valid;Debug.Log("[PicoLegs] knee input="+active);}
  l.UpdateHint(s.leftLeg,refs.leftThigh,0,valid);
  r.UpdateHint(s.rightLeg,refs.rightThigh,1,valid);
  if(!Bridge.check)return;
  cost+=System.Diagnostics.Stopwatch.GetTimestamp()-begin;frames++;
 }
 internal static void Report(){
  if(!last)return;
  var s=last.solver;var refs=last.references;bool valid=Bridge.Active;
  if(Time.realtimeSinceStartup<next||frames==0)return;
  next=Time.realtimeSinceStartup+.4f;
  Debug.Log($"[MotionKnee] active={valid} input={l.angle:F0}/{r.angle:F0} avatar={Angle(refs.leftThigh,refs.leftCalf,refs.leftFoot):F0}/{Angle(refs.rightThigh,refs.rightCalf,refs.rightFoot):F0} weight={s.leftLeg.bendGoalWeight:F2}/{s.rightLeg.bendGoalWeight:F2} us={cost*1e6/System.Diagnostics.Stopwatch.Frequency/frames:F1}");
  frames=0;cost=0;
 }
 static float Angle(Transform a,Transform b,Transform c)=>a&&b&&c?Vector3.Angle(a.position-b.position,c.position-b.position):0;
}
}

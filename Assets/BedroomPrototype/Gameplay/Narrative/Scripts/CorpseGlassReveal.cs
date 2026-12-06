using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// The glass over the corpse's face and how it breaks (Night 3: glass.fracture, then glass.reveal).
// Face-mask mode (sourceGlass empty, the CorpseGlass model): the fragments are the ready-made face mask pieces. Fracture
// swaps them to a cracked material; the reveal lets each piece fall a little and fade out, uncovering the grey face.
// Body glass: falls off day by day, always read from MorningTaskManager.CurrentDay, so starting, retrying or jumping to a
// day shows the right stage. Day 1 all glass; from the Day 2 morning day1Glass is gone; from the Day 3 morning day2Glass too.
// Legacy mode (sourceGlass set): the old whole-body shell is baked and sliced into the fragments at start.
public sealed class CorpseGlassReveal:MonoBehaviour
{
 public SkinnedMeshRenderer[] sourceGlass;public Transform fragmentRoot,face;public MeshRenderer[] fragments;public Light revealFill;public SkinnedMeshRenderer corpseIdentity,playerIdentity;
 [Min(.1f)]public float fractureSeconds=.6f,revealSeconds=1.8f,observeSeconds=.8f;public int night2RemovedPieces=3,night3RemovedPieces=6;public float fragmentFall=.5f;
 [Header("Face mask mode")][Tooltip("Mask material once glass.fracture has cracked it.")]public Material crackedMaterial;[Tooltip("Transparent copy of the cracked material, used while the pieces fade out.")]public Material fadeMaterial;
 [Tooltip("How far (m) the pieces drop and slide off the face during the reveal.")]public float maskFall=.12f;[Tooltip("Mask pieces lost at the end of the fracture (legacy mode always loses 2).")]public int piecesLostOnFracture;
 [Header("Body glass by day")][Tooltip("Glass worn on Day 1 only (forearms, hands, lower legs, feet).")]public Renderer[] day1Glass=new Renderer[0];[Tooltip("Glass worn on Days 1 and 2 (torso, thighs, upper arms, neck, head).")]public Renderer[] day2Glass=new Renderer[0];
 public bool Finished{get;private set;}public bool Cracked{get;private set;}public bool Ready{get;private set;}
 bool MaskMode=>sourceGlass==null||sourceGlass.Length==0;
 Vector3[] home;Quaternion[] homeRotation;Vector3[] homeScale;Material[][] intactMaterials;MaterialPropertyBlock block;readonly List<Mesh> meshes=new List<Mesh>();
 static readonly int BaseColorId=Shader.PropertyToID("_BaseColor");
 // The corpse is the player: its body and glass have their own meshes, but every one of them hangs on the player's skeleton.
 public bool SharedSkeleton
 {
  get
  {
   if(!corpseIdentity||!playerIdentity)return false;var corpseMeshes=GetComponentsInChildren<SkinnedMeshRenderer>(true);
   if(System.Array.IndexOf(corpseMeshes,corpseIdentity)<0)return false;foreach(var mesh in corpseMeshes)if(!SameSkeleton(mesh,playerIdentity))return false;return true;
  }
 }
 // Same bone names, each under the same parent bone. The object holding the root bone may be named differently.
 public static bool SameSkeleton(SkinnedMeshRenderer a,SkinnedMeshRenderer b)
 {
  var first=BoneParents(a);var second=BoneParents(b);if(first==null||second==null||first.Count!=second.Count)return false;
  foreach(var bone in first)if(!second.TryGetValue(bone.Key,out var parent)||parent!=bone.Value)return false;return true;
 }
 static Dictionary<string,string> BoneParents(SkinnedMeshRenderer mesh)
 {
  var bones=mesh.bones;if(bones.Length==0)return null;var known=new HashSet<Transform>(bones);var parents=new Dictionary<string,string>();
  foreach(var bone in bones){if(!bone||parents.ContainsKey(bone.name))return null;parents.Add(bone.name,known.Contains(bone.parent)?bone.parent.name:"");}return parents;
 }
 MorningTaskManager tasks;int shownDay;
 void OnEnable(){var phases=GetComponent<CorpseEncounterController>().phases;tasks=phases?phases.tasks:null;if(!tasks)return;tasks.Changed+=DayMayHaveChanged;ApplyDayStage(tasks.CurrentDay);}
 void OnDisable(){if(tasks)tasks.Changed-=DayMayHaveChanged;}
 // Changed also fires for replies and objectives; only a new day touches the glass (it changes while the screen is black).
 void DayMayHaveChanged(){if(tasks.CurrentDay!=shownDay)ResetForNight(tasks.CurrentDay);}
 void ApplyDayStage(int day){shownDay=day;foreach(var r in day1Glass)if(r)r.enabled=day<2;foreach(var r in day2Glass)if(r)r.enabled=day<3;}
 IEnumerator Start(){yield return null;yield return null;BuildFragments();ResetForNight(tasks.CurrentDay);}
 void OnDestroy(){foreach(var mesh in meshes)if(mesh)Destroy(mesh);}
 public void BuildFragments()
 {
  if(Ready)return;int count=fragments.Length;if(count==0)return;
  if(MaskMode)
  {
   home=new Vector3[count];homeRotation=new Quaternion[count];homeScale=new Vector3[count];intactMaterials=new Material[count][];
   for(int i=0;i<count;i++){var t=fragments[i].transform;home[i]=t.localPosition;homeRotation[i]=t.localRotation;homeScale[i]=t.localScale;intactMaterials[i]=fragments[i].sharedMaterials;}
   Ready=true;return;
  }
  var baked=new List<Mesh>();var matrices=new List<Matrix4x4>();var materials=new List<Material>();float minZ=float.MaxValue,maxZ=float.MinValue;
  foreach(var source in sourceGlass){var mesh=new Mesh();source.BakeMesh(mesh);baked.Add(mesh);matrices.Add(fragmentRoot.worldToLocalMatrix*source.transform.localToWorldMatrix);materials.AddRange(source.sharedMaterials);foreach(var v in mesh.vertices){var p=matrices[matrices.Count-1].MultiplyPoint3x4(v);minZ=Mathf.Min(minZ,p.z);maxZ=Mathf.Max(maxZ,p.z);}}
  var vertices=new List<Vector3>[count];var triangles=new List<int>[count][];for(int i=0;i<count;i++){vertices[i]=new List<Vector3>();triangles[i]=new List<int>[materials.Count];for(int j=0;j<materials.Count;j++)triangles[i][j]=new List<int>();}
  int materialOffset=0;for(int s=0;s<baked.Count;s++){var mesh=baked[s];var vs=mesh.vertices;for(int sub=0;sub<mesh.subMeshCount;sub++){var indices=mesh.GetTriangles(sub);for(int t=0;t<indices.Length;t+=3){var a=matrices[s].MultiplyPoint3x4(vs[indices[t]]);var b=matrices[s].MultiplyPoint3x4(vs[indices[t+1]]);var c=matrices[s].MultiplyPoint3x4(vs[indices[t+2]]);var center=(a+b+c)/3;int slice=Mathf.Clamp(Mathf.FloorToInt((center.z-minZ)/Mathf.Max(.001f,maxZ-minZ)*(count/2)),0,count/2-1);int part=slice*2+(center.x>=0?1:0);int start=vertices[part].Count;vertices[part].Add(a);vertices[part].Add(b);vertices[part].Add(c);triangles[part][materialOffset+sub].Add(start);triangles[part][materialOffset+sub].Add(start+1);triangles[part][materialOffset+sub].Add(start+2);}}materialOffset+=mesh.subMeshCount;}
  home=new Vector3[count];homeRotation=new Quaternion[count];for(int i=0;i<count;i++){var mesh=new Mesh{name="Runtime corpse glass fragment "+i};var bounds=new Bounds();if(vertices[i].Count>0){bounds=new Bounds(vertices[i][0],Vector3.zero);foreach(var v in vertices[i])bounds.Encapsulate(v);}var centered=new List<Vector3>();foreach(var v in vertices[i])centered.Add(v-bounds.center);mesh.SetVertices(centered);mesh.subMeshCount=materials.Count;for(int sub=0;sub<materials.Count;sub++)mesh.SetTriangles(triangles[i][sub],sub);mesh.RecalculateNormals();mesh.RecalculateBounds();fragments[i].GetComponent<MeshFilter>().sharedMesh=mesh;fragments[i].sharedMaterials=materials.ToArray();fragments[i].transform.localPosition=bounds.center;fragments[i].transform.localRotation=Quaternion.identity;home[i]=bounds.center;homeRotation[i]=Quaternion.identity;meshes.Add(mesh);}
  foreach(var mesh in baked)Destroy(mesh);Ready=true;
 }
 void HideOriginal(){if(sourceGlass==null)return;foreach(var r in sourceGlass)if(r)r.enabled=false;}
 void RestoreFragment(int i)
 {
  var t=fragments[i].transform;t.localPosition=home[i];t.localRotation=homeRotation[i];
  if(MaskMode){t.localScale=homeScale[i];fragments[i].sharedMaterials=intactMaterials[i];fragments[i].SetPropertyBlock(null);}
 }
 public void ResetForNight(int night)
 {
  ApplyDayStage(night);if(revealFill)revealFill.enabled=false;if(!Ready)BuildFragments();Finished=false;Cracked=false;if(!Ready)return;HideOriginal();int removed=night>=3?night3RemovedPieces:night==2?night2RemovedPieces:0;
  for(int i=0;i<fragments.Length;i++){RestoreFragment(i);fragments[i].enabled=i>=removed;}
 }
 public void ApplyCompleted(){if(revealFill)revealFill.enabled=false;if(!Ready)BuildFragments();Finished=true;Cracked=true;HideOriginal();foreach(var r in fragments)if(r)r.enabled=false;}
 void SetMaterial(Material m){if(!m)return;foreach(var r in fragments)if(r){var mats=r.sharedMaterials;for(int k=0;k<mats.Length;k++)mats[k]=m;r.sharedMaterials=mats;}}
 public IEnumerator Fracture()
 {
  Cracked=true;if(MaskMode)SetMaterial(crackedMaterial);
  float t=0;while(t<fractureSeconds){t+=GamePause.UnscaledDeltaTime;for(int i=0;i<fragments.Length;i++)if(fragments[i].enabled)fragments[i].transform.localPosition=home[i]+new Vector3(Mathf.Sin(t*65+i)*.004f,0,0);yield return null;}
  for(int i=0;i<fragments.Length;i++)fragments[i].transform.localPosition=home[i];
  int lose=MaskMode?piecesLostOnFracture:2;int removed=0;for(int i=0;i<fragments.Length&&removed<lose;i++)if(fragments[i].enabled){fragments[i].enabled=false;removed++;}
 }
 public IEnumerator Reveal(BedroomPhaseController phases)
 {
  if(!Ready)BuildFragments();HideOriginal();if(revealFill){revealFill.transform.position=face.position+new Vector3(.15f,.3f,.1f);revealFill.enabled=true;}
  if(MaskMode){if(block==null)block=new MaterialPropertyBlock();SetMaterial(fadeMaterial?fadeMaterial:crackedMaterial);}
  Vector3[] startWorld=new Vector3[fragments.Length];for(int i=0;i<fragments.Length;i++)startWorld[i]=fragments[i].transform.position;
  float t=0;while(t<revealSeconds){t+=GamePause.UnscaledDeltaTime;float p=Mathf.Clamp01(t/Mathf.Max(.1f,revealSeconds));phases.SetNarrativeFocus(face,Mathf.SmoothStep(0,1,p*2));
   for(int i=0;i<fragments.Length;i++)if(fragments[i].enabled)
   {
    float fall=Mathf.Clamp01((p-i*.025f)*1.5f);var tr=fragments[i].transform;
    if(MaskMode)
    {
     // Pieces slip off the face: a small drop in world space, sideways away from the centre, tumbling, and fading out.
     var side=Vector3.ProjectOnPlane(startWorld[i]-face.position,Vector3.up);side=side.sqrMagnitude>1e-6f?side.normalized:(i%2==0?Vector3.left:Vector3.right);
     tr.position=startWorld[i]+(side*.6f+Vector3.down)*(maskFall*fall*fall)+side*.02f*fall;
     tr.localRotation=homeRotation[i]*Quaternion.Euler(fall*(50+i*7),fall*30,fall*(i%2==0?35:-35));
     block.SetColor(BaseColorId,new Color(1,1,1,1-Mathf.SmoothStep(.2f,1,fall)));fragments[i].SetPropertyBlock(block);
    }
    else{tr.localPosition=home[i]+new Vector3((i%2==0?-.12f:.12f)*fall,-fragmentFall*fall,0);tr.localRotation=homeRotation[i]*Quaternion.Euler(fall*(60+i*5),fall*35,fall*(i%2==0?40:-40));}
    if(fall>=1)fragments[i].enabled=false;
   }
   yield return null;}
  ApplyCompleted();if(revealFill)revealFill.enabled=true;yield return GamePause.WaitRealtime(observeSeconds);t=0;while(t<.4f){t+=GamePause.UnscaledDeltaTime;phases.SetNarrativeFocus(face,1-Mathf.Clamp01(t/.4f));yield return null;}phases.SetNarrativeFocus(null,0);if(revealFill)revealFill.enabled=false;
 }
}

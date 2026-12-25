using UnityEngine;
using System.Collections.Generic;

public static class VisitorArt
{
    static GameObject catalogue;
    static Material paint;
    static readonly Dictionary<string,MeshFilter> pieces=new Dictionary<string,MeshFilter>();

    static void Load()
    {
        if(catalogue && paint) return;
        catalogue=Resources.Load<GameObject>("Visitors");
        pieces.Clear();
        foreach(var mesh in catalogue.GetComponentsInChildren<MeshFilter>(true)) pieces.Add(mesh.name,mesh);
        paint=new Material(Resources.Load<Material>("Interiors/Maple")){name="Visitors"};
        var tex=new Texture2D(32,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        int[] colors={0x191630,0xfff8e8,0xffb648,0xe76843,0x66e4ed,0xb9ffff,0x3b92ca,0x293662,0xbda2f9,0xf2d6ff,0x8560c3,0xff8392,0x5bdeb3,0xc7ffd7,0x1f9189,0xf9db67,0x493029,0x865034,0xb5763a,0xd99549,0x416879,0x859fa2,0xcef0e8,0x8fc557,0x9e5b3d,0xc99059,0xddd2b5,0xb3a286,0x884358,0xb43947,0x387f86,0x53516a};
        for(int i=0;i<colors.Length;i++)
        {
            int c=colors[i];
            tex.SetPixel(i,0,new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
        }
        tex.Apply(false,true);
        paint.SetTexture("_BaseMap",tex);
        paint.SetFloat("_Smoothness",.27f);
    }

    public static Transform Part(Transform parent,string key,bool center=false)
    {
        Load();
        var src=pieces[key];
        var t=new GameObject(key,typeof(MeshFilter),typeof(MeshRenderer)).transform;
        t.SetParent(parent,false);
        var m=catalogue.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
        t.localRotation=m.rotation;t.localScale=m.lossyScale;
        if(center)t.localPosition=-m.MultiplyVector(src.sharedMesh.bounds.center);
        t.GetComponent<MeshFilter>().sharedMesh=src.sharedMesh;
        t.GetComponent<MeshRenderer>().sharedMaterial=paint;
        return t;
    }

    public static Transform Pivot(Transform parent,string name,Vector3 offset)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.localPosition=offset;
        return t;
    }

    public static void AnimateGhost(Transform root,GhostType kind,out Transform eyes,out Transform left,out Transform right)
    {
        string id=kind.ToString();
        // Use the eye mesh in imported coordinates to align the face with local +Z.
        var face=Pivot(root,"Face",Vector3.zero);

        Part(face,id);
        eyes=Pivot(face,"Blink",Vector3.up*.235f);
        var eyeMesh=Part(eyes,id+"Eyes");
        eyeMesh.localPosition=-Vector3.up*.235f;
        var center=eyeMesh.GetComponent<MeshFilter>().sharedMesh.bounds.center;
        var front=face.InverseTransformPoint(eyeMesh.TransformPoint(center));
        front.y=0;
        if(front.sqrMagnitude>.001f)
            face.localRotation=Quaternion.Inverse(Quaternion.LookRotation(front));
        left=Pivot(root,"Left",Vector3.zero);
        right=Pivot(root,"Right",Vector3.zero);
        Part(left,id+"Hand");Part(right,id+"Hand");
        right.localRotation=Quaternion.Euler(0,180,0);
        var glow=Pivot(root,"Aura",Vector3.forward*.33f).gameObject.AddComponent<Light>();
        glow.type=LightType.Point;
        glow.color=kind==GhostType.Wanderer?new Color(.22f,.8f,1):kind==GhostType.Stalker?new Color(.92f,.43f,1):new Color(.26f,1,.64f);
        glow.range=1.62f;glow.intensity=.24f;glow.shadows=LightShadows.None;
    }

    public static void Pose(Transform eyes,Transform left,Transform right,GhostType kind,float time,float progress)
    {
        float t=time*(kind==GhostType.Poltergeist?4.6f:3.2f);
        float blink=Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(time,3.7f)-.16f)*11);
        eyes.localScale=new Vector3(1,.07f+.93f*blink,1);
        float raise=kind==GhostType.Poltergeist?.17f:kind==GhostType.Stalker?.035f:-.06f;
        float wave=Mathf.Sin(t)*.085f;
        left.localPosition=new Vector3(-.48f,raise+wave+progress*.26f,.145f);
        right.localPosition=new Vector3(.48f,raise-wave+progress*.26f,.145f);
        left.localRotation=Quaternion.Euler(12,0,Mathf.Sin(t)*23);
        right.localRotation=Quaternion.Euler(-12,180,Mathf.Cos(t)*23);
    }
}

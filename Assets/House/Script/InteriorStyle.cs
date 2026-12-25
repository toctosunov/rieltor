using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

// One baked mesh per room for trim, wall panels, art, textiles and plants.
public sealed class InteriorStyle : MonoBehaviour
{
    static Material surface;
    static readonly Dictionary<int,int> slots = new Dictionary<int,int>();
    static Texture2D swatches;
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<int> indices = new List<int>();
    Mesh geometry,shelfMesh;
    Vector3 origin;
    Quaternion basis=Quaternion.identity;
    float edge, height, footprint;
    static Material vista;
    readonly List<int> scenery=new List<int>();

    void Picture(float x,float y,float z,float w,float h,bool landscape)
    {
        if(!vista)
        {
            vista=new Material(Resources.Load<Material>("Interiors/Maple"));
            vista.SetTexture("_BaseMap",Resources.Load<Texture2D>("Coast"));
            vista.SetFloat("_Smoothness",0);
            vista.SetFloat("_SpecularHighlights",0);
        }
        int first=points.Count;
        Vector3 center=origin+basis*new Vector3(x,y,z);
        var right=basis*Vector3.right*w*.5f;
        var up=Vector3.up*h*.5f;
        points.Add(center-right-up);points.Add(center+right-up);
        points.Add(center+right+up);points.Add(center-right+up);
        float u=landscape?.51f:.01f;
        float v=landscape?.012f:.512f;
        uv.Add(new Vector2(u,v));uv.Add(new Vector2(u+.478f,v));
        uv.Add(new Vector2(u+.478f,v+.474f));uv.Add(new Vector2(u,v+.474f));
        foreach(int n in new[]{0,1,2,0,2,3})scenery.Add(first+n);
    }
    int accent, dark, pale;
    const int Cream=0xfff0d4, Oak=0xbe7544, Walnut=0x703e31, Brass=0xecac51, White=0xfff9e9, Navy=0x344459;

    public static void Daylight(Light sun, Camera cam)
    {
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.745f,.79f,.89f);
        RenderSettings.ambientEquatorColor=new Color(.68f,.635f,.59f);
        RenderSettings.ambientGroundColor=new Color(.58f,.44f,.36f);
        RenderSettings.ambientIntensity=1;
        if (sun)
        {
            sun.transform.rotation=Quaternion.Euler(51,-34,0);
            sun.color=new Color(1,.91f,.77f);
            sun.intensity=1.04f;
            sun.shadows=LightShadows.Soft;
            sun.shadowStrength=.56f;
            sun.shadowBias=.045f;
            sun.shadowNormalBias=.23f;
        }
        if(cam && cam.TryGetComponent(out UniversalAdditionalCameraData data))
        {
            data.renderPostProcessing=true;
            data.stopNaN=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
        }
    }

    static Vector2 Swatch(int hex)
    {
        if(!surface)
        {
            slots.Clear();
            swatches=new Texture2D(64,64,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            surface=new Material(Resources.Load<Material>("Interiors/Maple")){name="Interior finishes",mainTexture=swatches};
            surface.SetTexture("_BaseMap",swatches);
            surface.SetFloat("_Smoothness",.19f);
        }
        if(!slots.TryGetValue(hex,out int i))
        {
            i=slots.Count;
            slots.Add(hex,i);
            swatches.SetPixel(i%64,i/64,new Color32((byte)(hex>>16),(byte)(hex>>8),(byte)hex,255));
        }
        return new Vector2((i%64+.5f)/64,(i/64+.5f)/64);
    }

    void Face(int c, Vector3 a,Vector3 b,Vector3 d,Vector3 e)
    {
        int p=points.Count;
        points.Add(a);points.Add(b);points.Add(d);points.Add(e);
        var tex=Swatch(c);
        for(int i=0;i<4;i++) uv.Add(tex);
        indices.Add(p);indices.Add(p+1);indices.Add(p+2);
        indices.Add(p);indices.Add(p+2);indices.Add(p+3);
    }

    void Box(int c,float x,float y,float z,float w,float h,float depth,float tilt=0,float yaw=0)
    {
        var pos=origin+basis*new Vector3(x,y,z);
        var q=basis*Quaternion.Euler(0,yaw,tilt);
        var a=q*Vector3.right*w*.5f; var b=q*Vector3.up*h*.5f;var d=q*Vector3.forward*depth*.5f;
        Side(c,pos+d,a,b);Side(c,pos-d,b,a);
        Side(c,pos+a,b,d);Side(c,pos-a,d,b);
        Side(c,pos+b,d,a);Side(c,pos-b,a,d);
    }
    void Side(int c,Vector3 pos,Vector3 a,Vector3 b) => Face(c,pos-a-b,pos+a-b,pos+a+b,pos-a+b);

    void Round(int c,float x,float y,float z,float r,float h,float top,int count=16,bool vertical=false)
    {
        var pos=origin+basis*new Vector3(x,y,z);
        var q=vertical?basis*Quaternion.Euler(90,0,0):basis;
        var up=q*Vector3.up*h*.5f;
        Vector3 prev=q*Vector3.right;
        for(int i=1;i<=count;i++)
        {
            var next=q*Quaternion.Euler(0,360f*i/count,0)*Vector3.right;
            Face(c,pos-up+prev*r,pos-up+next*r,pos+up+next*top,pos+up+prev*top);
            Face(c,pos+up,pos+up+prev*top,pos+up+next*top,pos+up);
            Face(c,pos-up,pos-up+next*r,pos-up+prev*r,pos-up);
            prev=next;
        }
    }

    void Frame(float x,float y,float z,float w,float h,int c,float t=.04f)
    {
        for(int i=-1;i<=1;i+=2)
        {
            Box(c,x+i*w/2,y,z,t,h,.038f);
            Box(c,x,y+i*h/2,z,w+t,t,.038f);
        }
    }
    void Painting(float x,float y,float w)
    {
        float h=w*.74f;
        Box(Walnut,x,y,.044f,w+.1f,h+.1f,.069f);
        Frame(x,y,.079f,w+.05f,h+.05f,Brass);
        Box(White,x,y,.085f,w,h,.02f);
        Picture(x,y,.105f,w*.89f,h*.87f,false);
    }

    void Window(float x)
    {
        Picture(x,1.71f,.065f,2.598f,1.902f,true);
        Frame(x,1.71f,.119f,2.61f,1.92f,White,.115f);
        Box(White,x,1.71f,.117f,.075f,1.91f,.066f);
        Box(White,x,2.05f,.117f,2.61f,.063f,.066f);
        Box(Oak,x,.744f,.174f,2.98f,.109f,.37f);
        Box(Brass,x,2.805f,.224f,3.54f,.05f,.057f);
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<9;j++)
                Round(j%3==1?dark:accent,x+s*(1.115f+.067f*j),1.7f,.23f+.017f*(j%3),.078f,2.14f,.061f,12);
            Box(Brass,x+s*1.355f,1.318f,.313f,.568f,.07f,.064f);
        }
        LightAt("Window bounce",new Vector3(x,1.93f,1.38f),new Color(.81f,.925f,1),.935f,5.6f);
    }

    void LightAt(string label,Vector3 local,Color color,float power,float range)
    {
        var go=new GameObject(label);
        go.transform.SetParent(transform,false);
        go.transform.localPosition=Vector3.Scale(origin+basis*local,new Vector3(footprint,1,footprint));
        var l=go.AddComponent<Light>();
        l.type=LightType.Point;l.range=range*footprint;l.intensity=power*.79f;l.color=color;l.shadows=LightShadows.None;
    }

    void Floor(float half,RoomType type)
    {
        bool tile=type==RoomType.Bathroom||type==RoomType.Kitchen;
        int[] wood={0xc68b59,0xcd9262,0xcf9669,0xd89e6c,0xd09661,0xc78a57};
        int n=Mathf.RoundToInt(half*2/(tile?.58f:.27f));
        float step=half*2/n;
        for(int j=0;j<n;j++)
        {
            float x=-half;
            for(int i=0;x<half-.001f;i++)
            {
                float length=Mathf.Min(half-x,tile?step:i==0?.63f+j%3*.68f:2.17f);
                int c=tile?((i+j)%2==0?0xf2e1be:type==RoomType.Kitchen?0xd1c8ad:0x89bcbc):wood[(i*7+j*19+j*i*3)%6];
                var center=new Vector3(x+length/2,.002f,-half+(j+.5f)*step);
                Side(c,center,Vector3.forward*(step-.008f)*.5f,Vector3.right*(length-.009f)*.5f);
                if(!tile && length>.6f)
                {
                    for(int t=0;t<3;t++)
                        Side(wood[(i+j+t)%6],center+new Vector3((t-1)*.14f,.001f,.067f*(t-1)),Vector3.forward*.003f,Vector3.right*(length*.21f));
                }
                x+=length;
            }
        }
    }

    void Rug(float w,float d)
    {
        Box(dark,0,.006f,0,w,.005f,d);
        Box(Cream,0,.01f,0,w-.12f,.004f,d-.12f);
        Box(accent,0,.014f,0,w-.189f,.004f,d-.189f);
        for(int i=-2;i<=2;i++)
        for(int s=-1;s<=1;s+=2)
        for(int t=-1;t<=1;t+=2)
            Box(i%2==0?Cream:dark,i*.58f+s*.124f,.018f,t*.238f,.033f,.003f,.54f,0,-s*t*27);
    }

    void Plant(float x,float z,float scale)
    {
        Round(0xc76847,x,.225f*scale,z,.18f*scale,.45f*scale,.265f*scale);
        Round(0xf1ac78,x,.43f*scale,z,.28f*scale,.077f*scale,.28f*scale);
        Round(Walnut,x,.474f*scale,z,.241f*scale,.017f,.241f*scale);
        for(int i=0;i<11;i++)
        {
            var dir=Quaternion.Euler(0,i*137f,0)*Vector3.right;
            var basePt=origin+basis*new Vector3(x,.434f*scale,z);
            var end=basePt+basis*(dir*(.22f+.13f*(i%3))+Vector3.up*(.51f+.19f*(i%4)))*scale;
            var mid=Vector3.Lerp(basePt,end,.64f)+Vector3.up*.105f*scale;
            var side=basis*Vector3.Cross(dir,Vector3.up)*.125f*scale;
            int c=i%3==0?0x91bc59:i%3==1?0x397958:0x5e9f61;
            Face(c,basePt,mid-side,end,mid+side);Face(c,basePt,mid+side,end,mid-side);
        }
    }
    void Library(float x)
    {
        Box(Walnut,x,1.115f,.221f,1.53f,2.23f,.37f);
        for(int s=-1;s<=1;s+=2)Box(Oak,x+s*.721f,1.12f,.407f,.1f,2.24f,.14f);
        int[] covers={accent,0xc55542,Brass,0x638993,0xe2caaa,0x395969};
        for(int j=0;j<5;j++)
        {
            float y=.1f+j*.431f;
            Box(Oak,x,y,.423f,1.04f,.06f,.16f);
            for(int i=0;i<9;i++)
            {
                float h=.19f+.043f*((i*7+j)%5);
                float px=x-.57f+i*.141f;
                Box(covers[(i*5+j*3)%6],px,y+.03f+h*.5f,.426f,.124f,h,.119f);
                Box(Cream,px,y+.099f,.488f,.105f,.021f,.01f);
            }
        }
        Box(Oak,x,2.239f,.256f,1.64f,.072f,.53f);
    }

    readonly List<(int start,int end,int part)> sections=new List<(int,int,int)>();
    int mark;
    void BeginFinish(){mark=uv.Count;}
    void EndFinish(int part){sections.Add((mark,uv.Count,part));}
    static readonly int[,] palette={
        {0xffedce,0xa2cdb3,0x94c7de,0xf2af91,0xc9b1da,0xe6cc86},
        {0x915537,0x336f63,0x355772,0x9b4737,0x624c75,0xa37831},
        {0xc48b55,0x996139,0xe1c096,0x99513b,0x695046,0xb9a99a}};
    Vector2[] original;
    static readonly int[] sceneColors={0xffedca,0xf4dfdc,0xdaf2ee,0xffe7bd,0xffe6bf,0xf2e1be,
        0x387c73,0x665886,0x397582,0x9d5038,0x385f68,0x89bcbc,
        0x62aa99,0x9981ad,0x77bbc0,0xdd8b58,0x73a7a0,0xc68b59};
    static int Pigment(int type,int variant){
        if(variant==36)return 0xfff5de;
        if(variant>=18)return sceneColors[variant-18];
        if(variant<6)return palette[type,variant];
        var hue=Color.HSVToRGB((variant-6)/12f,type==0?.32f:type==1?.55f:.26f,type==0?.97f:type==1?.61f:.71f);
        Color32 c=hue;
        return (c.r<<16)|(c.g<<8)|c.b;
    }
    public static Color32 FinishColor(int type,int variant){
        int c=Pigment(type,variant);
        return new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
    }
    public void Refinish(int part,int variant){
        if(!geometry)return;
        int c=Pigment(part/4,variant);
        if(original==null)original=geometry.uv;
        geometry.GetUVs(0,uv);
        foreach(var section in sections){
            if(section.part!=part)continue;
            for(int i=section.start;i<section.end;i+=4){
                int tone=part==8 && variant<18?((i/4*13)%7-3)*0x030303:0;
                var color=Swatch(c+tone);
                for(int j=i;j<i+4;j++)uv[j]=variant==36?original[j]:color;
            }
        }
        geometry.SetUVs(0,uv);uv.Clear();swatches.Apply(false,false);
    }
    readonly List<Mesh> wearMeshes=new List<Mesh>();
    public GameObject Damage(int part,int seed){
        var random=new System.Random(seed);
        float Rand()=> (float)random.NextDouble();
        bool floor=part==8,panel=part>=4&&!floor;
        var node=new GameObject("Износ "+part,typeof(MeshFilter),typeof(MeshRenderer));
        node.transform.SetParent(transform,false);
        node.transform.localRotation=floor?Quaternion.Euler(90,0,0):Quaternion.Euler(0,90*(part%4),0);
        var verts=new List<Vector3>();var tris=new List<int>();var tex=new List<Vector2>();
        void Patch(float x,float y,float width,float size,float depth,int color,int count){
            int first=verts.Count;Vector2 tint=Swatch(color);
            float z=floor?-.005f-depth:-edge*footprint+(panel?.027f:.009f)+depth;
            verts.Add(new Vector3(x,y,z));tex.Add(tint);
            for(int j=0;j<count;j++){
                float angle=j*2*Mathf.PI/count;
                float k=.6f+.4f*Rand();
                verts.Add(new Vector3(x+Mathf.Cos(angle)*width*k,y+Mathf.Sin(angle)*size*k,z));tex.Add(tint);
                // One front face per triangle. The floor pivot maps local -Z to world up.
                int current=first+1+j,next=first+1+(j+1)%count;
                tris.Add(first);
                tris.Add(floor?next:current);
                tris.Add(floor?current:next);
            }
        }
        for(int i=0;i<(floor?14:6);i++){
            float x=(i%2==0?1:-1)*(1.39f+Rand()*Mathf.Max(.1f,edge*footprint-2));
            float y=floor?(Rand()-.5f)*edge*footprint*1.58f:panel?.32f+Rand()*.34f:1.36f+Rand()*.91f;
            float w=.15f+Rand()*.31f,h=floor?.025f:panel?.09f:.14f+.18f*Rand();
            float d=i*.00032f;
            Patch(x,y,w,h,d,0xe4c79e,24);
            Patch(x,y,w*.87f,h*.81f,d+.00015f,floor?0x774733:panel?0x895737:0xa68670,29);
            for(int j=0;j<9;j++)Patch(x+(Rand()-.5f)*w*2,y+(Rand()-.5f)*h*2,.012f+Rand()*.044f,.014f,d+.00024f,0x735546,6);
        }
        var mesh=new Mesh{name="Сколы и потёртости"};
        mesh.SetVertices(verts);mesh.SetUVs(0,tex);mesh.SetTriangles(tris,0);
        var normals=new Vector3[verts.Count];
        System.Array.Fill(normals,floor?Vector3.back:Vector3.forward);
        mesh.normals=normals;
        mesh.RecalculateBounds();
        node.GetComponent<MeshFilter>().sharedMesh=mesh;
        node.GetComponent<MeshRenderer>().sharedMaterial=surface;
        node.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        swatches.Apply(false,false);wearMeshes.Add(mesh);return node;
    }

    public Vector3 WorkPoint(Vector3 pos,Vector3 normal,float y){
        Vector3 rel=Vector3.ProjectOnPlane(pos-transform.position,Vector3.up);
        return transform.position+Vector3.ProjectOnPlane(rel,normal)-normal*(edge*footprint-.026f)+Vector3.up*y;
    }
    public int SurfaceAt(Vector3 world,int tool){
        Vector3 v=transform.InverseTransformPoint(world);
        float limit=edge*footprint;
        if(Mathf.Max(Mathf.Abs(v.x),Mathf.Abs(v.z))>limit+.12f || Mathf.Abs(v.y)>2.6f)return -1;
        if(tool==7)return 8;
        if(Mathf.Max(Mathf.Abs(v.x),Mathf.Abs(v.z))<limit-1.03f)return -1;
        return (tool-5)*4+(Mathf.Abs(v.z)>=Mathf.Abs(v.x)?(v.z<0?0:2):(v.x<0?1:3));
    }

    void Wall(int index,bool door,float width,RoomType type,int relative)
    {
        basis=Quaternion.Euler(0,index*90,0);
        origin=basis*new Vector3(0,0,-edge);
        float gap=door?width*.5f:0;
        float len=edge-gap;
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*(edge+gap)/2;
            BeginFinish();Box(pale,x,height/2,.002f,len,height,.008f);EndFinish(index);
            BeginFinish();Box(dark,x,.43f,.014f,len,.86f,.017f);EndFinish(4+index);
            Box(Cream,x,.089f,.037f,len,.178f,.073f);
            Box(Cream,x,.88f,.039f,len,.075f,.081f);
            int panels=Mathf.Max(1,Mathf.RoundToInt(len/.88f));
            for(int j=0;j<panels;j++)
                Frame(s*(gap+(j+.5f)*len/panels),.509f,.031f,len/panels-.13f,.514f,accent,.022f);
        }
        Box(White,0,height-.081f,.056f,2*edge,.162f,.119f);
        Box(Cream,0,height-.18f,.032f,2*edge,.051f,.083f);
        if(door)
        {
            float top=Mathf.Min(2.42f,height-.2f);
            BeginFinish();Box(pale,0,(height+top)/2,-.079f,width,height-top,.17f);EndFinish(index);
            for(int s=-1;s<=1;s+=2)
            {
                Box(White,s*(gap+.066f),top*.5f,.057f,.137f,top,.114f);
                Box(Oak,s*(gap+.01f),top*.5f,-.09f,.021f,top,.197f);
                Box(Cream,s*(gap+.066f),.124f,.064f,.187f,.248f,.138f);
            }
            Box(White,0,top,.064f,width+.367f,.154f,.126f);
            Box(Brass,0,top+.094f,.075f,width+.424f,.036f,.138f);
        }
        else Window(0);
        bool tall=type==RoomType.Bedroom&&relative==1 || type==RoomType.Kitchen&&relative==0 ||
            type==RoomType.Bathroom&&relative==2 || type==RoomType.Entrance&&relative==0 || type==RoomType.Hallway&&relative==0;
        if(!tall && (relative==0 || relative==2)) Painting(-edge*.57f,1.94f,1.48f);
        if(type==RoomType.Kitchen && relative==0)
        {
            for(int i=0;i<9;i++)
            for(int j=0;j<4;j++)
                Box((i+j)%2==0?0xe4ebd5:0xf6f1da,-edge+1.065f+i*.246f,1.014f+j*.171f,.048f,.24f,.164f,.046f);
            for(int i=0;i<2;i++)
            {
                float cx=-edge+2.336f+i*.616f;
                Box(dark,cx,2.012f,.234f,.616f,.901f,.408f);
                Box(accent,cx,2.012f,.459f,.584f,.857f,.058f);
                Frame(cx,2.012f,.496f,.483f,.746f,0x9dcab2,.026f);
                Box(Brass,cx+(i==0?.19f:-.19f),1.834f,.538f,.031f,.171f,.049f);
            }
            Box(Navy,-edge+1.479f,2.168f,.27f,.521f,.62f,.436f);
            Box(0x8298a1,-edge+1.479f,1.824f,.31f,.95f,.169f,.594f);
            Box(White,-edge+1.479f,1.734f,.333f,.83f,.033f,.38f);
        }
        if(relative==3)
        {

            Plant(-edge+2.68f,.59f,1.12f);
        }
        if(relative==3)
        {
            float cx=edge*.57f;
            Round(Walnut,cx,1.99f,.06f,.425f,.087f,.425f,36,true);
            Round(Brass,cx,1.99f,.117f,.406f,.041f,.406f,36,true);
            Round(Cream,cx,1.99f,.144f,.369f,.022f,.369f,36,true);
            for(int j=0;j<12;j++){
                float angle=j*Mathf.PI/6;
                Box(Walnut,cx+Mathf.Sin(angle)*.312f,1.99f+Mathf.Cos(angle)*.312f,.168f,.021f,.052f,.012f,-j*30);
            }
            Box(Navy,cx+.091f,2.058f,.183f,.034f,.252f,.02f,-54);
            Box(Navy,cx-.066f,2.04f,.19f,.038f,.179f,.02f,53);
            Round(Brass,cx,1.99f,.203f,.041f,.021f,.041f,12,true);
            Box(Oak,edge*.57f,1.285f,.151f,1.48f,.079f,.294f);
            for(int j=0;j<3;j++)
                Round(j==0?accent:j==1?Brass:0xc8654e,edge*.57f-.47f+j*.21f,1.445f,.16f,.084f,.236f,.066f);
        }
    }

    public void Dress(RoomType type,float size,float thickness,int turn)
    {
        switch(type)
        {
            case RoomType.Kitchen: accent=0x62aa99;dark=0x387c73;pale=0xffedca;break;
            case RoomType.Bedroom: accent=0x9981ad;dark=0x665886;pale=0xf4dfdc;break;
            case RoomType.Bathroom: accent=0x77bbc0;dark=0x397582;pale=0xdaf2ee;break;
            case RoomType.LivingRoom: accent=0xdd8b58;dark=0x9d5038;pale=0xffe7bd;break;
            default: accent=0x73a7a0;dark=0x385f68;pale=0xffe6bf;break;
        }
        footprint=Mathf.Min(1,(size/2-thickness)/4.8f);
        edge=(size/2-thickness)/footprint;
        height=transform.Find("Ceiling").localPosition.y-transform.Find("Ceiling").localScale.y/2;
        foreach(Transform child in transform)
        {
            if(child.name!="Floor" && child.name!="Ceiling" && !child.name.StartsWith("Wall_"))continue;
            var rend=child.GetComponent<Renderer>();
            rend.shadowCastingMode=ShadowCastingMode.Off;
            var properties=new MaterialPropertyBlock();
            properties.SetColor("_BaseColor",child.name=="Floor"?new Color(.57f,.417f,.28f):new Color(1,.96f,.89f));
            rend.SetPropertyBlock(properties);
        }
        BeginFinish();Floor(size*.5f/footprint,type);EndFinish(8);
        if(type!=RoomType.Kitchen)Rug(3.48f,type==RoomType.Bathroom?1.59f:2.24f);
        string[] sides={"South","West","North","East"};
        for(int i=0;i<4;i++)
        {
            var seg=transform.Find("Wall_"+sides[i]+"_A");
            float width=seg?size-2*(i%2==0?seg.localScale.x:seg.localScale.z):0;
            Wall(i,seg!=null,width/footprint,type,(i-turn+4)%4);
        }
        basis=Quaternion.Euler(0,turn*90,0);
        origin=basis*new Vector3(-edge+1.85f,0,-edge+1.67f);
        if(type==RoomType.LivingRoom || type==RoomType.Bedroom)
        {
            int fabric=type==RoomType.LivingRoom?0x2e7775:0xb87759;
            Box(fabric,0,.005f,0,3.32f,.004f,2.97f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(Cream,1.55f*s,.008f,0,.04f,.002f,2.8f);
                Box(Cream,0,.008f,s*1.38f,3.14f,.002f,.04f);
                for(int j=-7;j<=7;j++)Box(Cream,j*.208f,.009f,s*1.266f,.084f,.002f,.084f,0,45);
            }
        }
        if(type==RoomType.Bedroom || type==RoomType.Kitchen)
            Plant(1.23f,.29f,.81f);
        basis=Quaternion.identity;origin=Vector3.zero;
        Round(Walnut,0,height-.039f,0,.23f,.078f,.224f);
        Round(Brass,0,height-.168f,0,.022f,.264f,.022f);
        Round(Brass,0,height-.328f,0,.602f,.18f,.46f,24);
        Round(White,0,height-.424f,0,.562f,.024f,.562f,24);
        LightAt("Pendant",new Vector3(0,height-.57f,0),new Color(1,.832f,.596f),2.5f,6.4f);
        var shelving=new GameObject("Bookcase");
        shelving.transform.SetParent(transform,false);
        var rot=Quaternion.Euler(0,(turn+3)*90,0);
        shelving.transform.localPosition=rot*new Vector3(-edge+1.26f,1.13f,-edge+.26f);
        shelving.transform.localPosition=Vector3.Scale(shelving.transform.localPosition,new Vector3(footprint,1,footprint));
        shelving.transform.localScale=new Vector3(footprint,1,footprint);
        shelving.transform.localRotation=rot;
        int start=points.Count,first=indices.Count;
        var oldBasis=basis;var oldOrigin=origin;
        basis=Quaternion.identity;origin=new Vector3(0,-1.13f,-.26f);
        Library(0);
        basis=oldBasis;origin=oldOrigin;
        shelfMesh=new Mesh{name="Freestanding bookshelf"};
        shelfMesh.SetVertices(points.GetRange(start,points.Count-start));
        shelfMesh.SetUVs(0,uv.GetRange(start,uv.Count-start));
        shelfMesh.SetTriangles(indices.GetRange(first,indices.Count-first).ConvertAll(i=>i-start),0);
        shelfMesh.RecalculateNormals();shelfMesh.RecalculateBounds();
        shelving.AddComponent<MeshFilter>().sharedMesh=shelfMesh;
        shelving.AddComponent<MeshRenderer>().sharedMaterial=surface;
        points.RemoveRange(start,points.Count-start);uv.RemoveRange(start,uv.Count-start);
        indices.RemoveRange(first,indices.Count-first);
        shelving.AddComponent<BoxCollider>().size=new Vector3(1.56f,2.26f,.51f);
        geometry=new Mesh {name="Fitted interior",indexFormat=IndexFormat.UInt32};
        geometry.SetVertices(points);geometry.SetUVs(0,uv);geometry.subMeshCount=2;geometry.SetTriangles(indices,0);geometry.SetTriangles(scenery,1);
        geometry.RecalculateNormals();geometry.RecalculateBounds();
        swatches.Apply(false,false);
        var visual=new GameObject("Finish",typeof(MeshFilter),typeof(MeshRenderer));
        visual.transform.SetParent(transform,false);
        visual.GetComponent<MeshFilter>().sharedMesh=geometry;
        var renderer=visual.GetComponent<MeshRenderer>();
        visual.transform.localScale=new Vector3(footprint,1,footprint);
        renderer.sharedMaterials=new[]{surface,vista};
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        scenery.Clear();points.Clear();uv.Clear();indices.Clear();
        points.TrimExcess();uv.TrimExcess();indices.TrimExcess();
    }

    void OnDestroy()
    {
        foreach(var m in wearMeshes)if(m)Destroy(m);
        if(shelfMesh){if(Application.isPlaying)Destroy(shelfMesh);else DestroyImmediate(shelfMesh);}
        if(!geometry)return;
        if(Application.isPlaying) Destroy(geometry);
        else DestroyImmediate(geometry);
    }
}

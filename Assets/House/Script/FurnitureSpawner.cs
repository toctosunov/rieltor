using System.Collections.Generic;
using UnityEngine;

// The FBX is a catalogue, not a prefab to spawn as a whole. Reuse its meshes
// and one palette material across the rooms in a house.
public static class FurnitureSpawner
{
    const string Library = "Interiors/Interiors";
    static readonly Dictionary<string, MeshFilter> models = new Dictionary<string, MeshFilter>();
    static Material palette;
    static GameObject library;

    public static Vector3 Fit(Transform visual,string key,float scale,bool preview){
        Load();
        var src=models[key+"_0"];
        var mesh=src.sharedMesh;
        var basis=library.transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
        var stretch=new Vector3(scale,Mathf.Lerp(1,scale,.47f),scale);
        visual.parent.localScale=stretch;
        visual.localRotation=basis.rotation;
        visual.localScale=basis.lossyScale;
        visual.localPosition=-basis.MultiplyVector(mesh.bounds.center);
        visual.GetComponent<MeshFilter>().sharedMesh=mesh;
        if(!preview)visual.GetComponent<MeshRenderer>().sharedMaterial=palette;
        return Vector3.Scale(stretch,Project(basis,mesh.bounds.size));
    }
    public static Mesh Replacement(Rigidbody item){
        var visual=item.transform.Find("Proportions/Visual");
        if(!visual || !item.name.StartsWith("Furniture_"))return null;
        if(!models.TryGetValue(item.name.Substring(10)+"_0",out var clean))return null;
        return visual.GetComponent<MeshFilter>().sharedMesh==clean.sharedMesh?null:clean.sharedMesh;
    }
    static void Load()
    {
        if (library && palette) return;
        library = Resources.Load<GameObject>(Library);
        palette = Resources.Load<Material>("Interiors/Maple");
        if (!library || !palette) throw new System.InvalidOperationException("Missing Interiors catalogue or Maple material");
        palette=new Material(palette);
        var map=new Texture2D(16,128,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        int[] shades={0x392d36,0x714238,0xa86140,0xd59054,0xf2bb75,0xf3e2bf,0xfff3d9,0x28444c,0x357275,0x59aba0,0x92cebb,0xc15a42,0xe78954,0xffc75a,0x303146,0x566078,0x869eb2,0xbbd9db,0xf2fbf7,0x81709d,0xb09ac1,0xe3b8a1,0x151c2b,0x434050,0x9d784c,0xc6bfaa,0x6d625e,0x373138,0x8a4434,0xc9dbd0,0xb14d32,0x698152,0x362c2f,0x633f34,0x8f5a3f,0xb68152,0xd0a56f,0xd6c7ab,0xe1d6c0,0x2b3e41,0x396463,0x5a9489,0x89b3a2,0xa35541,0xc37d53,0xd9ae5c,0x302f3b,0x525866,0x7d8d98,0xabbfbd,0xd9ddd7,0x766886,0x9e8ca6,0xc6a591,0x191c24,0x403c45,0x896c48,0xb0a997,0x635953,0x352f31,0x764133,0xb6c1b6,0x954a33,0x61704b,0x342b29,0x553c31,0x77533e,0x977351,0xae906a,0xb9ad97,0xc4baa8,0x2f3836,0x3e5652,0x5c7d72,0x81998a,0x855140,0xa07152,0xb4965e,0x312e31,0x4f5055,0x757c7f,0x9ca5a0,0xc0c0b8,0x6c606f,0x8d7f8b,0xa99281,0x1e1d1e,0x3e393a,0x756045,0x9b9484,0x5a5149,0x342d2a,0x633f32,0xa3a79c,0x794735,0x596045};
        for(int i=0;i<shades.Length;i++){
            int c=shades[i];
            for(int y=0;y<20;y++)map.SetPixel(i%16,127-i/16*20-y,new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255));
        }
        map.Apply();
        palette.SetTexture("_BaseMap",map);
        models.Clear();
        foreach (var f in library.GetComponentsInChildren<MeshFilter>(true))
            models.Add(f.name, f);
    }

    // Metres from the corner, facing into the room. Zero mass = fixed fixture.
    readonly struct Piece
    {
        public readonly string name;
        public readonly float u, v, yaw, mass, height;
        public readonly int corner;
        public Piece(string name, int corner, float u, float v, float mass, float yaw=0, float height=0)
        {
            this.name=name; this.corner=corner; this.u=u; this.v=v;
            this.mass=mass; this.yaw=yaw; this.height=height;
        }
    }

    static readonly Piece[] Living = {
        new Piece("Sofa",0,1.74f,.59f,28),
        new Piece("CoffeeTable",0,1.74f,1.98f,11),
        new Piece("Lamp",0,.46f,2.35f,5),
        new Piece("Armchair",1,1.14f,1.06f,16,30),
        new Piece("Armchair",1,2.69f,.88f,16,-18),
        new Piece("TV",2,1.9f,.39f,19)
    };
    static readonly Piece[] Kitchen = {
        new Piece("Fridge",0,.55f,.54f,30),
        new Piece("Stove",0,1.49f,.52f,25),
        new Piece("Cupboard",0,2.66f,.52f,20),
        new Piece("KitchenSink",1,1.4f,.52f,0),
        new Piece("Table",2,1.71f,1.58f,18),
        new Piece("Chair",2,1.71f,.61f,6),
        new Piece("Chair",2,1.71f,2.6f,6,180)
    };
    static readonly Piece[] Bedroom = {
        new Piece("Bed",0,1.11f,1.2f,30),
        new Piece("Nightstand",0,2.46f,.45f,8),
        new Piece("Wardrobe",1,1.48f,.49f,30),
        new Piece("Armchair",2,2.72f,2.28f,16,-23),
        new Piece("Lamp",2,.55f,1.82f,5),
        new Piece("Dresser",2,1.6f,.43f,18)
    };
    static readonly Piece[] Bath = {
        new Piece("Bathtub",0,1.23f,.61f,0),
        new Piece("Toilet",1,1.08f,.55f,0),
        new Piece("ShoeRack",1,2.51f,.395f,10),
        new Piece("Vanity",2,1.58f,.42f,0),
        new Piece("Mirror",2,1.58f,.076f,0,0,1.26f)
    };
    static readonly Piece[] Hall = {
        new Piece("ShoeRack",0,1.09f,.34f,10),
        new Piece("CoatRack",0,2.27f,.44f,7),
        new Piece("Dresser",1,1.65f,.42f,18),
        new Piece("Armchair",2,1.17f,1.07f,16,21),
        new Piece("CoffeeTable",2,2.57f,1.56f,11),
        new Piece("Lamp",2,2.38f,.46f,5),
        new Piece("Rug",0,1.3f,1.35f,0)
    };

    public static List<Rigidbody> Populate(List<RoomAssembler.RoomInstance> rooms, float cellSize,
        float wallThickness, System.Random rng, int dirtLevel, float doorWidth)
    {
        Load();
        if (Application.isPlaying)
        {
            var sun=RenderSettings.sun;
            if (!sun)
                foreach(var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if(l.type==LightType.Directional) {sun=l;break;}
            InteriorStyle.Daylight(sun,Camera.main);
        }
        var result = new List<Rigidbody>();
        float inside = cellSize * .5f - wallThickness - .05f;
        float factor = Mathf.Min(1f,(inside+.05f)/4.8f);
        float lane = Mathf.Max(.90f,doorWidth * .5f + .11f);
        var stretch=new Vector3(factor,Mathf.Lerp(1f,factor,.47f),factor);
        int wear = dirtLevel < 25 ? 0 : dirtLevel < 55 ? 1 : 2;
        foreach (var room in rooms)
        {
            Piece[] plan;
            switch (room.type)
            {
                case RoomType.LivingRoom: plan=Living; break;
                case RoomType.Kitchen: plan=Kitchen; break;
                case RoomType.Bedroom: plan=Bedroom; break;
                case RoomType.Bathroom: plan=Bath; break;
                case RoomType.Hallway:
                case RoomType.Entrance: plan=Hall; break;
                default: continue;
            }

            var parent = room.gameObject.transform;
            int turn = rng.Next(4);
            var occupied = new List<Rect>();
            foreach (var p in plan)
            {
                var src = models[p.name + "_" + wear];
                var mesh = src.sharedMesh;
                var bounds = mesh.bounds;
                var relative = library.transform.worldToLocalMatrix * src.transform.localToWorldMatrix;
                Quaternion face = Quaternion.Euler(0, 90 * (p.corner + turn), 0);
                Vector3 pos = face * new Vector3(p.u*factor - inside, p.height*stretch.y, p.v*factor - inside);
                Quaternion rotation = face * Quaternion.Euler(0, p.yaw, 0);
                var size = Vector3.Scale(stretch,Project(relative, bounds.size));
                var extent = Project(Matrix4x4.Rotate(rotation), size) * .5f;
                if (Mathf.Abs(pos.x) - extent.x < lane || Mathf.Abs(pos.z) - extent.z < lane ||
                    Mathf.Abs(pos.x) + extent.x > inside || Mathf.Abs(pos.z) + extent.z > inside) continue;

                var rect = new Rect(pos.x - extent.x, pos.z - extent.z, 2*extent.x, 2*extent.z);
                if (p.height == 0)
                {
                    if (occupied.Exists(r => r.Overlaps(rect))) continue;
                    occupied.Add(rect);
                }
                var root = new GameObject("Furniture_" + p.name);
                root.transform.SetParent(parent,false);
                root.transform.localRotation = rotation;
                root.transform.localPosition = pos + Vector3.up * (size.y * .5f + .006f);
                var visual = new GameObject("Visual",typeof(MeshFilter),typeof(MeshRenderer));
                var sizing=new GameObject("Proportions").transform;
                sizing.SetParent(root.transform,false);
                sizing.localScale=stretch;
                visual.transform.SetParent(sizing,false);
                visual.transform.localScale = relative.lossyScale;
                visual.transform.localRotation = relative.rotation;
                visual.transform.localPosition = -relative.MultiplyVector(bounds.center);
                visual.GetComponent<MeshFilter>().sharedMesh = mesh;
                visual.GetComponent<MeshRenderer>().sharedMaterial = palette;
                if (p.name == "Rug") continue;
                root.AddComponent<BoxCollider>().size = size;

                var body = root.AddComponent<Rigidbody>();
                body.mass = p.mass>0?p.mass:p.name=="Mirror"?8:32;
                body.isKinematic=true;
                body.linearDamping = 1.5f;
                body.angularDamping = 4;
                body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
                result.Add(body);
            }
            var cornerRotation=Quaternion.Euler(0,(turn+3)*90,0);
            var shelf=cornerRotation*new Vector3(1.21f*factor-inside,0,.21f*factor-inside);
            var shelfHalf=Project(Matrix4x4.Rotate(cornerRotation),new Vector3(.82f,0,.31f)*factor);
            occupied.Add(new Rect(shelf.x-shelfHalf.x,shelf.z-shelfHalf.z,shelfHalf.x*2,shelfHalf.z*2));
            KeepDirtAccessible(parent,occupied,lane);
            if(parent.Find("Ceiling"))
            {
                room.gameObject.AddComponent<InteriorStyle>().Dress(room.type,cellSize,wallThickness,turn);
                var shelfBody=parent.Find("Bookcase").gameObject.AddComponent<Rigidbody>();
                shelfBody.mass=36;shelfBody.isKinematic=true;result.Add(shelfBody);
            }
        }
        return result;
    }

    static Vector3 Project(Matrix4x4 m,Vector3 size)
    {
        Vector3 result = Vector3.zero;
        for (int i=0;i<3;i++)
            for (int j=0;j<3;j++) result[i] += Mathf.Abs(m[i,j]) * size[j];
        return result;
    }

    // Do not reroll the dirt RNG: save files refer to the original spot indices.
    static void KeepDirtAccessible(Transform room,List<Rect> occupied,float lane)
    {
        foreach (var spot in room.GetComponentsInChildren<DirtSpot>())
        {
            var p = spot.transform.localPosition;
            float pad = Mathf.Max(.4f,spot.transform.localScale.x*.5f+.08f);
            var area = new Rect(p.x-pad,p.z-pad,2*pad,2*pad);
            if (!occupied.Exists(r=>r.Overlaps(area))) continue;
            if (Mathf.Abs(p.x) < Mathf.Abs(p.z)) p.x = Mathf.Sign(p.x)*(lane-pad);
            else p.z = Mathf.Sign(p.z)*(lane-pad);
            spot.transform.localPosition = p;
        }
    }
}

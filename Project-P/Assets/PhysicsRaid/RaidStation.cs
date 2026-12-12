using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// Static architecture is batched by finish. Only structural pieces contribute collision.
public sealed class RaidStation
{
    public const float Storey = 3.8f;
    public static readonly Vector3 Insertion = new(-.65f, .06f, -18.5f);
    public static readonly Vector3 Extraction = new(0, 0, -13);
    /// One collision box in station space. Blueprint() lists them without building anything.
    public struct Solid { public Vector3 center, size; public Quaternion rotation; }
    public readonly Vector3 objective;
    public readonly Vector3[] rooms;
    readonly Transform root;
    readonly TMP_FontAsset font;
    readonly bool consoles;
    readonly List<Solid> record;
    readonly Dictionary<Color, List<CombineInstance>> batches = new();
    readonly Mesh cube;
    static readonly Color Concrete = Ink("#aebcb1"), Blue = Ink("#325758"), Dark = Ink("#243c43"),
        Iron = Ink("#567071"), Orange = Ink("#e09550"), Cream = Ink("#e1dbbc"), Glass = Ink("#426c72"),
        Ground = Ink("#596c6c"), Light = Ink("#a7f0dc");
    static Color Ink(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

    public static int Bays(int roomCount) => (roomCount + 1) / 2;
    public static Vector3[] RoomCenters(int roomCount)
    {
        int bays = Bays(roomCount);
        var centers = new Vector3[roomCount];
        for (int i = 0; i < roomCount; i++) centers[i] = new Vector3(0, i < bays ? 0 : Storey, (i % bays)*10);
        return centers;
    }
    public static Vector3 DefaultObjective(int roomCount)
    {
        int upperBays = Mathf.Max(1, roomCount-Bays(roomCount));
        return new Vector3(-2.8f, Storey, (upperBays-1)*10+2.65f);
    }
    public static List<Solid> Blueprint(int roomCount, bool consoles = true)
    {
        var solids = new List<Solid>();
        new RaidStation(roomCount, consoles, solids);
        return solids;
    }

    public RaidStation(Transform parent, int roomCount, TMP_FontAsset font, bool consoles = true)
    {
        root = parent; this.font = font; this.consoles = consoles;
        var primitive = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube = primitive.GetComponent<MeshFilter>().sharedMesh;
        primitive.SetActive(false); Object.Destroy(primitive);
        rooms = RoomCenters(roomCount); objective = DefaultObjective(roomCount);
        Lay(roomCount);
        Flush();
    }

    RaidStation(int roomCount, bool consoles, List<Solid> record)
    {
        this.consoles = consoles; this.record = record;
        rooms = RoomCenters(roomCount); objective = DefaultObjective(roomCount);
        Lay(roomCount);
    }

    void Lay(int roomCount)
    {
        int bays = Bays(roomCount);
        for (int floor = 0; floor < 2; floor++)
            for (int bay = 0; bay < bays; bay++) Room(floor, bay, bays);
        Stairs(); Yard(bays);
    }

    void Box(float x,float y,float z,float w,float h,float d,Color color,bool solid=false,float angle=0)
    {
        var pos = new Vector3(x,y,z); var size = new Vector3(w,h,d);
        var rot = Quaternion.Euler(angle,0,0);
        if (record != null)
        {
            if (solid) record.Add(new Solid {center=pos,size=size,rotation=rot});
            return;
        }
        if (!batches.TryGetValue(color,out var batch)) batches.Add(color,batch=new List<CombineInstance>());
        batch.Add(new CombineInstance {mesh=cube,transform=Matrix4x4.TRS(pos,rot,size)});
        if (!solid) return;
        if (angle == 0)
        {
            var box=root.gameObject.AddComponent<BoxCollider>(); box.center=pos; box.size=size;
        }
        else
        {
            var obj=new GameObject("Stair ramp");obj.transform.SetParent(root,false);
            obj.transform.SetLocalPositionAndRotation(pos,rot);obj.AddComponent<BoxCollider>().size=size;
        }
    }

    void Room(int floor,int bay,int bays)
    {
        float y=floor*Storey,z=bay*10;
        Box(0,y-.12f,z,10,.24f,10,Concrete,true);
        if (floor==1)
        {
            Box(0,y+Storey-.1f,z,10.45f,.22f,10.15f,Dark,true);
            Box(-3,y+Storey+.28f,z,2.3f,.55f,2.7f,Iron);
            for(int i=0;i<6;i++) Box(-3,y+Storey+.57f,z-.98f+i*.39f,2.05f,.06f,.15f,Dark);
        }
        foreach (int side in new[]{-1,1})
        {
            float x=side*5;
            if(side<0 || bay>0)
            {
                Box(x,y+.54f,z,.25f,1.08f,10,Concrete,true);
                Box(x,y+3.12f,z,.28f,1.36f,10,Blue,true);
                foreach(int end in new[]{-1,1}) Box(x,y+1.77f,z+end*3.72f,.28f,1.4f,2.57f,Concrete,true);
                Box(x,y+2.46f,z,.46f,.12f,5.4f,Dark);
                Box(x,y+1.065f,z,.40f,.095f,5.4f,Orange);
                for(int i=-1;i<=1;i++) Box(x,y+1.78f,z+i*1.55f,.085f,1.35f,.065f,Iron);
            }
            else
            {
                // Two different landings connect this open side bay to the stairwell.
                Box(x,y+1.9f,z,.26f,3.8f,3.3f,Blue,true);
                if(floor==1)Box(x,y+.56f,z-3.27f,.18f,1.12f,3.25f,Blue,true);
                Sign("STAIR  /  02",new Vector3(x-.15f,y+2.0f,z),Quaternion.Euler(0,90,0),.25f,Cream);
            }
            Box(x,y+1.9f,z-4.86f,.46f,3.8f,.38f,Iron,true);
            Box(side*3.46f,y+1.77f,z-5,3.08f,3.54f,.27f,Concrete,true);
            Box(side*3.46f,y+.38f,z-5.15f,3.08f,.75f,.055f,Blue);
        }
        Box(0,y+3.48f,z-5,10.2f,.62f,.44f,Blue,true);
        if(floor==1 && bay==0) Box(0,y+1.50f,z-5,3.88f,3.05f,.26f,Concrete,true);
        if(bay==bays-1)
        {
            Box(0,y+1.90f,z+5,10,3.8f,.25f,Concrete,true);
            Box(0,y+.56f,z+4.85f,9.8f,1.12f,.035f,Blue);
            Box(0,y+1.14f,z+4.81f,9.8f,.042f,.045f,Orange);
            Box(2.94f,y+2.08f,z+4.80f,2.16f,1.14f,.095f,Dark);
            for(int i=0;i<7;i++) Box(2.94f,y+1.66f+i*.14f,z+4.73f,1.94f,.055f,.075f,Iron);
            Sign(floor==0?"01":"02",new Vector3(-3.8f,y+2.33f,z+4.84f),Quaternion.identity,.74f,Blue);
        }
        if(consoles)
        {
            float cx=bay%2==0?-2.4f:2.4f;
            Box(cx,y+.50f,z,1.65f,1,1.12f,Blue,true);
            Box(cx,y+1.02f,z,1.76f,.08f,1.18f,Iron);
            for(int j=-1;j<=1;j++)Box(cx+j*.49f,y+.50f,z-.57f,.07f,.88f,.035f,Iron);
        }
        Box(0,y+3.48f,z,.73f,.1f,2.5f,Dark);
        Box(0,y+3.417f,z,.45f,.034f,2.23f,Light);
        if(record==null)
        {
            var lamp=new GameObject("Bay lighting").AddComponent<Light>();
            lamp.transform.SetParent(root,false);lamp.transform.localPosition=new Vector3(0,y+3.26f,z);
            lamp.range=8;lamp.intensity=3.2f;lamp.color=new Color(.86f,1,.94f);
        }
        Sign($"L{floor+1}   /   BAY {bay+1:00}",new Vector3(-4.83f,y+2.91f,z),Quaternion.Euler(0,-90,0),.28f,Cream);
    }

    void Stairs()
    {
        const float start=-3.55f,end=3.55f,width=3.05f,x=6.73f;
        Box(6.72f,-.12f,0,3.62f,.24f,11.5f,Concrete,true);
        Box(6.72f,Storey-.12f,4.64f,3.62f,.24f,2.18f,Concrete,true);
        Box(6.72f,Storey*2-.09f,0,3.62f,.2f,11.55f,Blue,true);
        // The continuous walking surface meets both landings at the visible tread height.
        float run=end-start,angle=Mathf.Atan2(Storey,run)*Mathf.Rad2Deg;
        Box(x,Storey*.5f-.065f,0,width,.12f,Mathf.Sqrt(run*run+Storey*Storey),Dark,true,-angle);
        for(int i=0;i<22;i++)
        {
            float z=start+(i+.5f)*run/22, top=Storey*(i+.5f)/22;
            Box(x,top-.08f,z,width,.16f,run/22+.01f,Iron);
            Box(x,top+.003f,z-run/44+.037f,width,.018f,.075f,Orange);
        }
        foreach(int side in new[]{-1,1})
        {
            float sx=x+side*1.51f;
            Box(sx,Storey*.5f+.93f,0,.07f,.075f,8.07f,Orange,false,-angle);
            for(int i=0;i<=8;i++)
                Box(sx,Storey*i/8+.46f,start+run*i/8,.055f,.93f,.055f,Dark);
        }
        Box(8.54f,3.8f,0,.22f,7.6f,11.5f,Blue,true);
        foreach(int side in new[]{-1,1})
            Box(6.76f,3.8f,side*5.7f,3.65f,7.6f,.22f,Concrete,true);
        for(int j=-2;j<=2;j++)
            Box(8.68f,3.84f,j*2,.12f,7.68f,.18f,Iron);
        Sign("02",new Vector3(6.8f,5.48f,5.56f),Quaternion.identity,.81f,Blue);
        Sign("STAIRS",new Vector3(6.73f,2.49f,-5.57f),Quaternion.Euler(0,180,0),.31f,Blue);
    }

    /// Extra yard behind stations long enough to reach the original back fence (0 for 1-3 bays).
    public static float YardDepth(int bays) => Mathf.Max(0, bays*10-30.5f);

    void Yard(int bays)
    {
        float deep=YardDepth(bays);
        Box(0,-.25f,4+deep*.5f,84,.48f,85+deep,Ground,true);
        Box(0,-.012f,-11.4f,5.4f,.03f,12.7f,Iron);
        for(int s=-1;s<=1;s+=2)
        {
            Box(s*2.67f,.011f,-11.4f,.09f,.025f,12.7f,Cream);
            Box(s*1.91f,1.55f,-5.2f,.12f,3.08f,.14f,Orange);
            for(int j=0;j<4;j++)
                Box(s*2.38f,.012f,-10-j*1.34f,.39f,.023f,.15f,Orange);
        }
        Box(0,.014f,-14.9f,5.37f,.026f,.15f,Orange);
        Box(0,3.16f,-5.48f,4.42f,.20f,1.10f,Dark);
        Box(0,3.06f,-5.48f,3.77f,.038f,.23f,Light);
        Box(-1.3f,5.58f,-5.19f,6.51f,1.43f,.11f,Blue);
        Sign("TIDELINE",new Vector3(-1.3f,5.76f,-5.255f),Quaternion.identity,.67f,Cream);
        Sign("COASTAL MONITORING STATION",new Vector3(-1.3f,5.19f,-5.257f),Quaternion.identity,.162f,Light);
        Sign("02",new Vector3(3.25f,5.57f,-5.16f),Quaternion.identity,.98f,Blue);
        Facade(bays);
        for(int j=0;j<4;j++)
        {
            float x=(j%2==0?-1:1)*(10+j*1.7f),z=-7+j*5;
            Box(x,.88f,z,3.18f,1.76f,4.15f,j%2==0?Blue:Dark,true);
            Box(x,1.80f,z,3.30f,.12f,4.27f,Iron);
            for(int rib=0;rib<8;rib++)Box(x-1.34f+rib*.38f,.88f,z-2.09f,.08f,1.68f,.07f,Iron);
            Box(x,.95f,z-2.13f,1.38f,.49f,.03f,Cream);
            Sign($"TX   /   {12+j}",new Vector3(x,.96f,z-2.16f),Quaternion.identity,.21f,Dark);
        }
        for(int j=0;j<16;j++)
        {
            float x=-37+j*5, h=3+Mathf.Abs(Mathf.Sin(j*7.73f))*9;
            float z=35+deep+Mathf.Sin(j)*3;
            Box(x,h*.5f,z,4,h,4.5f,Dark);
            Box(x,h+.20f,z,4.3f,.40f,4.8f,Iron);
            for(float level=1.5f;level<h-1;level+=2)
                Box(x,level,z-2.27f,3.5f,.53f,.07f,Glass);
            if(j%3==0)Box(x+.9f,h+.77f,z,1.1f,1.14f,2.07f,Iron);
        }
        foreach(int s in new[]{-1,1})
        {
            Box(s*26,1.32f,2+deep*.5f,.45f,2.68f,63+deep,Blue,true);
            Box(0,1.32f,s<0?-29.5f:33.5f+deep,52,2.68f,.45f,Blue,true);
        }
    }

    void Facade(int bays)
    {
        float roof=Storey*2;
        void Model(string model, Vector3 position,float yaw,float scale)
        {
            if(record!=null)return;
            var art=RaidArt.Model(model,root).transform;
            art.localPosition=position;art.localRotation=Quaternion.Euler(0,yaw,0)*art.localRotation;art.localScale*=scale;
        }
        Model("RelayDish",new Vector3(1.65f,roof,-2.9f),-22,1);
        Model("SignalMast",new Vector3(6.75f,roof,1.4f),0,1.17f);
        Model("ServiceDrum",new Vector3(-4.37f,0,-6.04f),-12,1);
        Model("ServiceDrum",new Vector3(-5.35f,0,-5.94f),9,.94f);
        foreach(float x in new[]{-4.37f,-5.35f})
        {
            if(record!=null){record.Add(new Solid{center=new Vector3(x,.56f,-6f),size=new Vector3(.9f,1.1f,.9f),rotation=Quaternion.identity});continue;}
            var c=root.gameObject.AddComponent<CapsuleCollider>();
            c.center=new Vector3(x,.56f,-6f);c.height=1.10f;c.radius=.45f;
        }
        // Roof parapet, access rail, downpipe and the stairwell's external service panels.
        Box(.1f,roof+.11f,-5.03f,10.48f,.23f,.32f,Iron);
        for(int i=0;i<=8;i++)
            Box(-4.89f+i*1.21f,roof+.53f,-4.94f,.055f,.85f,.055f,Dark);
        foreach(float h in new[]{.49f,.93f})Box(-.05f,roof+h,-4.94f,9.77f,.045f,.045f,Iron);
        foreach(float x in new[]{5.10f,8.40f})
        {
            Box(x,3.81f,-5.85f,.12f,7.58f,.17f,Iron);
            for(int i=0;i<5;i++)Box(x,.36f+i*1.52f,-5.91f,.17f,.064f,.135f,Dark);
        }
        for(int i=0;i<4;i++)Box(6.77f,1.34f+i*1.54f,-5.823f,3.14f,.026f,.026f,Iron);
        Box(6.77f,2.27f,-5.87f,2.24f,2.8f,.12f,Blue);
        for(int j=0;j<15;j++)Box(6.77f,1.05f+j*.157f,-5.956f,2.0f,.069f,.09f,Iron);
        Box(6.77f,5.75f,-5.89f,2.29f,.99f,.13f,Dark);
        Sign("EAST",new Vector3(6.77f,5.89f,-5.967f),Quaternion.identity,.36f,Cream);
        Sign("SERVICE RISER",new Vector3(6.77f,5.52f,-5.967f),Quaternion.identity,.125f,Light);
        Box(3.17f,1.86f,-5.19f,1.41f,.73f,.105f,Blue);
        Sign("ENTRY",new Vector3(3.17f,1.95f,-5.254f),Quaternion.identity,.23f,Cream);
        Sign("OPERATIONS",new Vector3(3.17f,1.70f,-5.254f),Quaternion.identity,.096f,Light);
        for(int i=0;i<4;i++)
            Box(-4.1f+i*.39f,1.98f,-5.17f,.15f,1.69f,.085f,Iron);
        for(int i=0;i<3;i++)Box(-3.51f,1.28f+i*.68f,-5.225f,1.53f,.065f,.075f,Dark);
        for(int i=0;i<7;i++)
        {
            float z=-16+i*1.6f;
            Box(-2.17f,.008f,z,.44f,.022f,.037f,Dark);
        }
        for(int bay=0;bay<bays;bay++)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Box(side*4.84f,2.69f,bay*10,.045f,.075f,9.7f,Orange);
                Box(side*4.84f,Storey+2.69f,bay*10,.045f,.075f,9.7f,Orange);
            }
        }
    }

    void Sign(string text,Vector3 pos,Quaternion rotation,float size,Color color)
    {
        if(record!=null)return;
        var label=new GameObject(text).AddComponent<TextMeshPro>();
        label.transform.SetParent(root,false);label.transform.SetLocalPositionAndRotation(pos,rotation);
        label.font=font;label.text=text;label.fontSize=size*10;label.color=color;label.alignment=TextAlignmentOptions.Center;
        label.textWrappingMode=TextWrappingModes.NoWrap;label.rectTransform.sizeDelta=new Vector2(9,2);
    }

    void Flush()
    {
        foreach(var entry in batches)
        {
            var obj=new GameObject("Station finish");obj.transform.SetParent(root,false);
            var mesh=new Mesh {name="Station geometry",indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(entry.Value.ToArray());
            var vertices=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                var p=vertices[i];var n=normals[i];
                uv[i]=.55f*(Mathf.Abs(n.y)>.65f?new Vector2(p.x,p.z):
                    Mathf.Abs(n.x)>.65f?new Vector2(p.z,p.y):new Vector2(p.x,p.y));
            }
            mesh.uv=uv;
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=RaidArt.Surface;
            RaidArt.Tint(renderer,entry.Key);
            var finish=new MaterialPropertyBlock();renderer.GetPropertyBlock(finish);
            finish.SetTexture("_BaseMap",Resources.Load<Texture2D>("StationFinish"));
            finish.SetFloat("_Smoothness",.27f);renderer.SetPropertyBlock(finish);
            obj.AddComponent<RaidOwnedMesh>().mesh=mesh;
        }
    }
}


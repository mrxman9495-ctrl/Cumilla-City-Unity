using UnityEngine;

/// <summary>
/// Procedural playable Cumilla-inspired city blockout for Unity 6.
/// Attach to an empty GameObject in a new/duplicate scene and press Play.
/// Art direction: Bangladesh urban streets, commercial core, neighborhoods,
/// city gate, lake/park pocket. Replace generated primitives with art assets later.
/// </summary>
public class CumillaOpenWorldMapBuilder : MonoBehaviour
{
    [Header("Map footprint (meters)")]
    [Min(400)] public int mapSize = 1400;
    [Min(60)] public int blockSize = 150;
    [Min(8)] public int roadWidth = 22;
    [Min(1)] public int sidewalkWidth = 4;
    [Header("Density / performance")]
    [Range(0.15f, 1f)] public float buildingDensity = 0.72f;
    [Range(0f, 1f)] public float greenery = 0.42f;
    [Min(1)] public int randomSeed = 2026;
    public bool generateOnStart = true;
    public bool clearPreviousGenerated = true;

    Transform root;
    Material asphalt, pavement, concrete, glass, brick, white, green, treeMat, signMat, water;
    System.Random rng;

    void Start() { if (generateOnStart) Generate(); }

    [ContextMenu("Generate Cumilla Open World Blockout")]
    public void Generate()
    {
        if (clearPreviousGenerated)
        {
            Transform old = transform.Find("CUMILLA_GENERATED_MAP");
            if (old) DestroyImmediate(old.gameObject);
        }
        root = new GameObject("CUMILLA_GENERATED_MAP").transform;
        root.SetParent(transform, false);
        rng = new System.Random(randomSeed);
        CreateMaterials();
        BuildGround();
        BuildRoadGrid();
        BuildDistrictBlocks();
        BuildLakePark();
        BuildCityGate();
        BuildStreetFurniture();
        Debug.Log("Cumilla procedural blockout generated. Replace primitives with optimized art assets for final graphics.");
    }

    void CreateMaterials()
    {
        asphalt = Mat(new Color(.12f,.14f,.15f));
        pavement = Mat(new Color(.48f,.48f,.44f));
        concrete = Mat(new Color(.68f,.66f,.61f));
        glass = Mat(new Color(.22f,.42f,.53f));
        brick = Mat(new Color(.62f,.38f,.27f));
        white = Mat(new Color(.84f,.82f,.75f));
        green = Mat(new Color(.12f,.32f,.18f));
        treeMat = Mat(new Color(.08f,.27f,.11f));
        signMat = Mat(new Color(.04f,.16f,.28f));
        water = Mat(new Color(.08f,.34f,.43f));
    }
    Material Mat(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); m.color=c; return m; }
    void BuildGround() => Cube("City Ground", new Vector3(0,-.6f,0), new Vector3(mapSize,1,mapSize), green);

    void BuildRoadGrid()
    {
        int half=mapSize/2;
        for(int p=-half;p<=half;p+=blockSize)
        {
            Cube("Road North-South",new Vector3(p,.02f,0),new Vector3(roadWidth,.12f,mapSize),asphalt);
            Cube("Road East-West",new Vector3(0,.02f,p),new Vector3(mapSize,.12f,roadWidth),asphalt);
            // Raised sidewalks both sides of each road
            foreach(float side in new[]{-1f,1f})
            {
                Cube("Sidewalk",new Vector3(p+side*(roadWidth/2f+sidewalkWidth/2f),.12f,0),new Vector3(sidewalkWidth,.22f,mapSize),pavement);
                Cube("Sidewalk",new Vector3(0,.12f,p+side*(roadWidth/2f+sidewalkWidth/2f)),new Vector3(mapSize,.22f,sidewalkWidth),pavement);
            }
            // dashed center line
            for(int z=-half;z<half;z+=28) Cube("Road Marking",new Vector3(p,.09f,z+14),new Vector3(.35f,.025f,10),white);
            for(int x=-half;x<half;x+=28) Cube("Road Marking",new Vector3(x+14,.09f,p),new Vector3(10,.025f,.35f),white);
        }
    }

    void BuildDistrictBlocks()
    {
        int half=mapSize/2;
        for(int x=-half+blockSize/2;x<half;x+=blockSize)
        for(int z=-half+blockSize/2;z<half;z+=blockSize)
        {
            // Central commercial core gets taller buildings; outer blocks more low-rise.
            float radial=Mathf.Sqrt(x*x+z*z)/(mapSize*.7f);
            int count=RandomRange(2,6);
            for(int i=0;i<count;i++)
            {
                if(Rand()>buildingDensity) continue;
                float bx=x+Range(-blockSize*.32f,blockSize*.32f);
                float bz=z+Range(-blockSize*.32f,blockSize*.32f);
                float w=Range(18,42), d=Range(18,42);
                float floors=Range(2,7)+(1-radial)*Range(2,10);
                float h=floors*3.2f;
                Material facade=Rand()<.25f?brick:(Rand()<.5f?white:concrete);
                Cube("Building | "+(radial<.25f?"Commercial Core":"City Neighborhood"),new Vector3(bx,h/2f,bz),new Vector3(w,h,d),facade);
                // Front glass/shop band and roof detail
                Cube("Shopfront / Glass",new Vector3(bx,h*.12f,bz-d/2f-.08f),new Vector3(w*.72f,h*.22f,.16f),glass);
                if(h>24) Cube("Rooftop Water Tank",new Vector3(bx+w*.25f,h+.9f,bz),new Vector3(3,1.8f,3),signMat);
                // Window bands, lightweight simple facade detail
                for(float y=4;y<h-2;y+=3.4f)
                    Cube("Window Band",new Vector3(bx,h/2f-h/2f+y,bz-d/2f-.1f),new Vector3(w*.68f,.9f,.12f),glass);
            }
            if(Rand()<greenery) MakeTree(new Vector3(x+blockSize*.38f,0,z+blockSize*.38f));
        }
    }

    void BuildLakePark()
    {
        float size=mapSize*.16f;
        Vector3 pos=new Vector3(-mapSize*.23f,.05f,mapSize*.18f);
        Cube("Dharmasagar-inspired Lake",pos,new Vector3(size,.1f,size*.72f),water);
        Cube("Lake Walkway",new Vector3(pos.x,pos.y+.1f,pos.z-size*.42f),new Vector3(size*1.1f,.2f,5),pavement);
        for(int i=0;i<18;i++) MakeTree(new Vector3(pos.x-size*.48f+i*(size*.055f),0,pos.z-size*.42f-8));
        Cube("Public Park",new Vector3(pos.x+size*.75f,.02f,pos.z),new Vector3(size*.42f,.12f,size*.75f),green);
    }

    void BuildCityGate()
    {
        float z=-mapSize*.46f;
        Cube("Cumilla City Gate | Left Pillar",new Vector3(-32,7,z),new Vector3(5,14,5),concrete);
        Cube("Cumilla City Gate | Right Pillar",new Vector3(32,7,z),new Vector3(5,14,5),concrete);
        Cube("City Gate Header",new Vector3(0,13,z),new Vector3(70,4,5),signMat);
        // Separate colored blocks as readable sign design; add real Bengali/English text decal in art pass.
        Cube("Bangladesh Green Sign Panel",new Vector3(0,13,z-2.7f),new Vector3(54,2.5f,.15f),green);
        Cube("Gate Flag Accent",new Vector3(-24,15,z-3),new Vector3(3,2,.12f),brick);
    }

    void BuildStreetFurniture()
    {
        int half=mapSize/2;
        for(int p=-half;p<half;p+=blockSize)
        for(int q=-half;q<half;q+=blockSize)
        {
            // streetlights on alternating corners
            if((p/blockSize+q/blockSize)%2==0)
            {
                Cube("Streetlight Pole",new Vector3(p+roadWidth+4,5,q+roadWidth+4),new Vector3(.35f,10,.35f),signMat);
                Cube("Streetlight Arm",new Vector3(p+roadWidth+7,9.6f,q+roadWidth+4),new Vector3(6,.25f,.25f),signMat);
            }
        }
    }
    void MakeTree(Vector3 p)
    {
        Cylinder("Tree Trunk",p+Vector3.up*2,new Vector3(1.2f,4,1.2f),brick);
        Sphere("Tree Canopy",p+Vector3.up*5.2f,new Vector3(5.5f,5.2f,5.5f),treeMat);
    }
    void Cube(string n,Vector3 p,Vector3 s,Material m)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;
    }
    void Cylinder(string n,Vector3 p,Vector3 s,Material m)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=n;g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;
    }
    void Sphere(string n,Vector3 p,Vector3 s,Material m)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=n;g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;
    }
    float Rand()=> (float)rng.NextDouble();
    float Range(float a,float b)=>a+(b-a)*Rand();
    int RandomRange(int a,int b)=>rng.Next(a,b);
}

using UnityEngine;

/// <summary>
/// Landmark-only Cumilla map starter: Kandirpar, Town Hall, Dharmasagar Dighi,
/// Jhawtola, Bagichagaon and Gumti River. This is a manually laid-out
/// Unity 3D landmark blockout, NOT surveyed GIS coordinates or a full real-city map.
/// Replace primitive buildings/signs with real photo references and OSM-derived roads.
/// </summary>
public class CumillaLandmarkMapBuilder : MonoBehaviour
{
    [Header("Landmark layout (Unity meters)")]
    public float mapSpan = 900f;
    public bool generateOnStart = true;
    public bool clearGenerated = true;
    Transform root;
    Material road, sidewalk, building, shop, landmark, water, park, foliage, sign, white;

    void Start(){ if(generateOnStart) Generate(); }

    [ContextMenu("Generate 6 Cumilla Landmarks")]
    public void Generate()
    {
        if(clearGenerated && transform.Find("CUMILLA_6_LANDMARKS")) DestroyImmediate(transform.Find("CUMILLA_6_LANDMARKS").gameObject);
        root=new GameObject("CUMILLA_6_LANDMARKS").transform; root.SetParent(transform,false);
        road=Mat(new Color(.13f,.14f,.15f)); sidewalk=Mat(new Color(.55f,.52f,.46f));
        building=Mat(new Color(.72f,.69f,.63f)); shop=Mat(new Color(.18f,.38f,.52f));
        landmark=Mat(new Color(.68f,.43f,.29f)); water=Mat(new Color(.06f,.32f,.42f));
        park=Mat(new Color(.15f,.34f,.19f)); foliage=Mat(new Color(.07f,.25f,.10f));
        sign=Mat(new Color(.03f,.18f,.30f)); white=Mat(Color.white);
        Cube("Base Terrain",new Vector3(0,-1,0),new Vector3(mapSpan,2,mapSpan),park);
        // Layout is a playable landmark arrangement; use OSM/GIS coordinates to make exact geography.
        Vector3 townHall=new Vector3(-100,0,40), kandirpar=new Vector3(30,0,20);
        Vector3 dharmasagar=new Vector3(-190,0,150), jhawtola=new Vector3(170,0,120);
        Vector3 bagichagaon=new Vector3(-40,0,-180), gumti=new Vector3(310,0,-80);

        Road(townHall,kandirpar,18); Road(kandirpar,jhawtola,16); Road(townHall,bagichagaon,15);
        Road(kandirpar,bagichagaon,16); Road(jhawtola,gumti,18); Road(bagichagaon,gumti,15);
        District("Kandirpar | Commercial Hub",kandirpar,120,building,shop,8);
        TownHall(townHall);
        Dharmasagar(dharmasagar);
        District("Jhawtola | Shops and Neighborhood",jhawtola,105,building,shop,5);
        District("Bagichagaon | Residential Area",bagichagaon,115,building,shop,4);
        GumtiRiver(gumti);
        Debug.Log("Generated 6 landmark Cumilla map blockout. Add OSM road geometry and authentic art for exact real-city fidelity.");
    }

    void TownHall(Vector3 p)
    {
        District("Town Hall surroundings",p,75,building,shop,3);
        Cube("Town Hall civic building",p+new Vector3(0,9,18),new Vector3(42,18,32),landmark);
        Cube("Town Hall entrance portico",p+new Vector3(0,5,0),new Vector3(28,10,10),white);
        Sign("CUMILLA TOWN HALL",p+new Vector3(0,22,35));
    }
    void Dharmasagar(Vector3 p)
    {
        Cube("Dharmasagar Dighi water",p+new Vector3(0,.1f,0),new Vector3(115,.3f,82),water);
        Cube("Dighi promenade north",p+new Vector3(0,.25f,-45),new Vector3(130,.5f,8),sidewalk);
        Cube("Dighi promenade south",p+new Vector3(0,.25f,45),new Vector3(130,.5f,8),sidewalk);
        Cube("Dighi promenade east",p+new Vector3(62,.25f,0),new Vector3(8,.5f,90),sidewalk);
        Cube("Dighi promenade west",p+new Vector3(-62,.25f,0),new Vector3(8,.5f,90),sidewalk);
        for(int i=0;i<14;i++) Tree(p+new Vector3(-58+i*9,0,-50));
        Sign("DHARMASAGAR DIGHI",p+new Vector3(0,3,-58));
        District("Dighi surrounding streets",p+new Vector3(-100,0,0),55,building,shop,2);
    }
    void GumtiRiver(Vector3 p)
    {
        // Stylized curved river made of several connected water segments.
        Vector3[] pts={p+new Vector3(-100,0,-150),p+new Vector3(-30,0,-90),p,
            p+new Vector3(65,0,65),p+new Vector3(145,0,140),p+new Vector3(220,0,190)};
        for(int i=0;i<pts.Length-1;i++)
        {
            Vector3 mid=(pts[i]+pts[i+1])*.5f; Vector3 delta=pts[i+1]-pts[i];
            Cube("Gumti River Segment",mid+Vector3.down*.15f,new Vector3(52,.3f,delta.magnitude+15),water);
            var obj=root.Find("Gumti River Segment"); // visual segments remain aligned by rotation below
            if(obj) obj.rotation=Quaternion.LookRotation(delta);
        }
        Sign("GUMTI RIVER",p+new Vector3(0,3,65));
        Cube("River bank walkway",p+new Vector3(-35,.3f,0),new Vector3(7,.5f,260),sidewalk);
        for(int i=0;i<20;i++) Tree(p+new Vector3(-65,0,-120+i*13));
    }
    void District(string title,Vector3 center,float radius,Material facade,Material storefront,int levels)
    {
        Sign(title,center+new Vector3(0,2,radius*.48f));
        for(int x=-2;x<=2;x++) for(int z=-2;z<=2;z++)
        {
            if(x==0&&z==0) continue;
            float h=Random.Range(8,levels*4+9), w=Random.Range(14,25), d=Random.Range(14,25);
            Vector3 pos=center+new Vector3(x*radius*.32f, h/2f,z*radius*.32f);
            Cube(title+" Building",pos,new Vector3(w,h,d),facade);
            Cube("Street-level shop glass",pos+new Vector3(0,-h*.32f,-d*.51f),new Vector3(w*.7f,2,.2f),storefront);
            if(Random.value>.5f) Cube("Roof water tank",pos+Vector3.up*(h/2f+1),new Vector3(2,2,2),sign);
        }
        Road(center+new Vector3(-radius,0,-radius),center+new Vector3(radius,0,-radius),12);
        Road(center+new Vector3(-radius,0,radius),center+new Vector3(radius,0,radius),12);
        for(int i=0;i<8;i++) Tree(center+new Vector3(Random.Range(-radius,radius),0,Random.Range(-radius,radius)));
    }
    void Road(Vector3 a,Vector3 b,float width)
    {
        Vector3 mid=(a+b)*.5f, d=b-a; var g=Cube("Landmark connecting road",mid+Vector3.up*.05f,new Vector3(width,.15f,d.magnitude),road);
        g.transform.rotation=Quaternion.LookRotation(d);
        var s=Cube("Road center dashed line",mid+Vector3.up*.14f,new Vector3(.3f,.03f,d.magnitude*.8f),white); s.transform.rotation=Quaternion.LookRotation(d);
    }
    void Sign(string label,Vector3 p)
    {
        Cube(label+" signboard",p,new Vector3(28,3,.5f),sign);
        // TextMesh is included so labels show in-scene without external fonts.
        var t=new GameObject(label+" text").AddComponent<TextMesh>(); t.text=label; t.anchor=TextAnchor.MiddleCenter;
        t.characterSize=.45f;t.fontSize=64;t.color=Color.white;t.transform.SetParent(root,false);t.transform.position=p+Vector3.forward*.35f;
    }
    void Tree(Vector3 p)
    {
        Cube("Tree trunk",p+Vector3.up*2,new Vector3(1,4,1),landmark);
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name="Tropical canopy";g.transform.SetParent(root,false);g.transform.position=p+Vector3.up*5;g.transform.localScale=new Vector3(5,5,5);g.GetComponent<Renderer>().sharedMaterial=foliage;
    }
    GameObject Cube(string n,Vector3 p,Vector3 s,Material m)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(root,false);g.transform.position=p;g.transform.localScale=s;g.GetComponent<Renderer>().sharedMaterial=m;return g;
    }
    Material Mat(Color c){var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));m.color=c;return m;}
}

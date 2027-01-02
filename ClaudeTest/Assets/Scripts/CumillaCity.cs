using System.Collections.Generic;
using UnityEngine;

// Empty GameObject-e ei script add kore Play chapun.
public class CumillaCity : MonoBehaviour
{
    CharacterController player;
    readonly List<Transform> traffic = new List<Transform>();
    readonly List<float> speeds = new List<float>();
    Vector2 stickStart, stick;
    float yaw, fall;

    GameObject Make(PrimitiveType type, Vector3 pos, Vector3 size, Color color, Transform parent = null)
    {
        var o = GameObject.CreatePrimitive(type);
        o.transform.SetParent(parent, false);
        o.transform.localPosition = pos;
        o.transform.localScale = size;
        o.GetComponent<Renderer>().material.color = color;
        return o;
    }
    GameObject Box(float x, float y, float z, float w, float h, float d, Color c, Transform p = null)
        => Make(PrimitiveType.Cube, new Vector3(x, y, z), new Vector3(w, h, d), c, p);

    void Label(string text, Vector3 pos, float size)
    {
        var o = new GameObject(text);
        o.transform.position = pos;
        var t = o.AddComponent<TextMesh>();
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.font = font;
        o.GetComponent<MeshRenderer>().material = font.material;
        t.text = text;
        t.anchor = TextAnchor.MiddleCenter;
        t.fontSize = 100;
        t.characterSize = size;
    }

    void Start()
    {
        var road = new Color(.18f, .19f, .2f);
        var path = new Color(.62f, .58f, .53f);
        var green = new Color(.15f, .45f, .18f);

        Box(9, -.5f, 100, 80, 1, 240, new Color(.4f, .38f, .34f));   // mati
        Box(14, .02f, 100, 28, .05f, 240, road);                      // rasta
        Box(-5, .1f, 100, 10, .2f, 240, path);                        // footpath

        for (int z = -20; z < 220; z += 2)
        {
            var c = (z / 2) % 2 == 0 ? Color.white : Color.black;
            Box(0, .2f, z, .4f, .4f, 2, c);                           // curb
            Box(14, .3f, z, .8f, .6f, 2, c);                          // divider
            if (z % 8 == 0)
            {
                Box(7, .06f, z, .2f, .02f, 3, Color.white);
                Box(21, .06f, z, .2f, .02f, 3, Color.white);
            }
        }

        Random.InitState(7);
        Color[] walls = { new Color(.85f, .8f, .7f), new Color(.7f, .4f, .3f), new Color(.75f, .8f, .82f) };
        Color[] shops = { new Color(0, .55f, .3f), new Color(.05f, .25f, .7f), new Color(.75f, .1f, .1f) };
        for (int z = -10; z < 210; z += 12)
            foreach (int side in new[] { -1, 1 })
            {
                float x = side < 0 ? -15 : 34, face = x - side * 5;
                float h = Random.Range(8, 20);
                Box(x, h / 2, z, 10, h, 11, walls[Random.Range(0, 3)]);
                for (float y = 5; y < h - 1; y += 3)
                    for (int k = -3; k <= 3; k += 3)
                        Box(face, y, z + k, .2f, 1.6f, 1.6f, new Color(.2f, .3f, .4f));
                Box(face - side * .2f, 3.2f, z, .3f, 1.2f, 9, shops[Random.Range(0, 3)]);

                float tx = side < 0 ? -7.5f : 29.5f;                  // gach
                Box(tx, 2, z + 6, .6f, 4, .6f, new Color(.35f, .23f, .12f));
                Make(PrimitiveType.Sphere, new Vector3(tx, 5, z + 6), new Vector3(4, 3, 4), green);

                Box(14, 4, z + 3, .2f, 8, .2f, Color.gray);           // street light
                Box(14, 8, z + 3, 3, .15f, .3f, Color.gray);
            }

        // Cumilla gate
        var stone = new Color(.75f, .74f, .7f);
        Box(-1, 5, 60, 1.6f, 10, 1.6f, stone);
        Box(15, 5, 60, 1.6f, 10, 1.6f, stone);
        Box(7, 9, 60, 17, 2.6f, 1, new Color(.15f, .17f, .2f));
        Label("CUMILLA", new Vector3(7, 9, 59.4f), .22f);

        // Daber van o chhata
        Box(-7, 1, 8, 2.5f, .8f, 1.5f, new Color(.4f, .25f, .1f));
        for (int i = 0; i < 12; i++)
            Make(PrimitiveType.Sphere, new Vector3(-7.9f + (i % 4) * .6f, 1.6f, 7.6f + (i / 4) * .4f), Vector3.one * .5f, green);
        Box(-7, 2.2f, 8, .1f, 2.4f, .1f, Color.gray);
        Make(PrimitiveType.Cylinder, new Vector3(-7, 3.4f, 8), new Vector3(3, .08f, 3), Color.red);

        // Gari o CNG
        for (int i = 0; i < 8; i++)
        {
            bool cng = i % 2 == 1;
            var car = new GameObject(cng ? "CNG" : "Car").transform;
            car.position = new Vector3(i % 4 < 2 ? 3.5f : 10.5f, 0, i * 27 + 14);
            var body = cng ? new Color(.05f, .5f, .2f) : new Color(.06f, .06f, .08f);
            Box(0, .8f, 0, cng ? 1.6f : 2.2f, .8f, cng ? 2.6f : 4.4f, body, car);
            Box(0, 1.6f, -.2f, cng ? 1.5f : 1.9f, .8f, cng ? 1.8f : 2.2f, cng ? body : new Color(.2f, .3f, .4f), car);
            foreach (float wx in new[] { -.9f, .9f })
                foreach (float wz in new[] { -1f, 1f })
                    Make(PrimitiveType.Cylinder, new Vector3(wx, .4f, wz), new Vector3(.8f, .15f, .8f), Color.black, car)
                        .transform.localRotation = Quaternion.Euler(0, 0, 90);
            traffic.Add(car);
            speeds.Add(Random.Range(6f, 11f));
        }

        // Player
        var me = new GameObject("Yasin");
        me.transform.position = new Vector3(-3, .3f, 0);
        player = me.AddComponent<CharacterController>();
        player.center = new Vector3(0, 1, 0);
        player.height = 2;
        player.radius = .4f;
        var parts = new List<GameObject>
        {
            Box(0, 1.25f, 0, .8f, .9f, .4f, new Color(.05f, .05f, .06f), me.transform),
            Box(-.2f, .45f, 0, .3f, .8f, .3f, Color.black, me.transform),
            Box(.2f, .45f, 0, .3f, .8f, .3f, Color.black, me.transform),
            Make(PrimitiveType.Sphere, new Vector3(0, 1.95f, 0), Vector3.one * .45f, new Color(.72f, .52f, .38f), me.transform)
        };
        foreach (var part in parts) Destroy(part.GetComponent<Collider>());

        Camera.main.backgroundColor = new Color(.55f, .75f, .95f);
        Camera.main.clearFlags = CameraClearFlags.SolidColor;
    }

    void Update()
    {
        // Screen-er baam pashe angul diye tanle joystick
        Vector2 move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (Input.GetMouseButtonDown(0)) stickStart = Input.mousePosition;
        stick = Vector2.zero;
        if (Input.GetMouseButton(0) && stickStart.x < Screen.width / 2f)
            stick = Vector2.ClampMagnitude(((Vector2)Input.mousePosition - stickStart) / 100f, 1);
        move = Vector2.ClampMagnitude(move + stick, 1);

        yaw += move.x * 110 * Time.deltaTime;
        var t = player.transform;
        t.rotation = Quaternion.Euler(0, yaw, 0);
        fall = player.isGrounded ? -1 : fall - 20 * Time.deltaTime;
        player.Move((t.forward * move.y * 6 + Vector3.up * fall) * Time.deltaTime);

        for (int i = 0; i < traffic.Count; i++)
        {
            var p = traffic[i].position + Vector3.forward * speeds[i] * Time.deltaTime;
            if (p.z > 210) p.z = -20;
            traffic[i].position = p;
        }
    }

    void LateUpdate()
    {
        var t = player.transform;
        var cam = Camera.main.transform;
        cam.position = t.position - t.forward * 6 + Vector3.up * 3.2f;
        cam.LookAt(t.position + t.forward * 4 + Vector3.up * 1.5f);
    }

    void OnGUI()
    {
        GUI.skin.box.fontSize = Screen.height / 30;
        GUI.Box(new Rect(10, 10, Screen.width * .25f, Screen.height * .15f),
            "YASIN  Lv.1\n$ 2,500\nGo to Circuit House");
    }
}

using UnityEngine;
using System.Collections.Generic;

public sealed class Defense : MonoBehaviour
{
    static readonly Vector2[] Road = {
        new(0,280), new(230,280), new(230,130), new(490,130),
        new(490,390), new(740,390), new(740,210), new(920,210)
    };
    class Enemy
    {
        public Vector2 position = Road[0];
        public int next = 1, hp, max;
        public float frost;
    }
    class Pad
    {
        public Vector2 position, hit;
        public int level;
        public bool ice;
        public float reload, flash;
        public Pad(int x,int y) => position = new(x,y);
    }
    readonly Pad[] pads = {
        new(130,200),new(310,220),new(410,300),new(580,200),
        new(650,310),new(840,300),new(320,390),new(840,130)
    };
    readonly List<Enemy> enemies = new();
    int gold = 120, lives = 6, wave, pending;
    float timer;
    bool ice, active, paused;
    bool Finished => lives == 0 || (wave == 5 && !active);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var game = new GameObject("Северный рубеж");
        if (!Camera.main)
        {
            var camera = game.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
        }
        game.AddComponent<Defense>();
    }

    void Update()
    {
        if (!active || paused || Finished) return;
        float dt = Time.deltaTime;
        timer -= dt;
        if (pending > 0 && timer <= 0)
        {
            int health = 20 + wave * wave * 6;
            enemies.Add(new Enemy { hp = health, max = health });
            pending--;
            timer = 1.15f - wave * .09f;
        }
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var e = enemies[i];
            e.frost -= dt;
            float speed = (72 + wave * 9) * (e.frost > 0 ? .48f : 1);
            var goal = Road[e.next];
            e.position = Vector2.MoveTowards(e.position, goal, speed * dt);
            if (e.position == goal && ++e.next == Road.Length)
            {
                enemies.RemoveAt(i);
                if (--lives == 0) return;
            }
        }
        foreach (var p in pads)
        {
            p.flash -= dt;
            p.reload -= dt;
            if (p.level == 0 || p.reload > 0) continue;
            var target = enemies.Find(e => Vector2.Distance(p.position,e.position) <= 165);
            if (target == null) continue;
            p.hit = target.position;
            p.flash = .11f;
            p.reload = p.ice ? .65f : .42f;
            target.hp -= (p.ice ? 6 : 12) * p.level;
            if (p.ice) target.frost = 1.6f;
            if (target.hp <= 0)
            {
                enemies.Remove(target);
                gold += 8;
            }
        }
        if (pending == 0 && enemies.Count == 0)
        {
            active = false;
            gold += 25;
        }
    }

    static void Box(float x,float y,float w,float h,Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    static void Line(Vector2 a, Vector2 b, float width, Color color)
    {
        var old = GUI.matrix;
        var d = b-a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
        Box(a.x-width/2,a.y-width/2,d.magnitude+width,width,color);
        GUI.matrix = old;
    }

    void OnGUI()
    {
        var old = GUI.matrix;
        float scale = Mathf.Min(Screen.width/960f,Screen.height/540f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-960*scale)/2,
            (Screen.height-540*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        var label = new GUIStyle(GUI.skin.label) { fontSize=18, alignment=TextAnchor.MiddleCenter };
        var button = new GUIStyle(GUI.skin.button) { fontSize=16 };
        Color amber = new Color32(255,191,86,255);
        Color blue = new Color32(92,222,255,255);
        Color night = new Color32(17,26,44,255);
        Box(0,0,960,540,night);
        Box(0,62,960,400,new Color32(28,66,68,255));
        for (int i=1;i<Road.Length;i++)
            Line(Road[i-1],Road[i],42,new Color32(144,115,90,255));
        Box(897,181,46,58,blue);
        Box(912,195,16,30,night);
        GUI.Label(new Rect(10,8,720,45),
            $"СЕВЕРНЫЙ РУБЕЖ       Волна {wave}/5       База {lives}/6       Золото {gold}",label);
        if (!Finished && GUI.Button(new Rect(770,12,165,38),paused?"Продолжить":"Пауза",button))
            paused = !paused;
        GUI.enabled = !Finished && !paused;
        foreach (var p in pads)
        {
            var pos = p.position;
            var tint = p.ice ? blue : amber;
            if (p.flash > 0) Line(pos,p.hit,4,tint);
            int cost = p.level == 0 ? (ice ? 50 : 60) : 40*p.level;
            GUI.backgroundColor = p.level == 0 ? Color.white : tint;
            string title = p.level == 0 ? "+" : (p.ice?"Лёд ":"Лук ")+p.level;
            if (GUI.Button(new Rect(pos.x-34,pos.y-24,68,48),title,button)
                && p.level < 3 && gold >= cost)
            {
                if (p.level == 0) p.ice = ice;
                gold -= cost;
                p.level++;
            }
            GUI.backgroundColor = Color.white;
        }
        foreach (var e in enemies)
        {
            float x=e.position.x, y=e.position.y;
            Box(x-13,y-12,26,26,night);
            Box(x-10,y-10,20,20,e.frost>0?blue:new Color32(251,99,87,255));
            Box(x-6,y-4,12,5,night);
            Box(x-14,y-20,28,4,night);
            Box(x-14,y-20,28f*e.hp/e.max,4,Color.green);
        }
        GUI.backgroundColor = ice ? Color.white : amber;
        if (GUI.Button(new Rect(18,479,135,44),"Лук   60",button)) ice=false;
        GUI.backgroundColor = ice ? blue : Color.white;
        if (GUI.Button(new Rect(165,479,135,44),"Лёд   50",button)) ice=true;
        GUI.backgroundColor = Color.white;
        GUI.Label(new Rect(307,477,430,48),"«+» строит   •   Клик по башне улучшает за 40 / 80",button);
        if (!active && GUI.Button(new Rect(750,479,190,44),"Начать волну",button))
        {
            active=true;
            wave++;
            pending=6+2*wave;
            timer=0;
        }
        GUI.enabled=true;
        if (Finished || paused)
        {
            Box(300,196,360,142,night);
            GUI.Label(new Rect(300,210,360,45),paused?"Пауза":lives==0?"База пала":"Рубеж удержан!",label);
            if (GUI.Button(new Rect(380,270,200,45),paused?"Продолжить":"Сыграть снова",button))
            {
                if (paused) paused=false;
                else
                {
                    gameObject.AddComponent<Defense>();
                    Destroy(this);
                }
            }
        }
        GUI.matrix=old;
    }
}

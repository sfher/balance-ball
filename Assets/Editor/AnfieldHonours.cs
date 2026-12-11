using System;
using System.Linq;
using UnityEngine;
using static BalanceBall.EditorTools.AnfieldDress;

namespace BalanceBall.EditorTools
{
    internal static class AnfieldHonours
    {
        static readonly int[] Sides = { -1, 1 };
        static readonly string[] Names = { "European Cup", "League crown", "Liver bird medallion", "Captain and scarf", "Golden boot" };

        public static void Build(AnfieldDress art, WhiteboxLevel level, Transform[] objects)
        {
            Gates(art, level.start);
            var relics = level.spiralRuins.relics;
            var studs = new AnfieldMesh();
            int trail = 0, plinths = 0;
            foreach (var t in objects)
            {
                if (t.name == "Start" && t.GetComponent<BoxCollider>()) art.Paint(t, Concrete);
                if (t.name == "Relic plinth") { art.Hide(t); plinths++; }
                if (t.name != "Relic trail marker") continue;
                ++trail;
                art.Hide(t);
                studs.Frame(t.position, Quaternion.identity);
                studs.Tube(Wine, Vector3.down * .045f, Vector3.zero, .32f, 8);
                studs.Ring(GoldGlow, Vector3.up * .006f, .27f, .05f, 8);
                studs.Disc(Red, Vector3.up * .008f, .225f, 8);
                studs.Disc(Gold, Vector3.up * .012f, .16f, 4);
            }
            if (trail != 8 || plinths != 5 || relics.Length != 5)
                throw new InvalidOperationException("Check L003 relic trail and honours counts.");
            art.Install("Eight inlaid honour trail studs", studs);
            var bases = new AnfieldMesh();
            for (int i = 0; i < relics.Length; ++i)
            {
                var t = relics[i].transform;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                    if (!Generated(r.transform)) art.Hide(r.transform);
                var turn = objects.Where(o => o.name == "Relic spur turn")
                    .OrderBy(o => (o.position - t.position).sqrMagnitude).First();
                var rotation = Vector3.Distance(t.position, turn.position) < 8 ? turn.rotation : Quaternion.identity;
                bases.Frame(t.position, rotation);
                bases.Tube(Steel, Vector3.zero, Vector3.up * .085f, .79f, 12);
                bases.Tube(Gold, Vector3.up * .085f, Vector3.up * .12f, .75f, 12);
                bases.Tube(Wine, Vector3.up * .12f, Vector3.up * .225f, .68f, 12);
                bases.Tube(Red, Vector3.up * .225f, Vector3.up * .24f, .65f, 12);
                bases.Ring(GoldGlow, Vector3.up * .245f, .59f, .037f, 24);
                bases.Sign(art.Sign("LFC 0" + (i+1)), new(0,.14f,-.685f), .48f,.145f);
                var m = new AnfieldMesh();
                m.Frame(t.position + Vector3.up * .26f, rotation);
                if (i <= 1) Cup(m, i == 1);
                if (i == 2) Medal(m);
                if (i == 3) Scarf(m, art);
                if (i == 4) Boot(m);
                art.Install("Honour - " + Names[i], m, t);
            }
            art.Install("Five red enamel honour plinths", bases);
        }

        static void Gates(AnfieldDress art, Transform start)
        {
            art.HideMesh("Trailhead standards");
            art.HideMesh("Kickoff goalposts, goal lines and boxes");
            var m = new AnfieldMesh();
            m.Frame(start.position, start.rotation);
            m.Ring(Gold, new(0,.025f,0), 1.08f,.052f);
            m.Ring(Red, new(0,.022f,0), 1.19f,.14f);
            foreach (int s in Sides)
            {
                float x = s * 1.46f;
                m.Box(Steel, new(x,.16f,-.92f),new(.68f,.32f,.68f));
                m.Box(Brick,new(x,1.31f,-.92f),new(.49f,2.06f,.49f));
                m.Box(Wine,new(x,1.42f,-1.174f),new(.37f,1.30f,.04f));
                m.Bird(GoldGlow,new(x,1.52f,-1.2f),.43f);
                foreach (float y in new[]{ .35f,2.22f,2.41f })
                    m.Box(Gold,new(x,y,-.92f),new(.56f,.075f,.56f));
                m.Box(Steel,new(x,2.32f,-.92f),new(.62f,.115f,.62f));
                for(int j=0;j<7;j++)
                {
                    float px = x + s * (.31f+j*.16f), top=2.08f-j*.08f;
                    m.Tube(Steel,new(px,.04f,-.92f),new(px,top,-.92f),.031f);
                    m.Tube(Gold,new(px,top-.04f,-.92f),new(px,top+.09f,-.92f),.052f,4);
                }
                foreach(float y in new[]{ .24f,1.24f })
                    m.Box(Steel,new(x+s*.78f,y,-.92f),new(1.08f,.07f,.08f));
                m.Beam(White,new(s*.53f,.028f,1.45f),new(0,.028f,1.88f),.12f,.02f);
                for (int j=0;j<3;j++)
                {
                    Vector3 Curl(float a) => new(s*(.29f+j*.42f+(.22f-.018f*a)*Mathf.Cos(a)),
                        2.79f-.105f*j+(.22f-.018f*a)*Mathf.Sin(a),-.92f);
                    for(int k=0;k<19;k++) m.Tube(Gold,Curl(k*.4f),Curl((k+1)*.4f),.026f,6);
                }
            }
            Vector3 Arch(float u,float y) => new(3.24f*(u-.5f),y+1.8f*u*(1-u),-.92f);
            foreach(float y in new[]{2.35f,2.74f,3.16f})
                for(int i=0;i<24;i++) m.Beam(Steel,Arch(i/24f,y),Arch((i+1)/24f,y),.105f,.085f);
            var sign=art.Sign("YOU'LL NEVER WALK ALONE");
            m.ArchedSign(sign,new(0,2.75f,-.977f),3.24f,.4f,.45f);
            m.Bird(GoldGlow,new(0,3.93f,-.92f),.70f);
            m.Frame(start.position,start.rotation*Quaternion.Euler(0,180,0));
            m.ArchedSign(sign,new(0,2.75f,.863f),3.24f,.4f,.45f);
            art.Install("Shankly Gates",m);
        }

        static void Cup(AnfieldMesh m, bool league)
        {
            void Turn(int color, float y0, float r0, float y1, float r1)
            {
                for(int j=0;j<16;j++)
                {
                    var a = AnfieldMesh.Radial(j*Mathf.PI/8);
                    var b = AnfieldMesh.Radial((j+1)*Mathf.PI/8);
                    m.Quad(color,a*r0+Vector3.up*y0,b*r0+Vector3.up*y0,b*r1+Vector3.up*y1,a*r1+Vector3.up*y1);
                }
            }
            m.Tube(Steel,Vector3.zero,Vector3.up*.12f,.35f,16);
            m.Tube(Gold,Vector3.up*.12f,Vector3.up*.16f,.32f,16);
            Turn(Silver,.16f,.28f,.35f,.10f);
            Turn(Gold,.35f,.10f,.42f,.11f);
            Turn(Silver,.42f,.11f,.55f,.30f);
            Turn(Silver,.55f,.30f,.78f,.35f);
            Turn(Silver,.78f,.35f,1.07f,.32f);
            Turn(Silver,1.07f,.32f,1.16f,.39f);
            m.Ring(league?Gold:Silver,new(0,1.16f,0),.36f,.077f,16);
            Turn(Steel,1.16f,.32f,.87f,.24f);
            m.Disc(Steel,new(0,.87f,0),.25f,16);
            m.Bird(GoldGlow,new(0,.81f,-.357f),.30f);
            foreach(int s in Sides)
            {
                Vector3 Handle(float a) => new(s*(.31f+.29f*Mathf.Sin(a)), .91f-(league?.30f:.47f)*Mathf.Cos(a),0);
                for(int j=0;j<14;j++) m.Tube(league?Gold:Silver,Handle(j*Mathf.PI/14),Handle((j+1)*Mathf.PI/14),.052f);
                m.Beam(league?Gold:Silver,Handle(Mathf.PI),new(s*.30f,1.07f,0),.08f,.08f);
                m.Beam(Red,new(s*.54f,1.16f,-.06f),new(s*.70f,.48f,-.12f),.102f,.044f);
                m.Beam(White,new(s*.54f,1.16f,-.055f),new(s*.52f,.58f,-.105f),.052f,.036f);
            }
            if (!league) return;
            m.Tube(Gold, new(0,1.16f,0),new(0,1.25f,0),.39f,16);
            for(int j=0;j<10;j++)
            {
                var d=AnfieldMesh.Radial(j*Mathf.PI/5);
                var v=Vector3.Cross(Vector3.up,d)*.113f;
                var p=d*.38f+Vector3.up*1.24f;
                m.Triangle(Gold,p-v,p+v,p+d*.08f+Vector3.up*.225f);
                m.Tube(GoldGlow,p+d*.08f+Vector3.up*.20f,p+d*.08f+Vector3.up*.25f,.036f);
            }
        }

        static void Medal(AnfieldMesh m)
        {
            m.Box(Wine,new(0,.10f,0),new(.79f,.2f,.33f));
            m.Tube(Gold,new(0,.73f,-.085f),new(0,.73f,.085f),.58f,24);
            m.Tube(Wine,new(0,.73f,-.093f),new(0,.73f,.093f),.49f,24);
            foreach(int s in Sides)
            {
                m.Bird(GoldGlow,new(0,.73f,s*.10f),.84f);
                for(int i=0;i<24;i++)
                {
                    var p=new Vector3(.537f*Mathf.Sin(i*Mathf.PI/12),.73f+.537f*Mathf.Cos(i*Mathf.PI/12),0);
                    m.Tube(GoldGlow,p,p+Vector3.forward*s*.094f,.016f,6);
                }
            }
        }

        static void Scarf(AnfieldMesh m, AnfieldDress art)
        {
            m.Box(Steel,new(0,.21f,0),new(.91f,.42f,.44f));
            m.Box(Red,new(0,.48f,0),new(1.10f,.13f,.50f));
            foreach(int s in Sides)
            {
                for(int i=0;i<5;i++)
                    m.Box(i%2==0?Red:White,new(s*.52f,.47f-.09f*i,0),new(.1f,.09f,.50f));
                for(int j=0;j<8;j++) m.Box(White,new(s*.52f,.038f,j*.061f-.21f),new(.04f,.082f,.032f));
            }
            m.Sign(art.Sign("CAPTAIN"),new(0,.25f,-.23f),.82f,.205f);
            m.Tube(Red,new(0,.55f,0),new(0,1.04f,0),.37f,16);
            foreach(float y in new[]{ .57f,.96f }) m.Tube(White,new(0,y,0),new(0,y+.048f,0),.377f,16);
            m.Sign(art.Sign("C"),new(0,.79f,-.38f),.31f,.31f);
        }

        static void Boot(AnfieldMesh m)
        {
            m.Box(Steel,new(0,.095f,0),new(1.18f,.19f,.52f));
            m.Box(Gold,new(0,.205f,0),new(1.22f,.038f,.55f));
            Vector2[] outline={new(-.59f,.38f),new(-.66f,.48f),new(-.57f,.58f),new(-.28f,.62f),
                new(.08f,.87f),new(.24f,.78f),new(.51f,.88f),new(.56f,.68f),new(.55f,.37f),new(.12f,.39f),new(-.18f,.36f)};
            Vector3 P(int i,int s)=>new(outline[i].x,outline[i].y,s*.197f);
            for(int i=0;i<outline.Length;i++)
            {
                int j=(i+1)%outline.Length;
                m.Quad(i==5?Steel:Gold,P(i,-1),P(i,1),P(j,1),P(j,-1));
                m.Triangle(Gold,new(.055f,.55f,-.24f),P(i,-1),P(j,-1));
                m.Triangle(Gold,new(.055f,.55f,.24f),P(j,1),P(i,1));
            }
            foreach(int s in Sides)
            {
                foreach(float x in new[]{-.48f,-.29f,.27f,.45f})
                    m.Tube(Bronze,new(x,.22f,s*.132f),new(x,.39f,s*.132f),.049f);
                for(int i=0;i<3;i++) m.Beam(GoldGlow,new(.02f+i*.12f,.46f,s*.247f),new(.14f+i*.12f,.685f,s*.237f),.042f,.05f);
            }
            for(int i=0;i<4;i++)
                m.Box(White,new(-.22f+i*.072f,.68f+i*.05f,0),new(.036f,.036f,.40f));
        }
    }
}

using System;
using System.Linq;
using UnityEngine;
using static BalanceBall.EditorTools.AnfieldDress;
using static BalanceBall.EditorTools.AnfieldMesh;

namespace BalanceBall.EditorTools
{
    internal static class AnfieldFinale
    {
        static readonly int[] Sides = { -1, 1 };
        static readonly string[] Years = { "1977", "1978", "1981", "1984", "2005", "2019" };

        public static void Build(AnfieldDress art, WhiteboxLevel level, Transform[] objects)
        {
            var summit = objects.Single(t => t.name == "06 Crown and spiral chute");
            var parts = summit.Cast<Transform>().ToArray();
            var rim = parts.Where(t => t.name == "Circular rim").ToArray();
            var beds = parts.Where(t => t.name is "Chute intake" or "Chute bed" or "Chute drop lip").ToArray();
            var rails = parts.Where(t => t.name == "Wall").ToArray();
            if (rim.Length != 24 || beds.Length != 71 || rails.Length != 142)
                throw new InvalidOperationException($"Unexpected summit dimensions {rim.Length}/{beds.Length}/{rails.Length}.");
            foreach(var t in rim) art.Hide(t);
            var landing=parts.Single(t=>t.name=="Tower crown landing");
            art.Hide(landing);
            Crown(art,level.spiralRuins.slideMouth.transform.position + Vector3.up*.5f, landing);
            Chute(art,beds,rails);
            art.Hide(parts.Single(t=>t.name=="Underground catch basin"));
            Goal(art,level.spiralRuins.chuteDropTarget);
        }

        static void Crown(AnfieldDress art, Vector3 center, Transform landing)
        {
            var m = new AnfieldMesh();
            m.Frame(landing.position,landing.rotation);
            m.Box(Concrete,Vector3.zero,landing.lossyScale);
            foreach(int s in Sides)
            {
                m.Box(Red,new(s*3.89f,.31f,0),new(.22f,.04f,6));
                m.Box(Gold,new(s*3.72f,.33f,0),new(.06f,.018f,6));
                for(int j=0;j<3;j++)
                    m.Beam(White,new(s*.62f,.34f,.4f+j*.75f),new(0,.34f,j*.75f),.15f,.017f);
            }
            m.Frame(center,Quaternion.identity);
            // Sweep a bevelled profile around the actual open shaft. No triangles span the hole.
            for(int i=0;i<64;i++)
            {
                var a=Radial(i*Mathf.PI/32);
                var b=Radial((i+1)*Mathf.PI/32);
                void Band(int color,float r0,float y0,float r1,float y1)
                {
                    m.Quad(color,a*r0+Vector3.up*y0,a*r1+Vector3.up*y1,b*r1+Vector3.up*y1,b*r0+Vector3.up*y0);
                }
                Band(Steel,1.485f,-.56f,1.485f,-.14f);
                Band(GoldGlow,1.485f,-.14f,1.64f,.034f);
                Band(Red,1.64f,.034f,2.07f,.034f);
                Band(Gold,2.07f,.034f,2.15f,.022f);
                Band(i/4%2==0?Grass:GrassLight,2.15f,.022f,4.95f,.022f);
                Band(Gold,4.95f,.022f,5.02f,.025f);
                Band(Red,5.02f,.025f,5.36f,.025f);
                Band(Wine,5.36f,.025f,5.36f,-.36f);
                Band(Gold,5.36f,-.36f,5.36f,-.43f);
                Band(Steel,5.36f,-.43f,5.23f,-.57f);
                Band(Steel,5.23f,-.57f,1.485f,-.56f);
            }
            m.Ring(White,new(0,.036f,0),3.44f,.074f,64);
            foreach(int s in Sides) m.Box(White,new(s*3.55f,.036f,0),new(2.79f,.014f,.079f));
            for(int j=0;j<16;j++)
            {
                var q=Quaternion.Euler(0,j*22.5f,0);
                m.Triangle(GoldGlow,q*new Vector3(0,.045f,1.68f),q*new Vector3(-.16f,.045f,1.98f),q*new Vector3(.16f,.045f,1.98f));
            }
            art.Install("Anfield champions circle",m);
            for(int i=0;i<6;i++)
            {
                var star=new AnfieldMesh();
                var q=Quaternion.Euler(0,30+i*60,0);
                star.Frame(center + q*Vector3.forward*4.70f,q);
                star.Tube(Wine,Vector3.zero,new(0,.29f,0),.43f,8);
                star.Tube(Gold,new(0,.29f,0),new(0,.39f,0),.40f,8);
                star.Tube(Gold,new(0,.39f,0),new(0,1.64f,0),.185f,8);
                foreach(float h in new[]{.46f,1.38f,1.51f}) star.Tube(Bronze,new(0,h,0),new(0,h+.064f,0),.246f,8);
                star.Box(Wine,new(0,.92f,0),new(.655f,.35f,.39f));
                star.Sign(art.Sign(Years[i]),new(0,.92f,-.203f),.635f,.326f);
                Vector3 P(int n) => new Vector3(Mathf.Sin(n*Mathf.PI/5),Mathf.Cos(n*Mathf.PI/5),0)*(n%2==0?.66f:.30f)+Vector3.up*2.035f;
                for(int k=0;k<10;k++)
                {
                    star.Triangle(k%2==0?GoldGlow:Gold,new(0,2.035f,-.185f),P(k),P(k+1));
                    star.Triangle(k%2==0?Gold:GoldGlow,new(0,2.035f,.185f),P(k+1),P(k));
                }
                star.Frame(star.Origin, q * Quaternion.Euler(0,180,0));
                star.Sign(art.Sign(Years[i]),new(0,.92f,-.203f),.635f,.326f);
                art.Install("European star "+(i+1)+" - "+Years[i],star);
            }
        }

        static void Chute(AnfieldDress art,Transform[] beds,Transform[] rails)
        {
            var m=new AnfieldMesh();
            for(int i=0;i<beds.Length;i++)
            {
                var t=beds[i];
                art.Hide(t);
                var size=t.lossyScale;
                m.Frame(t.position,t.rotation);
                m.Box(Rubber,Vector3.zero,size);
                float h=size.y*.5f+.022f;
                foreach(int s in Sides)
                {
                    m.Box(White,new(s*1.115f,h,0),new(.064f,.019f,size.z-.105f));
                    if(i%2==0) m.Beam(White,new(.376f*s,h,-.139f),new(0,h,.095f),.10f,.02f);
                }
                if (i<10 || (i-10)%5!=2) continue;
                // Vertical portal ribs remain outside both rail faces and clear of the floor above.
                var axis=Vector3.ProjectOnPlane(t.forward,Vector3.up);
                m.Frame(t.position,Quaternion.LookRotation(axis));
                Vector3 Arc(int j)=>new(1.79f*Mathf.Cos(j*Mathf.PI/12),2.1f+1.53f*Mathf.Sin(j*Mathf.PI/12),0);
                foreach(int s in Sides)
                    m.Box(Red,new(s*1.79f,1.10f,0),new(.16f,2.10f,.19f));
                for(int j=0;j<12;j++)
                {
                    m.Beam(Red,Arc(j),Arc(j+1),.205f,.185f);
                    if(j>=4&&j<8) m.Beam(Lamp,Arc(j)-Vector3.up*.106f,Arc(j+1)-Vector3.up*.106f,.118f,.034f);
                }
            }
            art.Install("Players tunnel - 71 chute beds and twelve illuminated arches",m);
            var rail=new AnfieldMesh();
            for(int i=0;i<rails.Length;i++)
            {
                var t=rails[i];
                art.Hide(t);
                rail.Frame(t.position,t.rotation);
                var d=t.lossyScale;
                rail.Box(Wine,Vector3.zero,d);
                rail.Box(Steel,new(0,-d.y*.37f,0),new(d.x+.022f,.4f,d.z));
                rail.Box(Red,new(0,.05f,0),new(d.x+.04f,.81f,d.z-.07f));
                rail.Box(White,new(0,.48f,0),new(d.x+.048f,.105f,d.z-.045f));
                rail.Box(i/2%3==0?White:Red,new(0,d.y*.5f-.081f,0),new(d.x+.058f,.185f,d.z-.066f));
                rail.Box(Gold,new(0,-.32f,0),new(d.x+.054f,.04f,d.z-.082f));
            }
            art.Install("Players tunnel - 142 striped guardrails",rail);
        }

        static void Goal(AnfieldDress art,Vector3 center)
        {
            var m=new AnfieldMesh();
            m.Frame(center,Quaternion.identity);
            m.Box(Steel,new(0,-.35f,0),new(7,.58f,7));
            m.Box(Red,new(0,-.13f,0),new(7.03f,.19f,7.03f));
            m.Box(Concrete,new(0,-.025f,0),new(7,.05f,7));
            m.Box(Wine,new(0,.007f,2.46f),new(6.86f,.012f,1.82f));
            m.Box(White,new(0,.024f,1.55f),new(6.9f,.024f,.082f));
            m.Box(White,new(0,.024f,-2.86f),new(5.86f,.024f,.082f));
            m.Disc(White,new(0,.025f,-1.61f),.105f);
            foreach(int s in Sides)
            {
                float x=s*2.58f;
                m.Box(White,new(s*2.89f,.022f,-.65f),new(.078f,.02f,4.45f));
                m.Tube(White,new(x,0,1.55f),new(x,2.72f,1.55f),.095f,12);
                m.Tube(Red,new(x,.05f,3.12f),new(x,2.7f,2.38f),.072f);
                m.Tube(White,new(x,2.7f,1.55f),new(x,2.7f,2.38f),.065f);
                m.Tube(Red,new(x,.05f,1.55f),new(x,.05f,3.12f),.06f);
                m.Tube(GoldGlow,new(s*2.72f,0,1.58f),new(s*2.72f,2.84f,1.58f),.034f);
                for(int i=0;i<=12;i++)
                {
                    float f=i/12f;
                    m.Tube(White,new(x,2.7f*f,1.55f),new(x,2.7f*f,3.12f-.74f*f),.013f,4);
                }
                for(int j=1;j<7;j++)
                    m.Tube(White,new(x,0,1.55f+1.57f*j/7),new(x,2.70f,1.55f+.83f*j/7),.012f,4);
                m.Tube(White,new(s*3.29f,0,.94f),new(s*3.29f,1.89f,.94f),.035f);
                var corner=new Vector3(s*3.29f,1.85f,.94f);
                var tip=corner+new Vector3(s*.68f,-.24f,-.13f);
                foreach(int sign in Sides)
                {
                    var mid=corner-Vector3.up*.24f;
                    var end=mid+Vector3.up*sign*.24f;
                    m.Triangle(sign==1?Red:White,end,mid,tip);
                    m.Triangle(sign==1?Red:White,tip,mid,end);
                }
            }
            m.Tube(White,new(-2.66f,2.70f,1.55f),new(2.66f,2.70f,1.55f),.099f,12);
            m.Tube(GoldGlow,new(-2.75f,2.84f,1.58f),new(2.75f,2.84f,1.58f),.035f);
            for(int i=0;i<=24;i++)
            {
                float x=-2.58f+5.16f*i/24;
                m.Tube(White,new(x,0,3.12f),new(x,2.7f,2.38f),.012f,4);
                m.Tube(White,new(x,2.7f,2.38f),new(x,2.7f,1.55f),.012f,4);
            }
            for(int i=0;i<=12;i++)
            {
                float f=i/12f;
                m.Tube(White,new(-2.58f,2.70f*f,3.12f-.74f*f),new(2.58f,2.70f*f,3.12f-.74f*f),.012f,4);
            }
            m.Box(Brick,new(0,2.05f,3.39f),new(7,4.1f,.21f));
            m.Box(Red,new(0,1.49f,3.25f),new(6.88f,2.91f,.09f));
            for(int i=-5;i<=5;i++)
                m.Box(Wine,new(i*.58f,1.48f,3.20f),new(.285f,2.86f,.018f));
            for(int i=-3;i<=3;i++)
                m.Box(GoldGlow,new(i*.92f,.075f,3.13f),new(.79f,.067f,.035f));
            m.Box(Steel,new(0,3.59f,3.15f),new(7.06f,1.32f,.36f));
            m.Sign(art.Sign("GOAL / YNWA"),new(0,3.59f,2.96f),5.57f,1.04f);
            m.Box(Lamp,new(0,4.16f,2.95f),new(6.96f,.055f,.08f));
            foreach(int s in Sides)
            {
                m.Bird(GoldGlow,new(s*3.13f,3.59f,2.95f),.68f);
                m.Bird(GoldGlow,new(s*1.53f,1.44f,3.18f),1.64f);
                m.Box(Red,new(s*3.30f,1.47f,3.04f),new(.28f,2.94f,.32f));
                m.Box(Lamp,new(s*3.30f,1.47f,2.87f),new(.054f,2.75f,.027f));
            }
            art.Install("Kop end - goal and celebration wall",m);
        }
    }
}

using UnityEngine;
using System.Collections.Generic;
public sealed partial class Tour
{
    struct Mark
    {
        public Vector2 pos;
        public float yaw,pitch,hold;
        public Mark(float x,float z,float look,float incline,float pause)
        {pos=new Vector2(x,z);yaw=look;pitch=incline;hold=pause;}
    }
    readonly List<Mark> path=new List<Mark>();
    bool guiding;
    int corner;
    float wait,stuck,guideDuration;
    bool routeComplete;
    void To(float x,float z,float yaw=999,float pitch=4,float stay=0){path.Add(new Mark(x,z,yaw,pitch,stay));}
    void StartGuide(int from)
    {
        // Every leg uses the same collision and door code as manual traversal.
        Go(from,false);
        path.Clear();corner=0;stuck=0;wait=-1;guideDuration=0;guiding=true;routeComplete=false;
        foreach(var d in home.doors){d.Set(0);d.target=0;}
        if(from==1){
            To(56,6.27f,-91,12);To(53,6.423f,-77,12);To(49,7.783f,-55,10);To(44,7.94f,-57,11);To(40,6.447f,-66,9);
            To(36,4.293f,-75,8);To(32,1.33f,-83,9);To(28,-1.533f,-96,7);To(24,-3.994f,-100,3);To(21,-4.73f,-85,-4);
            To(16.3f,-5.2f,-76,-8);To(10.1f,-7.15f,-48,-11);
        }
        To(7.25f,-7.45f,0,-21,1.5f);To(7.25f,-3.45f,0,-5);To(7.25f,-.3f,0,3);
        To(7.25f,2.21f,0,6,1.25f);
        To(5.35f,2.52f,-90,-14,2.2f);
        To(7.4f,2.4f,78,-4);
        To(10.31f,1.64f,86,-8,.85f);To(10.84f,.72f,92,11);To(11.42f,.70f,90,7);
        To(12.15f,.70f,78,13);
        for(int i=1;i<=24;i++){
            float a=Mathf.PI*i/24f;
            To(12.15f+1.70f*Mathf.Sin(a),2.40f-1.70f*Mathf.Cos(a),90f-i*7.5f-10f,13);
        }
        To(11.0f,4.1f,-93,12);To(7.37f,4.05f,-117,16);
        To(4.91f,4.04f,-143,32,3.2f);
        To(6.9f,4.12f,49,6);To(7.45f,5.8f,36,2);To(9.99f,5.81f,63,2);
        To(10.32f,6.67f,0,-9,.7f);To(10.32f,7.44f,0,8);To(10.32f,10.36f,5,13);
        To(11.47f,10.36f,100,5);To(11.47f,9.97f,180,9);To(11.47f,7,180,15);
        To(11.39f,5.65f,190,8);To(9.36f,5.57f,-80,4);To(7.45f,5.26f,-143,8,1.45f);
        To(9.16f,4.29f,152,15);To(9.28f,3.06f,180,13);To(9.26f,2.28f,181,15);
        To(8.98f,1.66f,204,12);To(8.05f,1.38f,222,7);
        To(7.83f,.04f,180,8);To(7.87f,-1.54f,164,26,2.7f);
    }
    void StopGuide(){guiding=false;}
    void GuideTick(float dt)
    {
        if(!guiding)return;
        guideDuration+=dt;
        Mark m=path[corner];
        Vector2 to=m.pos-new Vector2(feet.x,feet.z);
        float yaw=m.yaw==999?Mathf.Atan2(to.x,to.y)*Mathf.Rad2Deg:m.yaw;
        float delta=Mathf.DeltaAngle(heading,yaw);
        heading+=Mathf.Clamp(delta*(1-Mathf.Exp(-4*dt)),-89*dt,89*dt);
        tilt=Mathf.Lerp(tilt,m.pitch,1-Mathf.Exp(-3.3f*dt));
        if(to.magnitude<.032f){
            if(wait<0)wait=m.hold;
            wait-=dt;
            if(wait<=0){
                corner++;wait=-1;stuck=0;
                if(corner==path.Count){guiding=false;routeComplete=true;Notify("已到达露台  ·  现在可以自由行走");}
            }
        }else{
            float speed=OnSteps(feet)?1.04f:feet.x>20.6f?3.45f:1.72f;
            speed*=Mathf.Clamp01((90f-Mathf.Abs(delta))/62f);
            Vector3 dir=new Vector3(to.x,0,to.y).normalized;
            if(speed>.01f)Approach(dir);
            var last=feet;
            Walk(Vector2.ClampMagnitude(to,speed*dt));
            stuck=(feet-last).sqrMagnitude<1e-9f && speed>.05f?stuck+dt:0;
            if(stuck>2.5f){Debug.LogWarning("Guide stalled: "+corner+" "+feet.ToString("F3")+" -> "+m.pos);StopGuide();Notify("前方通行受阻，已切换为自由行走");}
        }
        eyeY=Mathf.Lerp(eyeY,feet.y+height,1-Mathf.Exp(-dt*19));
    }
}

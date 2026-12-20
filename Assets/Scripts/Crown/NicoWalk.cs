using UnityEngine;

namespace NeonHarbor.Crown
{
    // The campaign paints in GUI coordinates. Sample clips by distance on a
    // dedicated child, keeping the map coordinates independent of animation.
    [RequireComponent(typeof(Animation))]
    public sealed class NicoWalk : MonoBehaviour
    {
        public enum Facing { Down, Right, Up, Left }
        public const float CycleDistance = 112f;
        public const string Folder = "Crown/NicoMotion/";
        public Facing Direction { get; private set; }
        public bool Moving { get; private set; }
        public int Pose => Mathf.RoundToInt(pose);
        [SerializeField] float pose, lift;
        float phase;
        Texture2D sheet;
        Animation rig;
        AnimationState active;
        readonly bool[] generated = new bool[8];
        readonly AnimationClip[] clips = new AnimationClip[8];

        public static string ClipName(int index) =>
            (index < 4 ? "Idle" : "Walk") + (Facing)(index%4);

        public static AnimationClip MakeClip(int index)
        {
            var clip = new AnimationClip { name=ClipName(index), legacy=true,
                wrapMode=WrapMode.Loop, frameRate=12 };
            var frames = new AnimationCurve();
            var height = new AnimationCurve();
            int[] sequence = {0,1,0,2,0};
            for (int i=0;i<sequence.Length;i++)
            {
                float t = i/12f;
                float frame = index < 4 ? 0 : sequence[i];
                frames.AddKey(new Keyframe(t,frame,float.PositiveInfinity,float.PositiveInfinity));
                height.AddKey(new Keyframe(t,index >= 4 && frame==0 ? 2 : 0,0,0));
            }
            clip.SetCurve("",typeof(NicoWalk),nameof(pose),frames);
            clip.SetCurve("",typeof(NicoWalk),nameof(lift),height);
            return clip;
        }

        void Awake()
        {
            sheet=Resources.Load<Texture2D>("Crown/NicoWalk");
            rig=GetComponent<Animation>();
            rig.playAutomatically=false;
            rig.cullingType=AnimationCullingType.AlwaysAnimate;
            for (int i=0;i<clips.Length;i++)
            {
                var name=ClipName(i);
                clips[i]=Resources.Load<AnimationClip>(Folder+name);
                if (!clips[i]) { clips[i]=MakeClip(i); generated[i]=true; }
                rig.AddClip(clips[i],name);
            }
            ResetFacing();
        }

        public void ResetFacing()
        {
            Direction=Facing.Down;
            Step(Vector2.zero);
        }

        public void Step(Vector2 delta)
        {
            Moving=delta.sqrMagnitude>0.0001f;
            if (Moving)
            {
                float x=Mathf.Abs(delta.x), y=Mathf.Abs(delta.y);
                bool horizontal=Direction==Facing.Left || Direction==Facing.Right;
                if (x>y*1.1f) horizontal=true;
                if (y>x*1.1f) horizontal=false;
                Direction=horizontal ? (delta.x<0 ? Facing.Left : Facing.Right)
                    : (delta.y<0 ? Facing.Up : Facing.Down);
                phase=Mathf.Repeat(phase+delta.magnitude/CycleDistance,1f);
            }
            else phase=0;
            int index=(int)Direction+(Moving ? 4 : 0);
            var state=rig[clips[index].name];
            if (active!=state || !state.enabled)
            {
                if (active!=null) active.enabled=false;
                active=state;
                state.speed=0;
                state.weight=1;
                state.enabled=true;
            }
            state.normalizedTime=phase;
            rig.Sample();
        }

        // Artwork bounds in the source PNG, measured from the top left.
        static readonly int[,] centers={{235,625,1019},{230,619,1010},{232,620,1013}};
        static readonly int[,] soles={{370,371,375},{787,787,786},{1209,1209,1214}};
        public static Rect Source(Facing facing,int frame)
        {
            int row=facing==Facing.Left ? 1 : (int)facing;
            return new Rect(centers[row,frame]-108,soles[row,frame]-360,216,362);
        }

        void Blit(Rect dst,Rect src,bool reverse)
        {
            float x=reverse ? src.xMax : src.x;
            var uv=new Rect(x/1254f,1-src.yMax/1254f,(reverse ? -src.width : src.width)/1254f,src.height/1254f);
            GUI.DrawTextureWithTexCoords(dst,sheet,uv,true);
        }

        public bool Draw(Vector2 feet)
        {
            if (!sheet) return false;
            const float scale=.30f;
            int frame=Mathf.Clamp(Pose,0,2);
            Rect src=Source(Direction,frame);
            Rect dst=new Rect(feet.x-108*scale,feet.y-360*scale-lift,src.width*scale,src.height*scale);
            if (Direction==Facing.Down && frame==2)
            {
                // Both forward sketches lead with the same shoe. Reverse only
                // the legs below the satchel to preserve the hair and strap.
                const float split=284;
                Blit(new Rect(dst.x,dst.y,dst.width,split*scale),
                    new Rect(src.x,src.y,src.width,split),false);
                Blit(new Rect(dst.x,dst.y+split*scale,dst.width,(src.height-split)*scale),
                    new Rect(src.x,src.y+split,src.width,src.height-split),true);
            }
            else Blit(dst,src,Direction==Facing.Left);
            return true;
        }

        void OnDestroy()
        {
            for (int i=0;i<clips.Length;i++)
                if (generated[i] && clips[i]) Destroy(clips[i]);
        }
    }
}

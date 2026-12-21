using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonHarbor.Duel
{
    // Presentation clock only. ocgcore and WindBot never sleep on a UI timer.
    public sealed class DuelPlayback
    {
        public const float PlayerFlight=.48f, RivalFlight=.74f;
        public LocInfo From { get; private set; }
        public LocInfo To { get; private set; }
        public uint Code { get; private set; }
        public bool Flying => landing!=null;
        public bool ShowingAttack { get; private set; }
        public bool ShowingPlay { get; private set; }
        public float Progress { get; private set; }
        public string Caption { get; private set; }
        byte[] landing;
        readonly Queue<byte[]> draws=new();

        public static Vector2 Pile(bool own,uint location)
        {
            int dir=own ? 1 : -1;
            if (location==OcgDuel.LocExtra) return new Vector2(745-dir*655,530+dir*300);
            if (location==OcgDuel.LocGrave) return new Vector2(745+dir*528,530+dir*150);
            return new Vector2(745+dir*655,530+dir*(location==OcgDuel.LocRemoved ? 150 : 300));
        }
        float start, duration, until;
        bool rival;

        public static float Ease(float t) => Mathf.SmoothStep(0,1,t);
        public static float Lift(float t) => Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));

        public static Vector2 Hand(int index,int count,bool own)
        {
            float step=Mathf.Min(106f,636f/Mathf.Max(1,count-1));
            return new Vector2(745f+(index-(count-1)*.5f)*step,own ? 1005 : 75);
        }

        public static Vector2 Socket(bool own,bool monster,int slot)
        {
            int dir=own ? 1 : -1;
            if (monster && slot>=5) return new Vector2(745+dir*(slot==5 ? -176 : 176),530);
            if (slot<5) return new Vector2(745+dir*(slot-2)*176,530+dir*(monster ? 150 : 300));
            return new Vector2(745+dir*(slot==7 ? 528 : -528),530+dir*(slot==5 ? 150 : 300));
        }

        // Return true only when it is safe to expose the next prompt or result.
        public bool Advance(DuelState state,Queue<byte[]> messages,int human,float now)
        {
            if (Flying)
            {
                Progress=Mathf.Clamp01((now-start)/duration);
                if (Progress<1) return false;
                state.Apply(landing);
                landing=null;
                until=now+(To.Location==OcgDuel.LocHand ? .055f : rival ? .72f : .22f);
            }
            if (ShowingAttack) Progress=Mathf.Clamp01((now-start)/duration);
            if (now<until) return false;
            ShowingAttack=false;
            Caption=null;
            ShowingPlay=false;
            while (draws.Count>0 || messages.Count>0)
            {
                var m=draws.Count>0 ? draws.Dequeue() : messages.Dequeue();
                if (m[0]==Msg.Draw)
                {
                    if (m.Length<14 || m[1]>1) continue;
                    int count=System.BitConverter.ToInt32(m,2);
                    if (count<1 || count>(m.Length-6)/8) continue;
                    // Keep the remaining draws ahead of any later prompts or moves.
                    if (count>1)
                    {
                        for (int i=0;i<count;i++)
                        {
                            var one=new byte[14];
                            one[0]=Msg.Draw; one[1]=m[1]; one[2]=1;
                            System.Buffer.BlockCopy(m,6+i*8,one,6,8);
                            draws.Enqueue(one);
                        }
                        continue;
                    }
                    byte seat=m[1];
                    if (seat!=human && System.BitConverter.ToUInt32(m,6)!=0)
                    {
                        m=(byte[])m.Clone();
                        System.Array.Clear(m,6,4);
                    }
                    From=new LocInfo(seat,(byte)OcgDuel.LocDeck,0);
                    To=new LocInfo(seat,(byte)OcgDuel.LocHand,(uint)state.Zone(seat,(byte)OcgDuel.LocHand).Count);
                    rival=seat!=human;
                    Code=rival ? 0 : System.BitConverter.ToUInt32(m,6);
                    Caption=rival ? "Opponent draws" : "You draw";
                    ShowingPlay=false;
                    start=now; duration=state.TurnCount==0 ? .24f : .52f;
                    Progress=0; landing=m;
                    return false;
                }
                if (m[0]==Msg.Move && m.Length>=25)
                {
                    using var reader=new BinaryReader(new MemoryStream(m,1,m.Length-1));
                    uint code=reader.ReadUInt32();
                    var from=state.ResolveSource(new LocInfo(reader),code);
                    var to=new LocInfo(reader);
                    bool field=to.Location==OcgDuel.LocMzone || to.Location==OcgDuel.LocSzone;
                    bool pile=to.Location==OcgDuel.LocGrave || to.Location==OcgDuel.LocRemoved ||
                        to.Location==OcgDuel.LocExtra || to.Location==OcgDuel.LocDeck;
                    bool hand=to.Location==OcgDuel.LocHand;
                    if (to.Controller<2 && (pile || hand || (field &&
                        to.Sequence<(to.Location==OcgDuel.LocMzone ? DuelState.MonsterSlots : DuelState.SpellSlots))) &&
                        (from.Location!=to.Location || from.Controller!=to.Controller || field))
                    {
                        From=from; To=to;
                        bool visible=hand ? to.Controller==human : to.Location==OcgDuel.LocGrave ||
                            (to.Location!=OcgDuel.LocDeck && (to.Position & 5)!=0);
                        Code=visible ? code : 0;
                        ShowingPlay=true;
                        rival=(from.Controller<2 ? from.Controller : to.Controller)!=human;
                        start=now; duration=rival ? RivalFlight : PlayerFlight;
                        Progress=0;
                        landing=m;
                        Caption=hand ? "To hand" : to.Location==OcgDuel.LocGrave ? "To Graveyard" :
                            to.Location==OcgDuel.LocRemoved ? "Banished" : pile ? "Returned to deck" :
                            Code==0 ? "Setting a card" : "Playing a card";
                        return false;
                    }
                    state.Apply(m);
                    if (from.Location==OcgDuel.LocMzone || from.Location==OcgDuel.LocSzone)
                    {
                        until=now+.32f;
                        return false;
                    }
                    continue;
                }
                state.Apply(m);
                float wait=0;
                switch (m[0])
                {
                    case Msg.NewTurn:
                        Caption=state.TurnPlayer==human ? "Your turn" : "Opponent’s turn";
                        wait=.65f; break;
                    case Msg.NewPhase:
                        if (state.TurnPlayer!=human) wait=.22f;
                        break;
                    case Msg.Chaining: Caption="Effect activated"; wait=.68f; break;
                    case Msg.Attack:
                        Caption="Attack";
                        ShowingAttack=true;
                        start=now; Progress=0;
                        wait=duration=.92f;
                        break;
                    case Msg.FlipSummoning: Caption="Flip summon"; wait=.8f; break;
                    case Msg.PosChange: Caption="Position change"; wait=.48f; break;
                    case Msg.Swap: Caption="Cards exchanged"; wait=.48f; break;
                    case Msg.Damage: case Msg.Recover: case Msg.PayLpCost: wait=.46f; break;
                }
                if (wait>0) { until=now+wait; return false; }
            }
            return true;
        }
    }
}

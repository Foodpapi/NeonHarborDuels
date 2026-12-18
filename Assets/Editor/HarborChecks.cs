using System;
using System.Collections.Generic;
using NeonHarbor.Sacred;
using UnityEditor;

public static class HarborChecks
{
    static void Check(bool value, string label)
    {
        if (!value) throw new Exception("Harbor check failed: " + label);
    }

    [MenuItem("Neon Harbor/Check duel rules")]
    public static void Run()
    {
        var db = CardCodex.Load();
        var e = new DuelEngine(db, 17);
        var f = e.Sides[0];
        int[] deck = {2,2,2,2,2,2,2};
        e.LoadDeck(0,deck,new[]{19,26});
        e.LoadDeck(1,deck,new int[0]);
        e.Start();
        Check(f.Hand.Count == 5 && e.Sides[1].Hand.Count == 5,"opening hands");
        e.AdvancePhase();
        Check(e.NormalSummon(0,0,false) && !e.SetMonster(0,0),"normal summon limit");
        e.AdvancePhase();
        Check(e.Phase == Phase.End,"no opening battle");
        e.EndTurn();
        Check(e.Sides[1].Hand.Count == 6,"second player draw");
        e.EndTurn();
        e.AdvancePhase();
        Check(e.NormalSummon(0,0,false),"new turn");
        int xyz = f.Extra.FindIndex(c=>c.Def.IsXyz);
        Check(!e.SummonFromExtra(0,xyz,new[]{0,0}),"duplicate materials");
        Check(e.SummonFromExtra(0,xyz,new[]{0,1}),"Xyz");
        Check(f.Grave.Count == 0 && f.Monsters[0].Materials == 2,"overlay");
        e.DestroyMonster(0,0);
        Check(f.Grave.Count == 3,"release overlay");
        f.Hand.Add(new DuelCard(db.Get(21)));
        f.Hand.Add(new DuelCard(db.Get(25)));
        Check(e.ActivatePendulum(0,f.Hand.FindIndex(c=>c.Def.id==21)),"low scale");
        Check(e.ActivatePendulum(0,f.Hand.FindIndex(c=>c.Def.id==25)),"high scale");
        Check(e.Swing(0,f.Hand.GetRange(0,2)) && !e.Swing(0,f.Hand.GetRange(0,1)),"pendulum limit");
        Check(e.SummonFromExtra(0,0,new[]{3,4}) && f.Monsters[5].Def.IsLink,"link");
        UnityEngine.Debug.Log("Harbor rule checks passed");
    }
}

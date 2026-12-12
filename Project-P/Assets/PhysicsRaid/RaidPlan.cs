using System.Collections.Generic;
using UnityEngine;

// Everything BuildSector needs to stage one deployment. The base game derives it from
// RaidRules.stages; the Day campaign (Lab 3) authors it per day.
public sealed class RaidPlan
{
    public struct Guard
    {
        public Vector3 spawn, cover, flank;
        public float yaw, delay;
        public bool elite, commander;
    }

    public int rooms = 2;
    public bool consoles = true;
    public Vector3 objective;
    public float objectiveYaw;
    public float timeLimit = RaidTask.TimeLimit;
    public readonly List<Guard> guards = new();

    public static RaidPlan Standard(RaidContract contract, RaidRules rules)
    {
        var layout=rules.stages[Mathf.Min(contract.tier,rules.stages.Length-1)];
        var plan=new RaidPlan{rooms=Mathf.Max(2,layout.rooms)};
        plan.objective=RaidStation.DefaultObjective(plan.rooms);
        plan.objectiveYaw=contract.objective==RaidObjective.Rescue?145:0;
        var rooms=RaidStation.RoomCenters(plan.rooms);
        for(int i=0;i<rooms.Length;i++)
        {
            bool leader=contract.tier+1>=rules.operatorFirstSector && i==rooms.Length-1;
            int count=layout.guardsPerRoom+(leader?1:0);
            for(int n=0;n<count;n++)
            {
                float sign=(n+i)%2==0?-1:1;
                var cover=rooms[i]+new Vector3(sign*(1.55f+1.45f*(n+.5f)/count),.02f,1.15f+n*.44f);
                var window=new Vector3(sign*4.1f,cover.y,cover.z);
                bool commander=leader && n==count-1;
                plan.guards.Add(new Guard{
                    spawn=(i+n)%2==0?cover:window,cover=cover,flank=window,yaw=180,delay=2+n*.3f,
                    commander=commander,elite=commander || (layout.elite && i==rooms.Length-1 && n==0)});
            }
        }
        return plan;
    }
}

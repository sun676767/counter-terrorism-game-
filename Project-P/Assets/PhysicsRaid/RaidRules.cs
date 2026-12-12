using UnityEngine;

[CreateAssetMenu(menuName="Physics Raid/Campaign")]
public class RaidRules : ScriptableObject
{
    public enum Delivery { Ray, Automatic, Lob, Rocket }
    [System.Serializable] public class Weapon
    {
        public string label;
        public Delivery delivery;
        public float damage, impulse, interval, radius;
        public Color tint;
        public Weapon(string name, Delivery mode, float power, float push, float delay, float area, Color color)
        { label=name; delivery=mode; damage=power; impulse=push; interval=delay; radius=area; tint=color; }
    }
    [System.Serializable] public class Stage
    {
        [Min(1)] public int rooms=2, guardsPerRoom=1;
        public bool elite;
    }
    public Stage[] stages={new Stage(),new Stage{rooms=3,elite=true},new Stage{rooms=4,guardsPerRoom=2,elite=true}};
    public Weapon[] weapons={
        new Weapon("Pistol",Delivery.Ray,48,9,.3f,0,Color.yellow),
        new Weapon("Rifle",Delivery.Automatic,29,6,.095f,0,Color.cyan),
        new Weapon("Grenade",Delivery.Lob,145,22,.9f,5,Color.green),
        new Weapon("RPG",Delivery.Rocket,190,32,1.2f,6,new Color(1,.32f,.1f))};
    public float guardHealth=90, eliteHealth=180, attackInterval=1.7f;
    [Min(1)] public int operatorFirstSector=2;
    [Min(.1f)] public float guardSpeed=2.2f, sightMemory=5f, snapshotCost=2f, aimedShotCost=.6f, aimTime=.75f;
    public int clearReward=60, upgradePrice=50;
}
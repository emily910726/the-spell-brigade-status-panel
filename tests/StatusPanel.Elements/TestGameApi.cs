using System;
using System.Collections.Generic;
namespace StatusPanelElements { public static class PanelTabs { public static void Initialize(BepInEx.Logging.ManualLogSource log){} public static void HandleInput(){} } }

namespace BepInEx.Logging { public class ManualLogSource { public List<string> Info=new List<string>(); public List<string> Warnings=new List<string>(); public void LogInfo(object s){Info.Add(s.ToString());} public void LogWarning(object s){Warnings.Add(s.ToString());} } }
namespace Il2CppSystem { public sealed class Action<T> { readonly System.Action<T> action; Action(System.Action<T> a){action=a;} public void Invoke(T value){action(value);} public static explicit operator Action<T>(System.Action<T> a){return new Action<T>(a);} } }
public enum ElementType { None=0,Fire=1,FireLightning=5,Ice=10 }
public enum StatType { Damage=0,ElementStrengthMultiplier=30 }
public enum SpellType { First,Second,Third }
public enum SpellTargetType { Enemy,Dummy,ArtifactChest,BreakableProp,CursedArtifact,Reginald,MoonMage,SunMage,KeyMage,Ludwig,Campanelli,Hatty,WizardKing,StarMage,Smithy,BirdMage,PlantMage,FluteMage,VampireMage,TestCharacter,BellMage,IllusionMage,PotatoMage }
public class GameplayPlayerIdentity { public ulong OwnerClientId; }
public class RunManager { public static RunManager Instance; public IntPtr Pointer; public float Seconds; public float GetCurrentRunTimeInSeconds(){return Seconds;} }
public class Stat { public StatType StatType; public float BaseValue; public float Value; public float GetValue(){return Value;} }
public class SpellAttributes { public Stat Damage; public Stat GetStat(StatType type){return Damage;} }
public class PlayerStats
{
 public List<Stat> Character=new List<Stat>(); public List<SpellType> Spells=new List<SpellType>();
 public Dictionary<SpellType,SpellAttributes> attributeForSpells=new Dictionary<SpellType,SpellAttributes>();
 public Dictionary<SpellType,ElementType> Elements=new Dictionary<SpellType,ElementType>();
 public Dictionary<SpellType,float> DamageValues=new Dictionary<SpellType,float>();
 public List<Stat> GetPlayerStats(){return Character;} public List<SpellType> GetEquippedSpells(){return Spells;}
 public ElementType GetElement(SpellType spell){return Elements[spell];}
 public float GetSpellValue(SpellType spell,StatType type){return DamageValues[spell];}
}
public class PlayerDamageInfo { public ulong OwnerClientId; public ElementType Element; }
public class DamageDealtEventArgs { public SpellTargetType SpellTargetType; public PlayerDamageInfo PlayerDamageInfo; public float DamageDealt; }
public class GameEvent<T>
{
 static int next; public IntPtr Pointer=new IntPtr(++next); public int SubscribeCount;
 readonly List<Il2CppSystem.Action<T>> handlers=new List<Il2CppSystem.Action<T>>();
 public void Subscribe(Il2CppSystem.Action<T> h){handlers.Add(h);SubscribeCount++;} public void Unsubscribe(Il2CppSystem.Action<T> h){handlers.Remove(h);}
 public void Trigger(T value){foreach(var h in handlers.ToArray())h.Invoke(value);}
}
public static class LocalEvents { public static GameEvent<DamageDealtEventArgs> OnDamageDealt=new GameEvent<DamageDealtEventArgs>(); }

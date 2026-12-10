using System;
using StatusPanelElements;
class Tests
{
 static int checks;
 static void Check(bool condition,string label){if(!condition)throw new Exception(label);checks++;}
 static void Hit(ElementType e,float amount,ulong owner,SpellTargetType target){LocalEvents.OnDamageDealt.Trigger(new DamageDealtEventArgs{SpellTargetType=target,DamageDealt=amount,PlayerDamageInfo=new PlayerDamageInfo{OwnerClientId=owner,Element=e}});}
 static void Spell(PlayerStats s,SpellType spell,ElementType e,float damage){s.Spells.Add(spell);s.Elements[spell]=e;s.DamageValues[spell]=damage;s.attributeForSpells[spell]=new SpellAttributes{Damage=new Stat{BaseValue=100,Value=100}};}
 static void Main()
 {
  var t=new ElementTotals();t.Add(1,100);t.Add(5,200);t.Add(1,-1);t.Add(1,double.NaN);t.Add(1,double.PositiveInfinity);t.Add(21,100);
  Check(t.Total(1)==100&&t.Total(5)==200,"mixed damage counted once");Check(t.Dps(1,10)==10&&t.Dps(1,0)==0,"DPS boundaries");
  Check(Math.Abs(ElementTotals.Bonus(150,100)-50)<.001,"damage bonus ratio");Check(double.IsNaN(ElementTotals.Bonus(1,0)),"zero baseline unavailable");
  t.Reset();Check(t.Total(1)==0&&t.Total(5)==0,"reset totals");Check(ElementTotals.Percent(-0.001)=="+0%","negative zero formatting");
  var log=new BepInEx.Logging.ManualLogSource();ElementSummary.Initialize(log);ElementSummary.Tick(null);
  var id=new GameplayPlayerIdentity{OwnerClientId=7};RunManager.Instance=new RunManager{Pointer=new IntPtr(1),Seconds=0};ElementSummary.Tick(id);
  var stats=new PlayerStats();stats.Character.Add(new Stat{StatType=StatType.ElementStrengthMultiplier,BaseValue=1,Value=1.2f});Spell(stats,SpellType.First,ElementType.Fire,150);Spell(stats,SpellType.Second,ElementType.Fire,200);Spell(stats,SpellType.Third,ElementType.FireLightning,125);
  Hit(ElementType.Fire,100,7,SpellTargetType.Enemy);Hit(ElementType.Fire,999,8,SpellTargetType.Enemy);Hit(ElementType.Fire,999,7,SpellTargetType.Reginald);Hit(ElementType.Fire,999,7,SpellTargetType.BreakableProp);Hit(ElementType.FireLightning,50,7,SpellTargetType.Enemy);
  RunManager.Instance.Seconds=10;ElementSummary.Tick(id);string text=ElementSummary.Build(stats);
  Check(text.Contains("火  <color=#a9dc76>+50%~+100%</color>  100（66.7%）  DPS 10"),"range, own damage, share and per-element DPS");
  Check(text.Contains("火+雷  <color=#a9dc76>+25%</color>  50（33.3%）  DPS 5"),"mixed element isolated with its own DPS");
  Check(text.Contains("额外元素强度 +20%"),"shared elemental strength");Check(!text.Contains("冰  <color"),"unused zero elements hidden");
  ElementSummary.Tick(id);Check(ElementSummary.Build(stats)==text,"paused run preserves average DPS");Check(LocalEvents.OnDamageDealt.SubscribeCount==1,"no duplicate listener");
  Hit(ElementType.Fire,50,7,SpellTargetType.Enemy);RunManager.Instance.Seconds=15;ElementSummary.Tick(id);Check(ElementSummary.Build(stats).Contains("总伤 200 · DPS 13.3"),"records without rendering panel");
  var old=LocalEvents.OnDamageDealt;LocalEvents.OnDamageDealt=new GameEvent<DamageDealtEventArgs>();ElementSummary.Tick(id);old.Trigger(new DamageDealtEventArgs{SpellTargetType=SpellTargetType.Enemy,DamageDealt=999,PlayerDamageInfo=new PlayerDamageInfo{OwnerClientId=7,Element=ElementType.Fire}});Hit(ElementType.Fire,50,7,SpellTargetType.Enemy);
  Check(ElementSummary.Build(stats).Contains("总伤 250"),"event replacement unsubscribes previous listener");
  RunManager.Instance=new RunManager{Pointer=new IntPtr(2),Seconds=0};ElementSummary.Tick(id);Check(ElementSummary.Build(stats).Contains("总伤 0 · DPS 0"),"new run clears history");
  Hit(ElementType.Fire,100,7,SpellTargetType.Enemy);RunManager.Instance.Seconds=20;ElementSummary.Tick(id);RunManager.Instance.Seconds=0;ElementSummary.Tick(id);Check(ElementSummary.Build(stats).Contains("火  <color=#a9dc76>+50%~+100%</color>  0（0%）"),"same manager time rollback clears history");
  ElementSummary.Tick(null);Hit(ElementType.Fire,999,7,SpellTargetType.Enemy);Check(ElementSummary.Build(stats).Contains("总伤 0 · DPS 0"),"no player means no recording");Check(log.Warnings.Count==0,"no runtime warnings");
  var wrapped=PanelTextLayout.Wrap("<b>火焰伤害</b>123456",4,s=>s.Length);
  Check(string.Join("",wrapped.ToArray())=="火焰伤害123456","wrapping preserves visible text");
  foreach(var line in wrapped)Check(line.Length<=4,"wrapped width stays within bound");
  Check(PanelTextLayout.ClampOffset(999,20,8)==12&&PanelTextLayout.ClampOffset(-2,20,8)==0,"scroll offset clamped");
  Check(PanelTextLayout.Compact("a\nb\nc\nd",true)=="a\nb\nc"&&PanelTextLayout.Compact("a\nb",false)=="a","compact descriptions");
  var party=new System.Collections.Generic.List<TeamOutputRow>{new TeamOutputRow{Name="我",Known=true,Damage=300},new TeamOutputRow{Name="队友",Known=true,Damage=100}};
  string team=TeamOutput.Build(party,10,"");
  Check(team.Contains("300  DPS 30  75%")&&team.Contains("100  DPS 10  25%"),"team authoritative totals, DPS and shares");
  party[1].Known=false;team=TeamOutput.Build(party,10,"等待同步");
  Check(team.Contains("等待同步")&&!PanelTextLayout.Plain(team).Contains("75%")&&team.Contains("300  DPS 30  —"),"missing teammate is pending and suppresses incomplete shares");
  party[1].Known=true;party[1].Damage=0;party[0].Damage=0;
  Check(TeamOutput.Build(party,0,"").Contains("0  DPS 0  0%"),"confirmed zero damage differs from missing data");
  party[1].Damage=double.NaN;Check(TeamOutput.Build(party,10,"").Contains("等待同步"),"invalid teammate damage is unavailable");
  Check(!TeamOutput.SafeName("<b>恶意名字</b>\n").Contains("<"),"player names cannot inject TMP markup");
  Check(TeamOutput.SafeName("😀😀😀😀😀😀😀")=="😀😀😀😀😀😀…","name shortening preserves Unicode characters");
  Console.WriteLine("PASS: "+checks+" accounting, lifecycle, team output and layout checks.");
 }
}
